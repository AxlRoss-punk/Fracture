using System;
using System.Collections.Generic;
using System.IO;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Networking.FusionAdapter;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.SceneManagement;
using LogType = UnityEngine.LogType;

namespace Fracture.QA
{
    /// <summary>Solo nace por CLI explícita. Persiste a R Offline; nunca selecciona composición ni carga escenas.</summary>
    public sealed class EquivalenceRunner : MonoBehaviour, ISimulationObserver, IScriptedPlayerInput, IScriptedAbilityHold, IScriptedInputClock
    {
        private EquivalenceArguments _config;
        private EquivalenceInputSequence _source, _peer;
        public bool UseInputTick => _config != null && _config.Teleport;
        public bool AbilityHeld => _ready && !_finished && _source.AbilityHeld;
        private EquivalenceWorld _world;
        private EquivalenceCsv _csv;
        private EquivalenceFusionProbe _probe;
        private NetworkRunner _probeRunner;
        private FusionCampaignAdapter _campaign;
        private N1bNetworkCallbacks _sceneCallbacks;
        private SimulationStep _step;
        private readonly EquivalenceObservationClock _observationClock = new EquivalenceObservationClock();
        private bool _ready, _finished, _submitted;
        private bool _campaignExitLogged;
        private ulong _submittedTick;
        private readonly Dictionary<ulong, PlayerInputFrame> _submittedInputs = new Dictionary<ulong, PlayerInputFrame>();
        private int _epoch;
        private int _broadcastSequence;
        private readonly SortedDictionary<int, (QaObservationMessage Message, ulong Arrival)> _authorityEvents
            = new SortedDictionary<int, (QaObservationMessage, ulong)>();
        private int _nextAuthoritySequence = 1;
        private float _nextBind, _lastFlush, _started, _bindStarted;
        private double _victoryObservedAt = double.NaN;
        private readonly Dictionary<ulong, bool> _retry = new Dictionary<ulong, bool>();
        private double DeclaredDuration => _config.Scenario == "Quieto"
            ? EquivalenceSequence.Duration(_config.PeerScenario) + 1 : EquivalenceSequence.Duration(_config.Scenario);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (CampaignQaCommandLine.Current.Error != null) return;
            if (!EquivalenceArguments.TryParse(Environment.GetCommandLineArgs(), out var config, out string error))
            { if (error != null) Debug.LogError("[QA-N1] " + error); return; }
            if (config.AdhesionRequested) { SentinelAdhesionQaRuntime.Boot(config); return; }
            if (config.N2Requested) { N2QaRuntime.Boot(config); return; }
            var go = new GameObject("QA-ARN-Campana");
            DontDestroyOnLoad(go);
            go.AddComponent<EquivalenceRunner>().Initialize(config);
        }

        private void Initialize(EquivalenceArguments config)
        {
            _config = config; _source = new EquivalenceInputSequence(config.Scenario,
                EquivalenceSequence.Duration(config.PeerScenario) + EquivalenceSequence.WaitBudget(config.PeerScenario) + 1
                + ContinuousBudget(config.PeerScenario), continuous: !config.Teleport);
            _source.RequireDevicePrologue();
            _step = new SimulationStep(0, Time.fixedDeltaTime, 0);
            _started = Time.realtimeSinceStartup;
            _bindStarted = _started;
            SimulationInstrumentation.BootInput = this;
            SceneManager.sceneLoaded += SceneLoaded;
            Application.logMessageReceived += Log;
        }

        private double ContinuousBudget(string scenario) => !_config.Teleport && scenario == "T1"
            ? EquivalenceContinuousRoute.ExtraBudget : 0;

        private void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_finished || _world == null) return;
            if (CampaignQaCommandLine.Current.IsValid && scene.name != "N1_Experimento")
            { Stop(true, "transicion_campana;N2_se_valida_en_logs"); return; }
            Emit("epoch_end", "", "", "", Vector3.zero, "recarga_escena");
            Emit("restart", "", "", (_epoch + 1).ToString(), Vector3.zero, "Offline");
            _source.ResumeAfterRestart();
            Detach(); ++_epoch; _submitted = false;
        }

        private void Update()
        {
            if (_config == null || _finished) return;
            var campaign = FusionSessionGateway.Active?.Campaign;
            if (CampaignQaCommandLine.Current.IsValid && campaign != null && campaign.IsActive
                && campaign.Snapshot.State == CampaignState.Loading)
            { Stop(true, "transicion_campana;N2_se_valida_en_logs"); return; }
            if (!_ready)
            {
                if (Time.realtimeSinceStartup - _bindStarted > 120) { Stop(false, "timeout_arranque_o_recarga"); return; }
                if (Time.unscaledTime < _nextBind) return;
                _nextBind = Time.unscaledTime + .2f;
                if (SceneManager.GetActiveScene().name != "N1_Experimento") return;
                TryBind();
                return;
            }
            if (_world == null || !_world.Input || (_probeRunner && !_probeRunner.IsRunning))
            { Stop(false, "composicion_perdida"); return; }
            if (Time.unscaledTime - _lastFlush >= 1) { _csv.Flush(); _lastFlush = Time.unscaledTime; }
            // Watchdog de pared separado del reloj de simulación: un runner sin ticks no bloquea el proceso QA.
            if (Time.realtimeSinceStartup - _started > EquivalenceSequence.Duration(_config.Scenario)
                + EquivalenceSequence.WaitBudget(_config.Scenario == "Quieto" ? _config.PeerScenario : _config.Scenario)
                + ContinuousBudget(_config.Scenario == "Quieto" ? _config.PeerScenario : _config.Scenario) + 180)
                Stop(false, "timeout_simulacion");
        }

        private void TryBind()
        {
            var world = new EquivalenceWorld(Emit);
            try
            {
                if (!world.Bind()) { world.Dispose(); return; }
                if (world.Runner && NetPlayer.All.Count < 2 && !CampaignQaCommandLine.Current.Solo) { world.Dispose(); return; }
                _world = world;
                // Si ambos roles tienen guion, recoge el host. Con host Quieto recoge el cliente.
                if (!world.Authority && _config.PeerScenario != "Quieto") _source.RequireDevicePrologue(false);
                if (_csv == null)
                {
                    Directory.CreateDirectory(_config.Output);
                    string file = Path.Combine(_config.Output, "equiv_" + _config.Run + "_" + world.Role + ".csv");
                    _csv = new EquivalenceCsv(file, _config.Run, _config.Scenario, _config.PeerScenario,
                        world.Role, SceneManager.GetActiveScene().name);
                    Emit("run_start", "", "", "1", Vector3.zero, "teleport=" + _config.Teleport
                        + ";duration=" + EquivalenceCsv.N(DeclaredDuration)
                        + ";device_prologue=required;device_preparation=teleport;device_route_validated=0;clock=after_device"
                        + (_config.Teleport && (EquivalenceSequence.NeedsZ1Window(_config.Scenario, "rodeo_Z1")
                            || EquivalenceSequence.NeedsZ1Window(_config.PeerScenario, "rodeo_Z1")) ? ";teleport_z1_window=required;teleport_c1_window=required" : "")
                        + ";unity=" + Application.unityVersion + ";platform=" + Application.platform);
                }
                _ready = true;
                if (CampaignQaCommandLine.Current.IsValid)
                {
                    _campaign = FusionSessionGateway.Active?.Campaign;
                    if (_campaign != null) _campaign.SnapshotChanged += CampaignChanged;
                }
                world.Input.ScriptedInput = this;
                SimulationInstrumentation.Observer = this;
                SimulationInstrumentation.BootInput = this;
                if (world.Runner)
                {
                    _probeRunner = world.Runner;
                    _probe = _probeRunner.gameObject.AddComponent<EquivalenceFusionProbe>();
                    _probeRunner.AddGlobal(_probe);
                    _sceneCallbacks = new N1bNetworkCallbacks((name, detail) =>
                    {
                        // OnSceneLoadStart precede al snapshot Loading y a AfterStep en Q3-edge.
                        if (name == "scene_start") world.Retire();
                        if (name == "scene_start" && CampaignQaCommandLine.Current.IsValid)
                            Stop(true, "transicion_campana;N2_se_valida_en_logs");
                    }, observeScenes: true);
                    _probeRunner.AddCallbacks(_sceneCallbacks);
                }
                Emit("epoch_start", "", "", _epoch.ToString(), Vector3.zero, "");
                var capsule = world.Player.GetComponent<CharacterController>();
                Emit("capsule_height", "local", "", EquivalenceCsv.N(capsule.height), Vector3.zero, "");
                Emit("capsule_radius", "local", "", EquivalenceCsv.N(capsule.radius), Vector3.zero, "");
                world.Capture();
                Debug.Log("[QA-N1] activo rol=" + world.Role + " guion=" + _config.Scenario + " salida=" + _config.Output);
            }
            catch (Exception error)
            { world.Dispose(); Stop(false, "bind: " + error.GetType().Name + ": " + error.Message); }
        }

        public PlayerInputFrame Sample(in SimulationStep step)
        {
            if (!_ready || _finished || _world.Retired) return default;
            if (_config.Teleport && _submittedInputs.TryGetValue(step.Tick, out var submitted)) return submitted;
            // OnInput de Fusion puede preceder BeforeTick; preparar aquí también es idempotente por etapa.
            // El cliente solo orienta entrada. Las colocaciones de su avatar se hacen en el host con peer-run.
            // InputTick puede estar por delante de BeforeTick. Su tick identifica la entrada,
            // pero no adelanta el reloj de observación ni deja ese contexto a callbacks ajenos.
            SimulationStep observed = _step;
            try
            {
                _step = step;
                _world.Prepare(_source, step, _config.Teleport, place: false);
                PlayerInputFrame frame = _config.Teleport ? _source.SampleProjected(step) : _source.Sample(step);
                if (_config.Teleport) _submittedInputs.Add(step.Tick, frame);
                if (frame.AbilityPressed && (!_submitted || _submittedTick != step.Tick))
                    _world.ContinuousShotSubmitted(_source, step);
                if (!_submitted || _submittedTick != step.Tick)
                {
                    _submitted = true; _submittedTick = step.Tick;
                    WriteInput("input_submitted", frame, "local");
                }
                return frame;
            }
            finally { _step = observed; }
        }

        public void BeforeStep(in SimulationStep step)
        {
            if (!_ready || _finished || _world.Retired) return;
            _step = step;
            _observationClock.Observe(_epoch, step, !_source.PreparingDevice);
            _world.RefreshServices();
            _world.Prepare(_source, step, _config.Teleport);
            // En continuo el cliente navega con su propia entrada y sus snapshots. El host observa
            // la entrada consumida y sus resultados; no inventa otro reloj de navegación para él.
            if (_world.Runner && _world.Runner.IsServer && _peer != null)
                foreach (var player in NetPlayer.All)
                    if (player && player.Object && player.Object.IsValid && player.Runner == _world.Runner && !player.HasInputAuthority)
                    {
                        // Incluso en continuo el prólogo es artificial y lo coloca el host.
                        if (_peer.Continuous && _peer.PreparingDevice) _world.PrepareDevice(_peer, step, player);
                        else if (!_peer.Continuous) _world.Prepare(_peer, step, _config.Teleport, player);
                    }
        }

        public void InputConsumed(in PlayerInputFrame input, in SimulationStep step, ulong player)
        {
            if (!_ready || _finished) return;
            _step = step;
            _observationClock.Observe(_epoch, step, !_source.PreparingDevice);
            _world.Consumed(input, player);
            string actor = _world.Actor(player);
            // El reloj remoto empieza al recibir su primera entrada, no al cargar el host.
            if (actor == "peer" && _peer == null)
            {
                _peer = new EquivalenceInputSequence(_config.PeerScenario, continuous: !_config.Teleport);
                _peer.RequireDevicePrologue(_config.Scenario == "Quieto" && _config.PeerScenario != "Quieto");
                _peer.Clock(step);
                Emit("peer_epoch", "peer", "", "1", Vector3.zero, _config.PeerScenario);
            }
            _world.PrepareConsumedInput(input, player, actor == "peer" ? _peer : _source, _config.Teleport);
            WriteInput("input_consumed", input, actor);
            if (input.AbilityPressed) Emit("ability_used", actor, "", input.SelectedAbility.ToString(), Vector3.zero, "entrada_recibida");
            if (!_retry.TryGetValue(player, out bool previous) || previous != input.RetryHeld)
            {
                _retry[player] = input.RetryHeld;
                Emit("retry", actor, "", input.RetryHeld ? "1" : "0", Vector3.zero, "entrada_recibida");
            }
        }

        public void AfterStep(in SimulationStep step)
        {
            if (!_ready || _finished) return;
            // No leer ni resultados ni objetivos de un mundo retirado. No se capturan excepciones aquí:
            // los errores de un mundo vigente siguen llegando a Stop(false, ...).
            if (!_world.CanCapture) return;
            _step = step;
            _observationClock.Observe(_epoch, step, !_source.PreparingDevice);
            try
            {
                _source.Clock(step);
                if (_source.PreparingDevice)
                {
                    if (_source.Failure != null) Stop(false, _source.Failure);
                    return;
                }
                // R retira los NetworkObjects antes de este callback. Cambiar de época antes
                // de capturar evita leer propiedades tejidas de Centinelas ya despawned.
                if (_world.Avatar && NetMissionState.Current
                    && NetMissionState.Current.RestartCount > (uint)_epoch)
                {
                    Emit("epoch_end", "", "", "", Vector3.zero, "reinicio_Fusion");
                    Emit("restart", "", "", NetMissionState.Current.RestartCount.ToString(), Vector3.zero, "Fusion");
                    if (_world.Authority)
                        Emit("restart_confirmed", "", "", NetMissionState.Current.RestartCount.ToString(), Vector3.zero,
                            "source_tick=" + step.Tick);
                    _source.ResumeAfterRestart(); _peer?.ResumeAfterRestart();
                    Detach(); ++_epoch; _submitted = false;
                    return;
                }
                _world.ObserveContinuousOutcome(_source, step);
                if (_source.Failure != null) { Stop(false, _source.Failure); return; }
                _world.FinishConsumedShots();
                // El mundo antiguo puede desaparecer en este paso al procesar R Offline.
                if (_world.CanCapture) _world.Capture();
                if (!_campaignExitLogged && CampaignQaCommandLine.Current.IsValid && _config.Scenario == "T1"
                    && _world.Completed && _source.Index < _source.Legs.Length && _source.Legs[_source.Index].Name == "salida")
                {
                    _campaignExitLogged = true;
                    Debug.Log("[QA-Campaign-Input] exit role=" + _world.Role + " stage=salida");
                }
                // El observador cubre el peor presupuesto, pero cierra tras la victoria real
                // y el margen de relé; no obliga al lanzador a esperar todos los timeouts posibles.
                if (!_config.Teleport && _config.Scenario == "Quieto" && _config.PeerScenario == "T1" && _world.Completed)
                {
                    if (double.IsNaN(_victoryObservedAt)) _victoryObservedAt = step.Time;
                    if (step.Time - _victoryObservedAt >= 8
                        && _observationClock.Time >= DeclaredDuration)
                    { Stop(true, "observador_tras_victoria_confirmada"); return; }
                }
                // R puede saltar el resto de su tramo lógico. El cierre conserva la duración
                // real declarada aunque el plan ya haya terminado tras ese salto.
                if (_source.Finished && _observationClock.Time >= DeclaredDuration)
                    Stop(true, "fin_guion;los_hitos_se_validan_en_comparador");
            }
            catch (Exception error) { Stop(false, "capture: " + error.GetType().Name + ": " + error.Message); }
        }

        private void LateUpdate()
        {
            if (!_ready || _finished || _source.PreparingDevice || _csv == null || Time.unscaledDeltaTime <= 0) return;
            _csv.Row(_epoch, _observationClock.Time, _step.Tick, Time.unscaledDeltaTime, "frame", "frame", value: EquivalenceCsv.N(1d / Time.unscaledDeltaTime),
                detail: "focus=" + (Application.isFocused ? "1" : "0") + ";wall=" + EquivalenceCsv.N(Time.realtimeSinceStartupAsDouble));
        }

        private void WriteInput(string name, PlayerInputFrame input, string actor)
        {
            Emit(name, actor, "", input.SelectedAbility.ToString(), Vector3.zero,
                "move=" + EquivalenceCsv.N(input.Move.x) + ";" + EquivalenceCsv.N(input.Move.y)
                + ";yaw=" + EquivalenceCsv.N(input.Yaw) + ";pitch=" + EquivalenceCsv.N(input.Pitch)
                + ";fire=" + (input.AbilityPressed ? "1" : "0") + ";jump=" + (input.JumpPressed ? "1" : "0")
                + ";E=" + (input.InteractHeld ? "1" : "0") + ";R=" + (input.RetryHeld ? "1" : "0")
                + (name == "input_submitted" ? ";button_fire=" + (input.AbilityPressed || AbilityHeld ? "1" : "0")
                    + ";ability_sequence=" + input.AbilitySequence : ""));
        }

        private void Emit(string name, string actor, string target, string value, Vector3 position, string detail)
        {
            if (_csv == null || _finished) return;
            // Tick predictivo, recepción y pared son relojes distintos. Este diagnóstico no
            // sustituye el tick observado que el comparador somete a su tolerancia original.
            if (name == "gravity" || name == "gravity_confirmed") detail += GravityTiming();
            _world?.ContinuousAuthorityEvent(_source, name, actor, target, value, detail, _step);
            // El cliente recibe los mismos rechazos/derribos por el relé existente.
            // Fallar el guion, sin cerrar suscripciones dentro de un callback de juego.
            if (_source.Continuous && actor == "local")
            {
                if (name == "downed_cause") _source.Fail("derribado_en_ruta:" + _source.Legs[_source.Index].Name);
                if (name == "ability_result" && _source.Outcome.Active && value != ActionReason.Accepted.ToString())
                    _source.Fail((_source.Outcome.Stage == "C3" ? "despeje_fallido:" : "impacto_fallido:")
                        + _source.Outcome.Stage + ":" + value);
            }
            string type = name.EndsWith("_pose", StringComparison.Ordinal) ? "pose" : "event";
            _csv.Row(_epoch, _observationClock.Time, _step.Tick, _step.DeltaTime, type, name, actor, target,
                value, position.x, position.y, position.z, detail);
            if (_world != null && _world.Avatar && _world.Authority && NetMissionState.Current
                && QaObservationMessage.IsAuthorityEvent(name))
                Broadcast(name, actor, target, value, position, detail);
        }

        private string GravityTiming()
        {
            var runner = _world?.Runner;
            string prefix = runner ? runner.IsServer ? ";host_" : ";client_" : ";offline_";
            return prefix + "frame=" + Time.frameCount
                + prefix + "wall=" + EquivalenceCsv.N(Time.realtimeSinceStartupAsDouble)
                + prefix + "stamp=" + System.Diagnostics.Stopwatch.GetTimestamp()
                + prefix + "frequency=" + System.Diagnostics.Stopwatch.Frequency
                + prefix + "frame_dt=" + EquivalenceCsv.N(Time.unscaledDeltaTime)
                + (_probe ? prefix + "forward_ticks=" + _probe.ForwardTicks
                    + prefix + "forward_frame=" + _probe.ForwardFrame : "")
                + (runner ? prefix + "runner_tick=" + runner.Tick.Raw
                    + prefix + "latest_server_tick=" + runner.LatestServerTick.Raw
                    + prefix + "remote_render_time=" + EquivalenceCsv.N(runner.RemoteRenderTime)
                    + prefix + "rtt_s=" + EquivalenceCsv.N(runner.GetPlayerRtt(runner.LocalPlayer)) : "");
        }

        private void Broadcast(string name, string actor, string target, string value, Vector3 position, string detail)
        {
            NetworkRunner runner = _world.Runner;
            if (!runner || !runner.IsServer) return;
            var message = new QaObservationMessage(name, actor, target, value, position,
                detail + ";source_epoch=" + _epoch + ";source_dt=" + EquivalenceCsv.N(_step.DeltaTime),
                QaObservationMessage.EventTick(detail, (int)_step.Tick), ++_broadcastSequence);
            byte[] data = message.Encode();
            var key = ReliableKey.FromInts(QaObservationMessage.Magic, QaObservationMessage.Version,
                message.Sequence, message.SourceTick);
            foreach (PlayerRef player in runner.ActivePlayers)
                if (player != runner.LocalPlayer) runner.SendReliableDataToPlayer(player, key, data);
        }

        public void AuthorityEvent(string name, string actor, string target, string value,
            Vector3 position, string detail, int sourceTick, int sequence)
        {
            if (!_ready || _finished || _world == null || _world.Authority || sequence < _nextAuthoritySequence
                || _authorityEvents.ContainsKey(sequence)) return;
            _authorityEvents.Add(sequence, (new QaObservationMessage(name, actor, target, value, position, detail,
                sourceTick, sequence), (ulong)_world.Runner.Tick.Raw));
            // Cada ReliableKey identifica una transferencia independiente; conservar el orden causal
            // aunque dos transferencias terminen de recibirse en orden inverso.
            while (_authorityEvents.TryGetValue(_nextAuthoritySequence, out var received))
            {
                _authorityEvents.Remove(_nextAuthoritySequence++);
                var message = received.Message;
                string localActor = message.Actor == "local" ? "peer" : message.Actor == "peer" ? "local" : message.Actor;
                // La confirmación nunca genera gravity: solo Capture observa el snapshot local.
                if (_config.Teleport && message.Name == "gravity_confirmed")
                {
                    var confirmation = new QaObservationMessage(message.Name, localActor, message.Target, message.Value,
                        message.Position, message.Detail + GravityTiming(), message.SourceTick, message.Sequence);
                    _csv.RelayedGravity(_epoch, _observationClock.Time, _step, confirmation, received.Arrival);
                }
                else
                    Emit(message.Name, localActor, message.Target, message.Value, message.Position,
                        message.Detail + ";relay=host;source_tick=" + message.SourceTick
                        + ";source_seq=" + message.Sequence + ";arrival_tick=" + received.Arrival);
            }
        }
        private void Log(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                Emit("error", "", "", type.ToString(), Vector3.zero, message);
        }
        private void Stop(bool complete, string reason)
        {
            if (_finished) return;
            try
            {
                if (_authorityEvents.Count > 0)
                    Emit("relay_incomplete", "", "", _nextAuthoritySequence.ToString(), Vector3.zero, "falta_secuencia_causal");
                Emit(complete ? "run_end" : "abort", "", "", complete ? "1" : "0", Vector3.zero, reason);
            }
            finally
            {
                // Aunque un evento final falle, el observador se cierra y no sigue en el nivel siguiente.
                _finished = true; Detach();
                _csv?.Dispose(); _csv = null;
                SimulationInstrumentation.BootInput = null;
                Debug.Log("[QA-N1] " + (complete ? "fin" : "SIN EVIDENCIA") + " " + reason);
            }
        }
        private void CampaignChanged(CampaignSnapshot snapshot)
        {
            // Pump publica tras retirar el mundo, antes del siguiente lote de simulación.
            // Desconectar el observador aquí evita capturar NetworkObjects ya retirados.
            if (snapshot.State == CampaignState.Loading)
                Stop(true, "transicion_campana;N2_se_valida_en_logs");
        }
        private void Detach()
        {
            _ready = false;
            if (_campaign != null) _campaign.SnapshotChanged -= CampaignChanged;
            _campaign = null;
            _submittedInputs.Clear();
            _bindStarted = Time.realtimeSinceStartup;
            if (ReferenceEquals(SimulationInstrumentation.Observer, this)) SimulationInstrumentation.Observer = null;
            if (_world != null)
            {
                if (_world.Input && ReferenceEquals(_world.Input.ScriptedInput, this)) _world.Input.ScriptedInput = null;
                _world.Dispose(); _world = null;
            }
            if (_probeRunner && _probeRunner.IsRunning && _probe) _probeRunner.RemoveGlobal(_probe);
            if (_probeRunner && _sceneCallbacks != null) _probeRunner.RemoveCallbacks(_sceneCallbacks);
            _sceneCallbacks = null;
            if (_probe) Destroy(_probe);
            _probe = null; _probeRunner = null;
        }
        private void OnDestroy()
        {
            if (_config == null) return;
            Stop(false, "objeto_QA_destruido");
            SceneManager.sceneLoaded -= SceneLoaded;
            Application.logMessageReceived -= Log;
            if (ReferenceEquals(SimulationInstrumentation.BootInput, this)) SimulationInstrumentation.BootInput = null;
        }
        private void OnApplicationQuit()
        {
            if (_config != null) Stop(CampaignQaRuntime.ExpectedQuit, CampaignQaRuntime.ExpectedQuit
                ? "salida_programada_QA" : "salida_antes_de_fin");
        }
    }
}
