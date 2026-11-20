using System;
using System.IO;
using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Networking.FusionAdapter;
using Fracture.Offline;
using Fracture.UI;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.QA
{
    /// <summary>
    /// Control de dos Players por archivos, solo con CLI QA válida. No acepta conexiones,
    /// modifica reglas ni carga destinos de campaña: el menú y gateway conservan esos caminos.
    /// </summary>
    public sealed class CampaignQaRuntime : MonoBehaviour, IScriptedPlayerInput, IScriptedInputClock
    {
        [Serializable] private sealed class Trace
        {
            public string eventName = "", phase = "", level = "";
            public bool ready = false;
        }
        [Serializable] private sealed class BodyPose
        {
            public int catalog;
            public Vector3 position;
        }
        [Serializable] private sealed class Checkpoint
        {
            public int player, checkpoint;
        }
        [Serializable] private sealed class Evidence
        {
            public string eventName, detail, phase, level, scene, command, runner;
            public long utcTicks;
            public int id, tick, runners, gateways, rawGateways, avatars, avatarObjects, missions, campaigns, worlds, offline, closing, inactive;
            public bool menu, notice, ready, first, second, completed, loadingActive, transitioning;
            public bool n2Available;
            public string progress;
            public string run, room, players, target, message, presentation;
            public int player;
            public ulong epoch, operation;
            public bool canRestart;
            public double countdownSeconds, deltaTime;
            public string q3Role, q3Trial, restartPolicy;
            public long inputTick, pressTick, deadlineTick, releaseTick, requestTick = -1, decisionTick = -1;
            public int requester, marginTicks, holdTicks, checkpointTicks;
            public float restartHold;
            public BodyPose[] bodies;
            public Checkpoint[] checkpoints;
        }

        private static CampaignQaRuntime _instance;
        public static bool ExpectedQuit { get; private set; }
        private readonly CampaignQaControl _control = new CampaignQaControl();
        private FusionSessionGateway _gateway;
        private NetworkRunner _runner;
        private N1bNetworkCallbacks _callbacks;
        private Trace _trace = new Trace();
        private string _lastCensus, _command;
        private bool _busy, _sawCountdown, _mutating;
        private int _sceneDoneFrame = -10;
        private bool _sceneLoading;
        private double _nextPoll, _mutationAt;
        private int _closing, _inactive;
        private Checkpoint[] _mutationCheckpoints;
        private NetManipulableBody _mutationBody;
        private FusionCampaignAdapter _campaign;
        private CampaignSnapshot _published;
        private PlayerInputReader _retryInput;
        private IScriptedPlayerInput _previousInput;
        private bool? _lastRetryHeld;
        private CampaignQaTickPlan _q3Plan;
        private CampaignFlow _observedFlow;
        private long _q3Deadline, _q3InputTick, _q3Request = -1, _q3Decision = -1;
        private int _q3Requester;
        private ulong _q3Epoch;
        private long _q3ArrivalTick, _q3FreshTick;
        private bool _q3Checked, _q3Done;
        private float _q3RestartHold;
        private int _q3CheckpointTicks;
        private static readonly System.Reflection.FieldInfo FlowField = typeof(FusionCampaignAdapter).GetField("_flow",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        private bool Q3 => CampaignQaCommandLine.Current.Q3Role != null;
        private bool Q3Actor => Q3 && _runner && (_runner.IsServer ? "Host" : "Client") == CampaignQaCommandLine.Current.Q3Role;
        public bool UseInputTick => true;

        internal static void Boot()
        {
            _instance = null;
            ExpectedQuit = false;
            var qa = CampaignQaCommandLine.Current;
            if (!qa.IsValid || (qa.ControlPath == null && qa.QuitAt == null)) return;
            if (qa.ControlPath != null && !SafeControlPath(qa.ControlPath))
            { Debug.LogError("[QA-Campaign-Control] control fuera de QA_Salida o en un enlace"); return; }
            var go = new GameObject("QA-Campaign-Control");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<CampaignQaRuntime>();
            if (_instance.Q3)
            {
                Application.logMessageReceived += _instance.ObserveLifeRequest;
                SceneManager.sceneLoaded += _instance.Q3SceneLoaded;
                _instance.Emit("q3_capabilities", "q3-v2;D028-first-press;tick-input;NetLife-log;CampaignFlow-event;no-rule-override");
            }
            _instance.Emit("capabilities", "q456-v2");
            _instance.Emit("q1_capabilities", "q1-v2;snapshot-event;retry-scripted-input;scenes=" + string.Join(",", Enumerable.Range(0,
                SceneManager.sceneCountInBuildSettings).Select(SceneUtility.GetScenePathByBuildIndex)));
        }

        private static bool SafeControlPath(string path)
        {
            if (!Path.IsPathRooted(path)) return false;
            var parent = new DirectoryInfo(Path.GetDirectoryName(Path.GetFullPath(path)));
            bool qa = false;
            while (parent != null)
            {
                if (parent.Name == "QA_Salida") qa = true;
                if (parent.Exists && (parent.Attributes & FileAttributes.ReparsePoint) != 0) return false;
                parent = parent.Parent;
            }
            return qa && (!File.Exists(path) || (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0);
        }

        internal static void ObserveTrace(string message)
        {
            const string prefix = "[QA-Campaign] ";
            if (!_instance || !message.StartsWith(prefix, StringComparison.Ordinal)) return;
            try
            {
                var trace = JsonUtility.FromJson<Trace>(message.Substring(prefix.Length));
                if (trace == null || string.IsNullOrEmpty(trace.eventName)) return;
                _instance._trace = trace;
                if (trace.phase == "VictoryCountdown") _instance._sawCountdown = true;
                if (ExpectedQuit && (trace.eventName == "scene_done" || (trace.phase == "Playing" && trace.level == "N2")))
                    _instance.Emit("after_quit_trace", trace.eventName);
                _instance.MaybeQuit(trace.eventName);
            }
            catch (ArgumentException) { /* El validador externo rechaza trazas incompletas. */ }
        }

        private string Phase => _gateway && _gateway.Campaign != null && _gateway.Campaign.IsActive
            ? _gateway.Campaign.Snapshot.State.ToString() : _trace.phase;

        private void Update()
        {
            try
            {
                if (Q3)
                {
                    // Cada frame: enlazar antes del primer input de la escena nueva.
                    Attach(); BindQ3Input(); AdvanceQ3();
                }
                if (Time.realtimeSinceStartupAsDouble < _nextPoll) return;
                _nextPoll = Time.realtimeSinceStartupAsDouble + .1;
                Attach();
                // Fuera del publicador del snapshot: le permite terminar el cierre de admisión.
                // Solo el host sin pareja puede detener aquí el hilo durante el aviso QA.
                if (!_control.LoadingActive) MaybeWindow();
                string path = CampaignQaCommandLine.Current.ControlPath;
                if (!_busy && path != null && SafeControlPath(path) && File.Exists(path)
                    && _control.TryTake(File.ReadAllText(path), out string command)) Execute(command);
                if (_mutating && Time.realtimeSinceStartupAsDouble - _mutationAt > .2)
                {
                    var changed = Capture("mutation_done", "");
                    bool advanced = changed.checkpoints.Length == _mutationCheckpoints.Length
                        && changed.checkpoints.All(cp => _mutationCheckpoints.Any(old => old.player == cp.player && old.checkpoint != cp.checkpoint));
                    if (advanced || Time.realtimeSinceStartupAsDouble - _mutationAt > 5)
                    {
                        _mutating = false;
                        if (advanced && _mutationBody)
                        {
                            var rb = _mutationBody.GetComponent<Rigidbody>();
                            // rb.position no actualiza transform hasta el paso de física: se mueven ambos
                            // para que el censo y la réplica observen la caja desplazada antes de cerrar.
                            var moved = _mutationBody.transform.position + Vector3.up * 4;
                            rb.linearVelocity = rb.angularVelocity = Vector3.zero;
                            _mutationBody.transform.position = moved;
                            rb.position = moved;
                            UnityEngine.Physics.SyncTransforms();
                        }
                        Emit("mutation_done", advanced ? "preparacion_artificial;checkpoint_observado;caja_desplazada"
                            : "preparacion_artificial;checkpoint_no_avanzado");
                    }
                }
                var census = Capture("census", "");
                string signature = JsonUtility.ToJson(census);
                // El reloj/tick no generan otra línea; sí todos los cambios de composición/estado.
                census.utcTicks = DateTime.UtcNow.Ticks;
                census.tick = _runner && _runner.IsRunning ? _runner.Tick.Raw : 0;
                if (signature != _lastCensus) { _lastCensus = signature; Write(census); }
            }
            catch (IOException) { /* El archivo puede estar siendo sustituido: reintentar. */ }
            catch (Exception e) { Debug.LogError("[QA-Campaign-Control] " + e); enabled = false; }
        }

        private void Attach()
        {
            var gateway = FusionSessionGateway.Active;
            if (!gateway) gateway = FindAnyObjectByType<FusionSessionGateway>();
            if (_gateway != gateway)
            {
                if (_gateway) _gateway.SessionStateChanged -= SessionChanged;
                _gateway = gateway;
                if (_gateway) _gateway.SessionStateChanged += SessionChanged;
            }
            var campaign = _gateway ? _gateway.Campaign : null;
            if (_campaign != campaign)
            {
                if (_campaign) _campaign.SnapshotChanged -= CampaignChanged;
                _campaign = campaign; _published = default;
                if (_campaign) _campaign.SnapshotChanged += CampaignChanged;
            }
            ObserveFlow();
            var runner = FindObjectsByType<NetworkRunner>(FindObjectsInactive.Include)
                .FirstOrDefault(r => r.IsRunning);
            if (_runner == runner) return;
            if (_runner && _callbacks != null) _runner.RemoveCallbacks(_callbacks);
            _runner = runner;
            _callbacks = null;
            _sceneLoading = false;
            _control.SceneDone();
            if (!_runner) return;
            _callbacks = new N1bNetworkCallbacks(Callback, observeScenes: true);
            _runner.AddCallbacks(_callbacks);
            Emit("callback_bound", "un_observador_por_runner");
        }

        private void Callback(string name, string detail)
        {
            if (name == "scene_start" && !Q3) EndRetry(transitioning: true);
            if (name == "scene_start") _control.SceneStarted(_sawCountdown);
            if (name == "scene_start") _sceneLoading = true;
            if (name == "scene_done") { _control.SceneDone(); _sceneDoneFrame = Time.frameCount; _sceneLoading = false; }
            if (name == "scene_done" && Q3) BindQ3Input();
            Emit(name, detail);
            MaybeQuit(name);
            if (name == "scene_start") MaybeWindow();
        }
        private void MaybeWindow()
        {
            var qa = CampaignQaCommandLine.Current;
            if (_runner && _runner.IsServer && _control.TakeWindowAt(qa.WindowAt, Phase, _sawCountdown,
                qa.Solo, qa.WindowMilliseconds))
            {
                string detail = "target=" + qa.WindowAt + ";artificial_main_thread_stall_ms=" + qa.WindowMilliseconds;
                Emit("window_begin", detail);
                // Solo QA: permite observar el rechazo en Photon durante una carga local muy breve.
                // No extiende ticks/reglas ni abre admisión. No representa latencia de dos equipos.
                System.Threading.Thread.Sleep(qa.WindowMilliseconds);
                Emit("window_end", detail);
            }
        }
        private void SessionChanged(SessionSnapshot snapshot)
        {
            if (snapshot.State == SessionState.Closing) ++_closing;
            if (snapshot.State == SessionState.Inactive) ++_inactive;
            Emit("session", snapshot.State + ";reason=" + snapshot.LastReason);
        }
        private void MaybeQuit(string eventName)
        {
            string phase = Phase;
            var target = CampaignQaCommandLine.Current.QuitAt;
            // Loading se dispara en el propio callback del cliente, sin esperar otro snapshot/frame.
            if (target == "Loading" && eventName != "scene_start") return;
            if (_control.TakeQuitAt(target, phase, _sawCountdown)) Quit(target == "Loading");
        }
        private void Quit(bool immediate = false)
        {
            if (immediate && Application.isEditor)
                throw new InvalidOperationException("cierre QA síncrono requiere Player independiente");
            ExpectedQuit = true;
            Emit("quit_requested", immediate ? "scene_start" : "cierre_programado_en_fase_observada");
            if (immediate)
            {
                // Application.Quit se difiere al final del frame: una carga de 14 ms puede acabar
                // antes. Solo QA en PC: salida síncrona abrupta para probar pérdida del peer en carga.
                Emit("quit_actual", "qa_process_exit_on_scene_start");
                // Environment.Exit se bloquea en el Player (hilos de Fusion); se termina el proceso.
                System.Diagnostics.Process.GetCurrentProcess().Kill();
                return;
            }
            Application.Quit(0);
        }

        private async void Execute(string command)
        {
            _command = command;
            Emit("command", command);
            try
            {
                if (command == "sample") { Emit("sample", ""); return; }
                if (command == "quit") { Quit(); return; }
                if (command == "mutate") { Mutate(); return; }
                if (command == "retry")
                {
                    BeginRetry(); Emit("command_done", command); return;
                }
                _busy = true;
                if (command == "menu")
                {
                    EndRetry();
                    if (!_gateway) throw new InvalidOperationException("menu sin gateway");
                    // Misma ruta que F10 (SessionDebugMenu.ReturnToMenu): cierre, limpieza, menú y
                    // DestroySessionRoot. Sin esta última, el gateway sobrevivía al ciclo siguiente.
                    var debugMenu = FindAnyObjectByType<SessionDebugMenu>();
                    if (!debugMenu) throw new InvalidOperationException("menu sin SessionDebugMenu");
                    debugMenu.ReturnToMenu();
                    double limit = Time.realtimeSinceStartupAsDouble + 15;
                    while (!FindAnyObjectByType<MainMenuController>() || FindObjectsByType<FusionSessionGateway>(
                        FindObjectsInactive.Include).Length != 0)
                    {
                        if (Time.realtimeSinceStartupAsDouble > limit) throw new TimeoutException("menu sin cierre limpio");
                        await Awaitable.NextFrameAsync();
                    }
                }
                else
                {
                    if (!FindAnyObjectByType<MainMenuController>() || FindObjectsByType<NetworkRunner>(
                        FindObjectsInactive.Include).Length != 0)
                        throw new InvalidOperationException("arranque fuera de menu limpio");
                    var action = command == "join" ? CampaignQaAction.Join
                        : command == "continue" ? CampaignQaAction.Continue : CampaignQaAction.New;
                    if (!CampaignQaCommandLine.Current.RearmForQa(action)) throw new InvalidOperationException("rearme QA rechazado");
                    _trace = new Trace(); _sawCountdown = false; _control.ResetTransition();
                    SceneManager.LoadScene("Menu_Principal");
                }
                Emit("command_done", command);
            }
            catch (Exception e) { Debug.LogError("[QA-Campaign-Control] orden " + command + ": " + e); }
            finally { _busy = false; }
        }

        /// <summary>
        /// El descriptor pasivo del destino (sin runner, en otra escena que el gateway activo) vive hasta
        /// el Destroy diferido de RetireScene, al final del frame de OnSceneLoadDone. Solo entre
        /// OnSceneLoadStart y el frame siguiente a OnSceneLoadDone se descuenta como máximo uno, en host y cliente; cualquier otro gateway
        /// sobrante sigue contando como duplicado. rawGateways conserva el recuento bruto.
        /// </summary>
        private int GatewayCensus(out int raw)
        {
            var all = FindObjectsByType<FusionSessionGateway>(FindObjectsInactive.Include);
            raw = all.Length;
            var active = FusionSessionGateway.Active;
            if ((!_sceneLoading && Time.frameCount - _sceneDoneFrame > 1) || !active) return raw;
            bool passive = all.Any(g => g != active && g.Runner == null && g.gameObject.scene != active.gameObject.scene);
            return passive ? raw - 1 : raw;
        }

        /// <summary>
        /// En el cliente, DeltaTime lee RuntimeConfig y lanza hasta el primer estado del servidor;
        /// sin esta guarda, el catch de Update desactivaba el controlador y no había más censos.
        /// </summary>
        private float SafeDeltaTime()
        {
            if (!_runner || !_runner.IsRunning) return 0;
            try { return _runner.DeltaTime; }
            catch (InvalidOperationException) { return 0; }
        }

        private Evidence Capture(string name, string detail)
        {
            var mission = NetMissionState.Current;
            var world = NetMissionWorld.Instance;
            var players = NetPlayer.All.Where(p => p && p.Object && p.Object.IsValid).ToArray();
            var evidence = new Evidence {
                eventName = name, detail = detail, command = _command, id = _control.LastId,
                phase = Phase, level = _published.IsValid ? _published.Current.Id.ToString() : _trace.level,
                ready = _published.IsValid ? _gateway && _gateway.LocalAvatar && _gateway.LocalAvatar.Object
                    && _gateway.LocalAvatar.Object.IsValid && _gateway.LocalAvatar.CampaignReady
                    && _gateway.LocalAvatar.CampaignEpoch == _published.Epoch : _trace.ready,
                scene = SceneManager.GetActiveScene().name,
                run = _published.IsValid ? _published.RunId.ToString() : "",
                epoch = _published.Epoch, operation = _published.OperationId,
                target = _published.IsValid ? _published.Target.Id.ToString() : "",
                message = _published.Message ?? "", canRestart = _published.CanRestart,
                presentation = CampaignPresentation.Format(_published, _runner && _runner.IsRunning
                    ? _runner.Tick.Raw * (double)SafeDeltaTime() : 0),
                countdownSeconds = _campaign && _campaign.Data ? _campaign.Data.VictoryCountdownSeconds : 0,
                deltaTime = SafeDeltaTime(),
                q3Role = CampaignQaCommandLine.Current.Q3Role, q3Trial = CampaignQaCommandLine.Current.Q3Trial,
                marginTicks = CampaignQaCommandLine.Current.Q3Margin,
                restartPolicy = _campaign && _campaign.Data ? _campaign.Data.RestartDuringCountdown.ToString() : "",
                deadlineTick = _q3Deadline, pressTick = _q3Plan?.PressTick ?? 0,
                holdTicks = _q3Plan?.HoldTicks ?? 0,
                checkpointTicks = _q3CheckpointTicks, releaseTick = _q3Plan?.ReleaseTick ?? 0,
                inputTick = _q3InputTick, requestTick = _q3Request, decisionTick = _q3Decision,
                requester = _q3Requester, restartHold = _q3RestartHold,
                room = _runner && _runner.IsRunning ? _runner.SessionInfo.Name : "",
                player = _runner && _runner.IsRunning ? _runner.LocalPlayer.PlayerId : -1,
                players = _runner && _runner.IsRunning ? string.Join(",", _runner.ActivePlayers
                    .Select(p => p.PlayerId).OrderBy(p => p)) : "",
                runner = _runner ? _runner.GetEntityId().ToString() : null,
                runners = FindObjectsByType<NetworkRunner>(FindObjectsInactive.Include).Length,
                gateways = GatewayCensus(out int rawGateways), rawGateways = rawGateways,
                avatars = players.Length,
                avatarObjects = FindObjectsByType<NetPlayer>(FindObjectsInactive.Include).Length,
                missions = FindObjectsByType<NetMissionState>(FindObjectsInactive.Include).Length,
                campaigns = FindObjectsByType<NetCampaignState>(FindObjectsInactive.Include).Length,
                worlds = FindObjectsByType<NetMissionWorld>(FindObjectsInactive.Include).Length,
                // Solo drivers en marcha: la Composicion_Offline inactiva de la escena de red no cuenta (D-041).
                offline = FindObjectsByType<OfflineSimulationDriver>(FindObjectsInactive.Exclude).Count(d => d.isActiveAndEnabled),
                menu = FindAnyObjectByType<MainMenuController>() != null,
                notice = FindObjectsByType<TMP_Text>().Any(t => t && t.isActiveAndEnabled && t.text != null
                    && (t.text.Contains("host salió") || t.text.Contains("conexión"))),
                closing = _closing, inactive = _inactive,
                loadingActive = _control.LoadingActive,
                // Observación de la tabla real del Player, sin consultar EditorBuildSettings ni intentar cargar N2.
                n2Available = Enumerable.Range(0, SceneManager.sceneCountInBuildSettings).Any(i =>
                    Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i)) == "N2_CampoMagnetico"),
                progress = PlayerPrefs.GetString(CampaignQaCommandLine.Current.ProgressKey, ""),
                transitioning = _sawCountdown,
                first = mission && mission.Object && mission.Object.IsValid && mission.FirstActivated,
                second = mission && mission.Object && mission.Object.IsValid && mission.SecondActivated,
                completed = mission && mission.Object && mission.Object.IsValid && mission.Completed,
                bodies = FindObjectsByType<NetManipulableBody>()
                    .Where(b => b.Object && b.Object.IsValid).OrderBy(b => b.CatalogId)
                    .Select(b => new BodyPose { catalog = b.CatalogId, position = b.transform.position }).ToArray(),
                checkpoints = world && world.IsHostReady && _runner && _runner.IsServer
                    ? players.OrderBy(p => p.Object.InputAuthority.PlayerId).Select(p => new Checkpoint {
                        player = p.Object.InputAuthority.PlayerId,
                        checkpoint = (int)world.Director.GetCheckpoint(new PlayerId((ulong)p.Object.InputAuthority.PlayerId)).Value }).ToArray()
                    : Array.Empty<Checkpoint>()
            };
            return evidence;
        }
        private void Emit(string name, string detail)
        {
            var evidence = Capture(name, detail);
            evidence.utcTicks = DateTime.UtcNow.Ticks;
            evidence.tick = _runner && _runner.IsRunning ? _runner.Tick.Raw : 0;
            Write(evidence);
        }
        private static void Write(Evidence evidence) => Debug.Log("[QA-Campaign-Control] " + JsonUtility.ToJson(evidence));

        private void CampaignChanged(CampaignSnapshot snapshot)
        {
            bool changed = !_published.IsValid || _published.RunId != snapshot.RunId
                || _published.State != snapshot.State || _published.Epoch != snapshot.Epoch
                || _published.OperationId != snapshot.OperationId || _published.Target.Id != snapshot.Target.Id
                || _published.Message != snapshot.Message || _published.CanRestart != snapshot.CanRestart;
            _published = snapshot;
            if (Q3 && snapshot.State == CampaignState.VictoryCountdown)
            {
                _q3Deadline = (long)Math.Round(snapshot.CountdownUntil / SafeDeltaTime());
                if (Q3Actor && _q3Plan == null) ArmQ3(snapshot);
            }
            if (changed && snapshot.IsValid) Emit("campaign_snapshot", "SnapshotChanged");
        }

        // Lectura del flujo privado solo en QA. No sustituye métodos, fuerzas, datos ni decisiones.
        // Su evento sucede dentro de Step, antes de Pump/retirada: conserva el tick de decisión real.
        private void ObserveFlow()
        {
            if (!Q3) return;
            var flow = _campaign ? FlowField?.GetValue(_campaign) as CampaignFlow : null;
            if (ReferenceEquals(flow, _observedFlow)) return;
            if (_observedFlow != null) _observedFlow.SnapshotChanged -= Q3FlowChanged;
            _observedFlow = flow;
            if (flow != null) flow.SnapshotChanged += Q3FlowChanged;
        }
        private void Q3FlowChanged(CampaignSnapshot snapshot)
        {
            if (snapshot.State == CampaignState.VictoryCountdown)
                _q3Deadline = (long)Math.Ceiling(snapshot.CountdownUntil / (double)SafeDeltaTime());
            if (snapshot.State != CampaignState.Loading) return;
            _q3Decision = _runner.Tick.Raw;
            var evidence = Capture("q3_decision", "CampaignFlow.SnapshotChanged;inside-Step");
            evidence.phase = snapshot.State.ToString(); evidence.target = snapshot.Target.Id.ToString();
            evidence.epoch = snapshot.Epoch; evidence.operation = snapshot.OperationId;
            evidence.canRestart = snapshot.CanRestart; evidence.tick = _runner.Tick.Raw;
            evidence.utcTicks = DateTime.UtcNow.Ticks;
            Write(evidence);
        }
        private void ObserveLifeRequest(string message, string stack, UnityEngine.LogType type)
        {
            if (!_runner || !_runner.IsServer || _runner.IsResimulation || !_campaign) return;
            foreach (var life in NetLife.All)
            {
                if (!life || !life.Object || !life.Object.IsValid || life.Runner != _runner) continue;
                if (message != "[Vida] jugador " + life.Object.InputAuthority + " reinicia la misión (D-028)") continue;
                // NetLife escribe exactamente al salir RetryAction.RestartMission, antes de RequestRestart.
                _q3Request = _runner.Tick.Raw; _q3Requester = life.Object.InputAuthority.PlayerId;
                var evidence = Capture("q3_request", "NetLife.RestartMission;before-RequestRestart");
                if (_observedFlow != null) evidence.phase = _observedFlow.Snapshot.State.ToString();
                evidence.tick = _runner.Tick.Raw; evidence.utcTicks = DateTime.UtcNow.Ticks;
                Write(evidence);
                return;
            }
        }
        private void ArmQ3(CampaignSnapshot snapshot)
        {
            var qa = CampaignQaCommandLine.Current;
            var life = _gateway.LocalAvatar ? _gateway.LocalAvatar.GetComponent<NetLife>() : null;
            if (!life || !_gateway.LocalAvatar.CampaignReady || SafeDeltaTime() <= 0)
                throw new InvalidOperationException("Q3 sin avatar listo/delta");
            _q3RestartHold = life.RestartHold;
            _q3CheckpointTicks = CampaignQaTickPlan.DurationTicks(life.CheckpointHold, SafeDeltaTime());
            int offset = qa.Q3Trial == "early" ? -qa.Q3Margin : qa.Q3Trial == "late" ? qa.Q3Margin : 0;
            // El umbral en juego solo dimensiona la observación y la pulsación nueva en destino.
            // Durante el aviso D-028 pide reinicio en el primer flanco, sin esperar este umbral.
            var probe = new RetryHold(life.CheckpointHold, life.RestartHold);
            int holdTicks = 0;
            for (int i = 1; i <= CampaignQaTickPlan.DurationTicks(life.RestartHold, SafeDeltaTime()) + 2; ++i)
            {
                var step = new SimulationStep((ulong)i, SafeDeltaTime(), i * (double)SafeDeltaTime());
                if (probe.Advance(true, step, false) == RetryAction.RestartMission) { holdTicks = i; break; }
            }
            if (holdTicks == 0) throw new InvalidOperationException("Q3 no pudo medir RetryHold puro");
            _q3Plan = new CampaignQaTickPlan(_q3Deadline, holdTicks, offset);
            _q3Epoch = snapshot.Epoch;
            if (_q3Plan.PressTick <= _runner.Tick.Raw + 1)
                throw new InvalidOperationException("SIN EVIDENCIA: Q3 no alcanzó a armar liberación antes del primer tick held");
            BindQ3Input();
            Emit("q3_armed", "PlayerInputReader.ScriptedInput;D028-first-press;scheduled-not-received");
        }
        private void Q3SceneLoaded(Scene scene, LoadSceneMode mode) => BindQ3Input();
        private void BindQ3Input()
        {
            if (!Q3Actor || _q3Plan == null) return;
            // El descriptor referencia la entrada Network aun con ambas composiciones inactivas.
            // No elegir un Reader arbitrario: también existe la entrada de Offline en la escena.
            var scene = SceneManager.GetActiveScene();
            var fields = typeof(FusionSessionGateway).GetFields(System.Reflection.BindingFlags.Instance
                | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)
                .Where(f => f.FieldType == typeof(PlayerInputReader)).ToArray();
            var input = FindObjectsByType<FusionSessionGateway>(FindObjectsInactive.Include)
                .OrderBy(g => g.gameObject.scene == scene ? 0 : 1)
                .SelectMany(g => fields.Select(f => f.GetValue(g) as PlayerInputReader))
                .FirstOrDefault(i => i && i.gameObject.scene == scene);
            if (!input || ReferenceEquals(input.ScriptedInput, this)) return;
            _retryInput = input; _previousInput = input.ScriptedInput; input.ScriptedInput = this;
            Emit("q3_input_bound", "scene-input;held-state-preserved");
        }
        private void AdvanceQ3()
        {
            if (!Q3Actor || _q3Plan == null || _q3Done || !_published.IsValid || !_gateway.LocalAvatar
                || !_gateway.LocalAvatar.Object || !_gateway.LocalAvatar.Object.IsValid
                || !_gateway.LocalAvatar.CampaignReady || _published.State != CampaignState.Playing) return;
            long tick = _runner.Tick.Raw;
            if (!_q3Checked && _published.Epoch > _q3Epoch + 1)
                throw new InvalidOperationException("Q3 R arrastrada causó otra transición antes de soltarla");
            if (_published.Epoch == _q3Epoch + 1)
            {
                if (_q3ArrivalTick == 0)
                {
                    _q3ArrivalTick = tick;
                    _q3Plan.ObserveArrival(tick, _q3CheckpointTicks);
                    Emit("q3_arrival", "first-arrival");
                }
                bool checkedInput = _q3Plan.StartsInDestination
                    ? _q3InputTick >= _q3Plan.ReleaseTick && _lastRetryHeld == false
                    : tick - _q3ArrivalTick > _q3Plan.HoldTicks + CampaignQaCommandLine.Current.Q3Margin;
                if (!_q3Checked && checkedInput)
                {
                    _q3Checked = true;
                    Emit(_q3Plan.StartsInDestination ? "q3_postdeadline_checked" : "q3_held_checked",
                        _q3Plan.StartsInDestination ? "destination-press-released-before-checkpoint" : "held-through-load-no-second-restart");
                    _q3FreshTick = tick + CampaignQaTickPlan.DurationTicks(.5, SafeDeltaTime());
                    Emit("q3_fresh_armed", "release-then-press");
                }
            }
            else if (_q3Checked && _published.Epoch == _q3Epoch + 2)
            { _q3Done = true; Emit("q3_done", "fresh-press-restarted-current-level"); }
        }

        private void BeginRetry()
        {
            if (!CampaignQaCommandLine.Current.IsValid || !_runner || !_runner.IsRunning || !_campaign
                || !_published.IsValid || _published.State != CampaignState.Unavailable || !_published.CanRestart
                || !_gateway.LocalAvatar || !_gateway.LocalAvatar.CampaignReady || _control.RetryActive)
                throw new InvalidOperationException("retry requiere campaña QA lista en Unavailable");
            var life = _gateway.LocalAvatar.GetComponent<NetLife>();
            _retryInput = FindAnyObjectByType<PlayerInputReader>();
            if (!life || !_retryInput) throw new InvalidOperationException("retry sin vida/entrada local");
            _previousInput = _retryInput.ScriptedInput;
            _control.BeginRetry(life.RestartHold);
            _lastRetryHeld = null;
            // Mismo puerto QA que EquivalenceRunner. El mapper de producción conserva generación,
            // época y CampaignReady; NetLife del host cuenta R y decide el reinicio común.
            _retryInput.ScriptedInput = this;
            Emit("retry_armed", "PlayerInputReader.ScriptedInput;RestartHold=" + life.RestartHold);
        }

        public PlayerInputFrame Sample(in SimulationStep step)
        {
            bool held = Q3 ? _q3Plan != null && !_q3Done && (_q3FreshTick > 0
                ? (long)step.Tick >= _q3FreshTick : _q3Plan.Held((long)step.Tick)) : _control.RetryHeld(step);
            _q3InputTick = (long)step.Tick;
            if (_lastRetryHeld != held)
            {
                _lastRetryHeld = held;
                Emit(Q3 ? "q3_input" : "retry_input", held ? "held" : "released");
            }
            return new PlayerInputFrame(Vector2.zero, _gateway && _gateway.LocalAvatar
                ? _gateway.LocalAvatar.transform.eulerAngles.y : 0, 0, false, false, 0, retryHeld: held);
        }
        private void EndRetry(bool transitioning = false)
        {
            _control.EndRetry();
            // El guion T1 antiguo no debe volver a muestrear un mundo que ya se está retirando.
            if (_retryInput && ReferenceEquals(_retryInput.ScriptedInput, this))
                _retryInput.ScriptedInput = transitioning ? null : _previousInput;
            _retryInput = null; _previousInput = null;
        }

        private void Mutate()
        {
            if (!_runner || !_runner.IsServer || Phase != "Playing" || _trace.level != "N2")
                throw new InvalidOperationException("mutate requiere host N2 Playing");
            // Checkpoint referencia su volumen en _volume (puede estar en otro objeto); solo lectura QA.
            var volumeField = typeof(Fracture.Missions.Checkpoint).GetField("_volume",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var checkpoint = FindObjectsByType<Fracture.Missions.Checkpoint>()
                .Where(c => c.IsConfigured && !c.IsInitial)
                .Select(c => volumeField?.GetValue(c) as BoxCollider).Where(c => c && c.isTrigger)
                .OrderByDescending(c => c.bounds.center.z).FirstOrDefault();
            var body = FindObjectsByType<NetManipulableBody>()
                .Where(b => b.Object && b.Object.IsValid).OrderBy(b => b.CatalogId).FirstOrDefault();
            if (!checkpoint || !body) throw new InvalidOperationException("sin trigger de checkpoint o caja N2");
            _mutationCheckpoints = Capture("", "").checkpoints;
            _mutationBody = body;
            Emit("mutation_before", "preparacion_artificial;trigger=" + checkpoint.name);
            foreach (var player in NetPlayer.All.Where(p => p && p.Object && p.Object.IsValid && p.Runner == _runner))
            {
                var pose = new Pose(checkpoint.bounds.center, Quaternion.identity);
                player.GetComponent<NetworkCharacterController>().Teleport(NetSpawnSelection.AvatarPosition(pose), pose.rotation);
            }
            UnityEngine.Physics.SyncTransforms();
            _mutating = true; _mutationAt = Time.realtimeSinceStartupAsDouble;
        }

        private void OnApplicationQuit() { if (ExpectedQuit) Emit("quit_actual", ""); }
        private void OnDestroy()
        {
            Application.logMessageReceived -= ObserveLifeRequest;
            SceneManager.sceneLoaded -= Q3SceneLoaded;
            if (_observedFlow != null) _observedFlow.SnapshotChanged -= Q3FlowChanged;
            EndRetry();
            if (_campaign) _campaign.SnapshotChanged -= CampaignChanged;
            if (_gateway) _gateway.SessionStateChanged -= SessionChanged;
            if (_runner && _callbacks != null) _runner.RemoveCallbacks(_callbacks);
            if (_instance == this) _instance = null;
        }
    }
}
