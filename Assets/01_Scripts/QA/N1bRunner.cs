using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Networking.FusionAdapter;
using Fracture.Physics;
using Fracture.UI;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.QA
{
    /// <summary>
    /// QA-N1b, exclusivamente -fracture-n1b DIR -fracture-n1b-role Offline|Host|Cliente.
    /// Protocolo local de archivos: el lanzador escribe una orden atómica y espera su ack.
    /// Las colocaciones artificiales se registran; las acciones pasan por la entrada normal.
    /// No teje RPC ni cambia un adaptador Fusion, balance, admisión o reglas de juego.
    /// </summary>
    public sealed class N1bRunner : MonoBehaviour, IScriptedPlayerInput, IScriptedInputClock,
        IScriptedAbilityHold, ISimulationObserver
    {
        [Serializable] public sealed class Command
        {
            public int id;
            public string action = "idle", target = "C1", plan = "T1", load = "b";
            public float x, y, z, seconds = 2;
            public int tick;
            public bool peer;
        }
        [Serializable] public sealed class Status
        {
            public int id, tick, players, checkpoint, peerCheckpoint, errors, restarts, runners, avatars, bodies, missions, sentinels, physicsWorlds, closing, inactive;
            public bool ready, done, a, b, victory, neutral, gravity, free, menu, notice, focused;
            public string role, scene, action, sentinel, loadTarget, failure = "", loadVerdict = "";
            public float x, y, z;
        }
        [Serializable] private sealed class WindowMarker { public long start, end; public double duration; }
        private WindowMarker _marker;
        private string _folder, _role;
        private StreamWriter _csv;
        private EquivalenceWorld _world;
        private N1bSceneBank _bank;
        private bool _preparationPlaced, _preparationFall;
        private ManipulableBody[] _bodies;
        private EquivalenceFusionProbe _probe;
        private N1bNetworkCallbacks _callbacks;
        private NetworkRunner _runner;
        private NetworkRunner _callbackRunner;
        private FusionSessionGateway _gateway;
        private EquivalenceInputSequence _plan;
        private N1bDevicePreparation _devicePreparation;
        private Command _command = new Command();
        private Status _status = new Status();
        private SimulationStep _step;
        private N1bShotClock _shots = new N1bShotClock();
        private readonly Dictionary<ulong, PlayerInputFrame> _inputs = new Dictionary<ulong, PlayerInputFrame>();
        private readonly Dictionary<string, string> _observed = new Dictionary<string, string>();
        // Vive entre candidatos: Bind crea un mundo nuevo cada 100 ms mientras espera.
        private readonly HashSet<string> _bindDiagnostics = new HashSet<string>();
        private readonly List<Action> _unsubscribe = new List<Action>();
        private readonly Dictionary<string, Vector3> _beforeShot = new Dictionary<string, Vector3>();
        private readonly Dictionary<string, Vector3> _directions = new Dictionary<string, Vector3>();
        private readonly Dictionary<ManipulableBody, Vector3> _velocities = new Dictionary<ManipulableBody, Vector3>();
        private readonly Dictionary<string, (Vector3 Before, Vector3 After, ManipulationCapabilities Kind)> _applications
            = new Dictionary<string, (Vector3, Vector3, ManipulationCapabilities)>();
        private N1bLoadEvidence _load = new N1bLoadEvidence();
        private double _begin, _windowBegin = double.NaN, _windowDuration, _nextPoll, _nextState;
        private int _cycle = -1, _placedCycle = -1, _loadPhase = -1, _errors, _closing, _inactive;
        private uint _restartCount;
        private bool _done = true, _disposed, _fallPlaced, _windowEnded, _loadPresenceValid = true;
        private NetMissionWorld _missionWorld;
        private string _failure = "", _loadVerdict = "";
        private bool Laboratory => SceneManager.GetActiveScene().name == "Mision_Laboratorio";
        public bool UseInputTick => true;
        public bool AbilityHeld => false;
        private double Wall => Time.realtimeSinceStartupAsDouble;
        private double Elapsed => Wall - _begin;
        private bool Loading => _command.action == "load";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-fracture-n1b"), roleAt = Array.IndexOf(args, "-fracture-n1b-role");
            if (at < 0) return;
            if (at + 1 >= args.Length || roleAt < 0 || roleAt + 1 >= args.Length
                || Array.IndexOf(new[] { "Offline", "Host", "Cliente" }, args[roleAt + 1]) < 0
                || Array.IndexOf(args, "-fracture-qa-run") >= 0)
            { Debug.LogError("[QA-N1b] argumentos inválidos o dos arneses simultáneos"); return; }
            var go = new GameObject("QA-N1b"); DontDestroyOnLoad(go);
            go.AddComponent<N1bRunner>().Initialize(Path.GetFullPath(args[at + 1]), args[roleAt + 1]);
        }
        private void Initialize(string folder, string role)
        {
            _folder = folder; _role = role;
            Directory.CreateDirectory(folder);
            _csv = new StreamWriter(Path.Combine(folder, role + ".csv"), false);
            _csv.WriteLine("wall,tick,role,command,event,actor,target,value,x,y,z,detail"); _csv.Flush();
            SimulationInstrumentation.BootInput = this;
            Application.logMessageReceived += Log;
            SceneManager.sceneLoaded += SceneLoaded;
            FpsProbe.QaReady = () => _world != null && Loading && !_done
                && _devicePreparation != null && _devicePreparation.Started && _cycle >= 0
                && (!_runner || NetPlayer.All.Count(p => p && p.Object && p.Object.IsValid && p.Runner == _runner) == 2);
            Row("boot", "", "", "", Vector3.zero, Application.unityVersion);
        }
        private void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_world != null && _command.action == "retry") Done();
            Detach();
        }
        private void Update()
        {
            if (_disposed) return;
            if (_world != null && (!_world.Input || (_role != "Offline"
                && (!_runner || !_runner.IsRunning || !_world.Avatar || !_world.Avatar.Object || !_world.Avatar.Object.IsValid)))) Detach();
            if (Wall >= _nextPoll)
            {
                _nextPoll = Wall + .1;
                try
                {
                    AttachGateway();
                    if (_world == null && (N1bSceneBank.ForScene(SceneManager.GetActiveScene().name) != null || Laboratory)) Bind();
                    string path = Path.Combine(_folder, _role + ".command.json");
                    if (File.Exists(path))
                    {
                        var next = JsonUtility.FromJson<Command>(File.ReadAllText(path));
                        if (next != null && next.id > _command.id) Begin(next);
                    }
                    if (Loading && _world != null)
                    {
                        string windowPath = Path.Combine(_folder, "window.json");
                        if (File.Exists(windowPath)) ObserveWindow(JsonUtility.FromJson<WindowMarker>(File.ReadAllText(windowPath)));
                    }
                }
                catch (IOException) { /* Un reemplazo atómico concurrente se reintenta, sin fabricar un ack. */ }
                catch (Exception e) { Fail(e.GetType().Name + ":" + e.Message); }
            }
            if (!_done && Elapsed > 300 && !Loading) Fail("timeout_orden");
            if (!_done && _command.action == "leave" && Elapsed > 1 && FindFirstObjectByType<MainMenuController>()
                && FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None).Length == 0) Done();
            if (Wall >= _nextState)
            {
                _nextState = Wall + .25;
                try { Publish(); _csv.Flush(); }
                catch (IOException) { }
                catch (Exception e) { Fail("estado:" + e.GetType().Name + ":" + e.Message); Detach(); }
            }
        }
        private void AttachGateway()
        {
            var gateway = FindFirstObjectByType<FusionSessionGateway>();
            if (gateway == _gateway) return;
            if (_gateway) _gateway.SessionStateChanged -= SessionChanged;
            _gateway = gateway;
            if (_gateway) _gateway.SessionStateChanged += SessionChanged;
        }
        private void SessionChanged(SessionSnapshot s)
        {
            if (s.State == SessionState.Closing) ++_closing;
            if (s.State == SessionState.Inactive) ++_inactive;
            Row("session", "", "", s.State.ToString(), Vector3.zero,
                "reason=" + s.LastReason + ";players=" + s.PlayerCount);
        }
        private void Bind()
        {
            _bank = N1bSceneBank.ForScene(SceneManager.GetActiveScene().name);
            var world = new EquivalenceWorld(Event);
            bool bound = false;
            string stage = "world";
            try
            {
                if (!world.Bind(Laboratory, _bank))
                {
                    BindDiagnostic("bind_wait", world.BindFailure, world.BindDetail);
                    return;
                }
                if (world.Role != _role)
                {
                    BindDiagnostic("bind_wait", "role", "expected=" + _role + ";actual=" + world.Role);
                    return;
                }
                stage = "attach";
                AttachWorld(world);
                bound = true;
            }
            catch (Exception e)
            {
                // Incluye IOException: el catch de Update solo debe silenciar reemplazos de órdenes.
                BindDiagnostic("harness_error", "bind_exception:" + stage + ":" + e.GetType().Name + ":" + e.Message,
                    "stage=" + world.BindStage + ";" + e);
            }
            finally
            {
                if (!bound)
                {
                    try
                    {
                        // Un fallo después de suscribir tampoco deja observadores/candidatos vivos.
                        if (ReferenceEquals(_world, world)) Detach(); else world.Dispose();
                    }
                    catch (Exception e)
                    {
                        BindDiagnostic("harness_error", "bind_cleanup:" + e.GetType().Name + ":" + e.Message, e.ToString());
                    }
                }
            }
        }
        private void BindDiagnostic(string name, string reason, string detail)
        {
            string scene = SceneManager.GetActiveScene().name;
            if (!_bindDiagnostics.Add(scene + ":" + name + ":" + reason)) return;
            if (name == "harness_error") ++_errors;
            Row(name, "", "Bind", reason, Vector3.zero, "scene=" + scene + ";" + detail);
            _csv.Flush();
        }
        private void AttachWorld(EquivalenceWorld world)
        {
            _world = world; _runner = world.Runner;
            world.Input.ScriptedInput = this;
            SimulationInstrumentation.Observer = this;
            if (_runner)
            {
                _probe = _runner.gameObject.AddComponent<EquivalenceFusionProbe>(); _runner.AddGlobal(_probe);
                if (_callbackRunner != _runner)
                {
                    RemoveCallbacks();
                    _callbackRunner = _runner;
                    _callbacks = new N1bNetworkCallbacks((name, value) => Row(name, "", "", value, Vector3.zero, ""));
                    _callbackRunner.AddCallbacks(_callbacks);
                }
                _missionWorld = NetMissionWorld.Instance;
                if (_world.Authority && _missionWorld) _missionWorld.RestartStarted += RestartStarted;
            }
            _bodies = FindObjectsByType<ManipulableBody>(FindObjectsSortMode.None);
            foreach (var body in _bodies)
            {
                if (!body.Id.IsValid || (_runner && (!body.TryGetComponent<NetManipulableBody>(out var net)
                    || !net.Object || !net.Object.IsValid))) continue;
                Action<ManipulationCapabilities> applied = kind =>
                {
                    if (!_world.Authority) return;
                    var rb = body.GetComponent<Rigidbody>();
                    string label = _world.QaLabel(body);
                    _applications[label] = (_velocities.TryGetValue(body, out var before) ? before : rb.linearVelocity,
                        rb.linearVelocity, kind);
                    _velocities[body] = rb.linearVelocity;
                    Row("application", "", label, kind.ToString(), rb.linearVelocity,
                        "mass=" + N(rb.mass) + ";limit=" + N(_world.QaPush.MaxSpeed) + ";impulse=" + N(_world.QaPush.Impulse)
                        + ";position=" + EquivalenceWorld.Vector(rb.position));
                };
                body.ManipulationAccepted += applied; _unsubscribe.Add(() => { if (body) body.ManipulationAccepted -= applied; });
            }
            _world.Capture();
            Row("bound", "", "", "1", _world.QaFeet, "free=" + (_world.Avatar
                ? NetSpawnSelection.IsFreeForPlayer(new Pose(_world.QaFeet, Quaternion.identity), _world.Player) : true));
        }
        private void RestartStarted() => Row("admission_restart", "", "", "closed=" + !_runner.SessionInfo.IsOpen,
            Vector3.zero, "restarting=" + _missionWorld.IsRestarting + ";tick=" + _runner.Tick.Raw);
        private void Begin(Command command)
        {
            _command = command; _done = false; _begin = Wall; _failure = "";
            _plan = null; _inputs.Clear(); _placedCycle = _cycle = _loadPhase = -1; _fallPlaced = false;
            _devicePreparation = null;
            Row("command", "", command.target, command.action, new Vector3(command.x, command.y, command.z),
                "scheduled_tick=" + command.tick + ";peer=" + command.peer);
            if (Array.IndexOf(new[] { "idle", "plan", "place", "body", "snapshot", "prepare_load", "load", "shot", "gravity", "interact", "retry", "leave" }, command.action) < 0)
            { Fail("orden_desconocida"); return; }
            if (command.action == "leave")
            {
                if (_gateway) Leave(); else Fail("sin_gateway");
                return;
            }
            if (_world == null) { Fail("sin_composicion"); return; }
            if (!_world.Authority && (command.action == "place" || command.action == "body" || command.action == "plan"))
            { Fail("preparacion_solo_autoridad"); return; }
            if (command.tick <= 0) command.tick = (int)_step.Tick + 32;
            if (command.action == "prepare_load")
            {
                if (!_world.Authority || _bank == null || !_bank.PrepareSentinel)
                { Fail("preparacion_no_disponible"); return; }
                command.target = "S1"; _preparationPlaced = _preparationFall = false;
                RequireLoadDevice(collector: true);
            }
            if (command.action == "plan")
            {
                if (!_world.Authority) { Fail("plan_solo_autoridad"); return; }
                _world.QaResetPlan();
                _plan = new EquivalenceInputSequence(command.plan, continuous: false);
            }
            if (command.action == "place") { _world.QaPlace(new Vector3(command.x, command.y, command.z), command.peer); Done(); }
            else if (command.action == "body") { _world.QaPlaceBody(command.target, new Vector3(command.x, command.y, command.z)); Done(); }
            else if (command.action == "snapshot") Done();
            else if (command.action == "load")
            {
                if (_bank == null || command.target != _bank.Target || (command.load != "b" && command.load != "c"))
                { Fail("banco_carga_invalido"); return; }
                // Basta con S1 neutralizado por el juego: la preparación FPS (prepare_load) o el plan T3 de T7-S1,
                // que pide la carga b sin prepare_load (Codex BX; Claude 25-nov).
                if (_world.Authority && _bank.PrepareSentinel
                    && _world.QaTarget("S1").GetComponent<SentinelController>().State != SentinelState.Neutralized)
                { Fail("banco_sin_preparar"); return; }
                _load = new N1bLoadEvidence(); _windowBegin = double.NaN; _windowEnded = false; _loadVerdict = "";
                _loadPresenceValid = true;
                // El cliente no concede permisos localmente: espera su propia réplica antes de medir.
                RequireLoadDevice(collector: _world.Authority);
                Row("load_bank", "", command.target, _bank.Key, V(_bank.BoxB),
                    "scene=" + _bank.Scene + ";catalog="
                    + _world.QaCatalog(_world.QaTarget(command.target).GetComponent<ManipulableBody>()) + ";template=" + _bank.TemplateName);
            }
        }
        private void RequireLoadDevice(bool collector)
        {
            var level = _bank.Key == "N1" ? LevelId.N1 : _bank.Key == "N2" ? LevelId.N2 : LevelId.N3;
            _devicePreparation = new N1bDevicePreparation(level, collector);
        }
        private bool PrepareLoadDevice(in SimulationStep step)
        {
            if (_devicePreparation == null || _devicePreparation.Started) return true;
            var source = _devicePreparation.Input;
            _world.PrepareDevice(source, step);
            if (source.Failure != null) { Fail(source.Failure); return false; }
            if (!_devicePreparation.TryStart(step, Wall, _command.tick, _command.action == "prepare_load")) return false;
            _command.tick = _devicePreparation.ScheduledTick;
            Row("load_preparation", "local", "", "ready", _world.QaFeet,
                "action=" + _command.action + ";source_tick=" + step.Tick);
            if (_command.action == "prepare_load")
            {
                // La pose artificial y el disparo conservan su preparación original, después del montaje.
                var sentinel = _world.QaTarget("S1").position;
                _world.QaPlace(new Vector3(sentinel.x + _bank.PreparationOffset.X,
                    _bank.PreparationOffset.Y, sentinel.z + _bank.PreparationOffset.Z));
            }
            // En load se conserva el tick común Host/Cliente, incluso con una réplica tardía.
            return true;
        }
        private async void Leave()
        {
            // El doble clic usa la API pública idempotente; el arnés registra Closing/Inactive reales.
            try
            {
                var gateway = _gateway;
                gateway.RequestLeave(); gateway.RequestLeave();
                await gateway.RequestLeaveAsync();
                await Awaitable.NextFrameAsync();
                if (this) SceneManager.LoadScene("Menu_Principal");
            }
            catch (Exception e) { if (this) Fail("leave:" + e.Message); }
        }
        public PlayerInputFrame Sample(in SimulationStep step)
        {
            if (_world == null || _done) return default;
            if (_inputs.TryGetValue(step.Tick, out var cached)) return cached;
            PlayerInputFrame frame;
            if (_devicePreparation != null && !_devicePreparation.Started)
            {
                var source = _devicePreparation.Input;
                _world.PrepareDevice(source, step, observe: false);
                if (source.Failure != null) { Fail(source.Failure); return default; }
                frame = source.Sample(step);
            }
            else if (_plan != null)
            {
                _world.Prepare(_plan, step, true, place: false);
                frame = _plan.SampleProjected(step);
            }
            else
            {
                bool fire = false, interact = _command.action == "interact", retry = _command.action == "retry";
                AbilityKind kind = _command.action == "gravity" ? AbilityKind.Gravity : AbilityKind.Push;
                ulong scheduled = _command.tick > 0 ? (ulong)_command.tick : ulong.MaxValue;
                if (Loading && !_command.peer)
                {
                    LoadTiming(step, out int cycle, out int phase, out scheduled);
                    kind = _command.load == "b" && phase == 0 ? AbilityKind.Gravity : AbilityKind.Push;
                    fire = _shots.Fire(step.Tick, scheduled) && (_command.load == "b" || phase == 0);
                }
                else if (_command.action == "shot" || _command.action == "gravity" || _command.action == "prepare_load") fire = _shots.Fire(step.Tick, scheduled);
                Vector3 direction = Vector3.forward;
                if (fire || interact)
                {
                    var target = _world.QaTarget(_command.target);
                    Vector3 center = target.TryGetComponent<Collider>(out var collider) ? collider.bounds.center : target.position;
                    Vector3 eye = _world.Avatar ? _world.Player.position + Vector3.up * .6f
                        : FindFirstObjectByType<Fracture.Offline.OfflineTargetComposition>().CameraPivot.position;
                    direction = (center - eye).normalized;
                }
                var rotation = Quaternion.LookRotation(direction);
                float pitch = Mathf.DeltaAngle(0, rotation.eulerAngles.x);
                frame = new PlayerInputFrame(Vector2.zero, rotation.eulerAngles.y, pitch, false, false, 0,
                    fire, _shots.Sequence, kind, interact, retry);
            }
            _inputs[step.Tick] = frame;
            if (frame.AbilityPressed) Row("submitted", "local", _command.target, frame.SelectedAbility.ToString(),
                Vector3.zero, "input_tick=" + step.Tick + ";sequence=" + frame.AbilitySequence);
            return frame;
        }
        private void LoadTiming(in SimulationStep step, out int cycle, out int phase, out ulong fireTick)
        {
            // Época común a los dos procesos: el comando contiene un tick futuro de Fusion.
            int period = Mathf.CeilToInt(10f / step.DeltaTime);
            int elapsed = (int)step.Tick - _command.tick;
            cycle = elapsed < 0 ? -1 : elapsed / period;
            int offset = elapsed < 0 ? 0 : elapsed % period;
            phase = offset < period / 2 ? 0 : 1;
            fireTick = cycle < 0 ? 0 : (ulong)(_command.tick + cycle * period
                + (phase == 0 ? 0 : period / 2) + Mathf.CeilToInt(1f / step.DeltaTime));
        }
        public void BeforeStep(in SimulationStep step)
        {
            if (_world == null) return;
            _step = step; _world.RefreshServices();
            if (_done) return;
            if (!PrepareLoadDevice(step)) return;
            if (_plan != null) _world.Prepare(_plan, step, true);
            if (Loading)
            {
                if (WindowTime >= 0 && _world.Authority && _runner
                    && NetPlayer.All.Count(p => p && p.Object && p.Object.IsValid && p.Runner == _runner) != 2)
                    _loadPresenceValid = false;
                LoadTiming(step, out _cycle, out int phase, out _);
                if (_cycle < 0 || !_world.Authority) return;
                if (_placedCycle != _cycle || (_command.load == "b" && _loadPhase != phase))
                {
                    _placedCycle = _cycle; _fallPlaced = false;
                    Vector3 center = V(_command.load == "b" ? _bank.BoxB : _bank.BoxC);
                    _world.QaPlaceBody(_command.target, center);
                    _world.QaPlace(V(_command.load == "b" ? _bank.OperatorB : _bank.OperatorC), _command.peer);
                }
                if (_command.load == "c" && phase == 1 && !_fallPlaced)
                { _fallPlaced = true; _world.QaPlace(V(_bank.PlayerFall), _command.peer); }
                if (_loadPhase != phase) { _loadPhase = phase; Row("load_phase", "", "", phase.ToString(), Vector3.zero, "cycle=" + _cycle); }
            }
            if (_world.Authority)
                foreach (var body in _bodies)
                    if (body && body.Id.IsValid) _velocities[body] = body.GetComponent<Rigidbody>().linearVelocity;
        }
        public void InputConsumed(in PlayerInputFrame input, in SimulationStep step, ulong player)
        {
            if (_world == null) return;
            _step = step; _world.Consumed(input, player);
            string actor = _world.Actor(player);
            if (_devicePreparation != null && !_devicePreparation.Started)
            {
                Row("device_input_consumed", actor, _devicePreparation.Input.DevicePrologue.Target.ToString(), "",
                    new Vector3(input.Move.x, 0, input.Move.y), "E=" + input.InteractHeld
                    + ";yaw=" + N(input.Yaw) + ";pitch=" + N(input.Pitch) + ";source_tick=" + step.Tick);
                return;
            }
            if (_plan != null) _world.PrepareConsumedInput(input, player, _plan, true);
            if (input.AbilityPressed || input.InteractHeld || input.RetryHeld)
            {
                var body = _world.QaTarget(_plan != null ? "C1" : _command.target).GetComponent<Rigidbody>();
                if (body) _beforeShot[actor] = body.linearVelocity;
                _directions[actor] = Quaternion.Euler(input.Pitch, input.Yaw, 0) * Vector3.forward;
                Row("consumed", actor, _command.target, input.SelectedAbility.ToString(), body ? body.linearVelocity : Vector3.zero,
                    "fire=" + input.AbilityPressed + ";E=" + input.InteractHeld + ";R=" + input.RetryHeld
                    + ";direction=" + EquivalenceWorld.Vector(_directions[actor]));
                if (Loading && actor == (_command.peer ? "peer" : "local") && input.AbilityPressed)
                    _load.Consumed(WindowTime);
            }
        }
        public void AfterStep(in SimulationStep step)
        {
            if (_world == null) return;
            _step = step;
            if (_world.Avatar && NetMissionState.Current && NetMissionState.Current.RestartCount != _restartCount)
            {
                _restartCount = NetMissionState.Current.RestartCount;
                Row("restart", "", "", _restartCount.ToString(), Vector3.zero,
                    "closed=" + (!_runner.SessionInfo.IsOpen) + ";restarting=" + NetMissionWorld.Instance.IsRestarting);
                Detach(); if (_command.action == "retry") Done(); return;
            }
            _world.FinishConsumedShots();
            // Capture cambia estados y toma poses; no hace falta escribir todas las poses a 64 Hz.
            if (!_done && _plan != null)
            {
                _plan.Clock(step);
                bool reached = _command.target == "A" ? _world.Director.Snapshot.First.IsActivated
                    : _command.target == "AB" ? _world.Director.Snapshot.First.IsActivated && _world.Director.Snapshot.Second.IsActivated
                    : _command.target == "S1" ? _world.QaTarget("S1").GetComponent<SentinelController>().State == SentinelState.Neutralized
                    : _world.Completed;
                if (reached) { _world.QaPlace(new Vector3(-2, 0, 3)); Done(); }
                else if (_plan.Finished) Fail("plan_sin_hito");
            }
            if (!_done && _command.action == "prepare_load" && _devicePreparation?.Started == true)
            {
                if (_preparationPlaced && _preparationFall) Done();
                else if (_devicePreparation.Elapsed(Wall) > 10) Fail("preparacion_sin_caida_S1");
            }
            if (!_done && _plan == null && !Loading && _command.action != "leave"
                && _command.action != "prepare_load" && Elapsed >= _command.seconds) Done();
            // Cache acotada por tick; no conserva entradas de toda una ventana FPS.
            ulong currentTick = step.Tick;
            if (_inputs.Count > 512) foreach (ulong tick in _inputs.Keys.Where(t => t + 256 < currentTick).ToArray()) _inputs.Remove(tick);
        }
        private double WindowTime => double.IsNaN(_windowBegin) || _windowEnded ? -1 : Wall - _windowBegin;
        private void Event(string name, string actor, string target, string value, Vector3 pos, string detail)
        {
            _observed[name + ":" + actor + ":" + target] = value;
            Row(name, actor, target, value, pos, detail);
            if (_command.action == "prepare_load" && !_done && _devicePreparation?.Started == true)
            {
                if (name == "ability_result" && actor == "local")
                {
                    if (value != "Accepted" || !detail.Split(';').Contains("logical_target=S1")
                        || _world.QaTarget("S1").GetComponent<Rigidbody>().isKinematic)
                    { Fail("preparacion_empuje_S1_rechazado"); return; }
                    // La habilidad real cede el agente a física. Solo se coloca la pose; el juego decide Fall.
                    _world.QaPlaceBody("S1", V(_bank.SentinelFall));
                    _world.QaPlace(V(_bank.Refuge)); _preparationPlaced = true;
                }
                if (name == "neutralized_cause" && target == "S1" && value == "Fall" && _preparationPlaced)
                    _preparationFall = true;
            }
            if (name == "ability_result" && value == "Accepted" && _plan == null
                && (_command.action == "shot" || _command.action == "gravity" || Loading))
            {
                Vector3 before = _beforeShot.TryGetValue(actor, out var v) ? v : Vector3.zero;
                Row("accepted_velocity", actor, target, "Accepted", _world.QaTarget(_command.target).GetComponent<Rigidbody>().linearVelocity,
                    "before=" + EquivalenceWorld.Vector(before) + ";direction="
                    + (_directions.TryGetValue(actor, out var d) ? EquivalenceWorld.Vector(d) : "unknown") + ";" + detail);
                if (detail.Split(';').Contains("logical_target=" + _command.target)
                    && _applications.TryGetValue(_command.target, out var application))
                {
                    if (application.Kind == ManipulationCapabilities.Push && _directions.TryGetValue(actor, out var direction))
                    {
                        var rb = _world.QaTarget(_command.target).GetComponent<Rigidbody>();
                        Vector3 expected = Vector3.ClampMagnitude(application.Before
                            + PushRules.ImpulseDirection(direction) * (_world.QaPush.Impulse / rb.mass), _world.QaPush.MaxSpeed);
                        Row("impulse_check", actor, _command.target,
                            Vector3.Distance(expected, application.After) <= .001f ? "PASA" : "FALLA", application.After,
                            "before=" + EquivalenceWorld.Vector(application.Before) + ";expected=" + EquivalenceWorld.Vector(expected) + ";" + detail);
                    }
                    if (Loading && actor == (_command.peer ? "peer" : "local"))
                    {
                        string key = actor + ":" + string.Join(";", detail.Split(';').Where(s => s.StartsWith("command=", StringComparison.Ordinal)
                            || s.StartsWith("generation=", StringComparison.Ordinal)));
                        bool effective = application.Kind == ManipulationCapabilities.Gravity
                            ? _world.QaTarget(_command.target).GetComponent<ManipulableBody>().HasGravityEffect
                            : Vector3.Distance(application.Before, application.After) > .001f;
                        Row("load_effect", actor, _command.target, effective ? application.Kind.ToString() : "ineffective",
                            application.After, "window_s=" + N(WindowTime) + ";" + detail);
                        if (effective) _load.Effect(WindowTime, application.Kind.ToString(), key);
                    }
                    _applications.Remove(_command.target);
                }
            }
            if (!Loading || actor != "" && actor != (_command.peer ? "peer" : "local")) return;
            if (name == "recovered" && target == _world.QaCatalog(_world.QaTarget(_command.target).GetComponent<ManipulableBody>()))
                _load.Effect(WindowTime, "recovered");
            if (name == "downed_cause" && value == "Fall") _load.Effect(WindowTime, "downed");
            if (name == "respawn_checkpoint") _load.Effect(WindowTime, "respawn");
        }
        public void AuthorityEvent(string name, string actor, string target, string value, Vector3 position, string detail, int sourceTick, int sequence) { }
        private void Publish()
        {
            if (_world != null) _world.Capture();
            bool ready = _world != null;
            var mission = NetMissionState.Current;
            Vector3 feet = ready ? _world.QaFeet : Vector3.zero;
            _status = new Status { id = _command.id, tick = (int)_step.Tick, ready = ready, done = _done,
                role = _role, action = _command.action, scene = SceneManager.GetActiveScene().name, loadTarget = _bank?.Target ?? "",
                errors = _errors, failure = _failure, closing = _closing, inactive = _inactive, focused = Application.isFocused,
                menu = FindFirstObjectByType<MainMenuController>() != null, loadVerdict = _loadVerdict,
                x = feet.x, y = feet.y, z = feet.z, restarts = (int)_restartCount };
            _status.runners = FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None).Length;
            _status.avatars = NetPlayer.All.Count(p => p && p.Object && p.Object.IsValid);
            _status.bodies = FindObjectsByType<NetManipulableBody>(FindObjectsSortMode.None).Count(p => p.Object && p.Object.IsValid);
            _status.missions = FindObjectsByType<NetMissionState>(FindObjectsSortMode.None).Count(p => p.Object && p.Object.IsValid);
            _status.sentinels = FindObjectsByType<NetSentinel>(FindObjectsSortMode.None).Count(p => p.Object && p.Object.IsValid);
            _status.physicsWorlds = FindObjectsByType<NetPhysicsWorld>(FindObjectsSortMode.None).Length;
            _status.notice = FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t => t.isActiveAndEnabled
                && (t.text.Contains("host salió") || t.text.Contains("conexión")));
            if (ready)
            {
                _status.players = _runner ? _status.avatars : 1;
                _status.a = mission ? (bool)mission.FirstActivated : _world.Director.Snapshot.First.IsActivated;
                _status.b = mission ? (bool)mission.SecondActivated : _world.Director.Snapshot.Second.IsActivated;
                _status.victory = _world.Completed;
                _status.checkpoint = _world.Authority ? (int)_world.Director.GetCheckpoint(new PlayerId(_world.LocalId)).Value : -1;
                if (_runner && _world.Authority)
                {
                    var peer = NetPlayer.All.FirstOrDefault(p => p && p.Object && p.Object.IsValid && p.Runner == _runner && !p.HasInputAuthority);
                    if (peer) _status.peerCheckpoint = (int)_world.Director.GetCheckpoint(new PlayerId((ulong)peer.Object.InputAuthority.PlayerId)).Value;
                }
                _status.neutral = Value("neutralized", "", "S1") == "1" || Value("neutralized_snapshot", "", "S1") == "1"
                    || Value("initial_neutralized", "", "S1") == "1";
                var sentinel = _world.QaTarget("S1").GetComponent<NetSentinel>();
                _status.sentinel = sentinel ? ((SentinelState)sentinel.State).ToString()
                    : _world.QaTarget("S1").GetComponent<SentinelController>().State.ToString();
                _status.gravity = FindObjectsByType<NetGravityState>(FindObjectsSortMode.None).Any(g => g.Object && g.Object.IsValid && g.GravityState.IsActive)
                    || (!_runner && FindObjectsByType<ManipulableBody>(FindObjectsSortMode.None).Any(b => b.HasGravityEffect));
                _status.free = !_world.Avatar || NetSpawnSelection.IsFreeForPlayer(new Pose(feet, Quaternion.identity), _world.Player);
            }
            string path = Path.Combine(_folder, _role + ".state.json"), temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(_status));
            if (File.Exists(path)) File.Replace(temp, path, null); else File.Move(temp, path);
            Row("state", "", "", JsonUtility.ToJson(_status), feet, "");
        }
        private string Value(string name, string actor, string target) => _observed.TryGetValue(name + ":" + actor + ":" + target, out var v) ? v : "";
        private void Done() { if (_done) return; Row("done", "", "", "1", Vector3.zero, ""); _done = true; _plan = null; }
        private void Fail(string reason) { _failure = reason; Row("abort", "", "", reason, Vector3.zero, ""); _done = true; _plan = null; }
        private void Log(string message, string stack, UnityEngine.LogType type)
        {
            if (type == UnityEngine.LogType.Error || type == UnityEngine.LogType.Exception || type == UnityEngine.LogType.Assert)
            { ++_errors; Row("error", "", "", message, Vector3.zero, stack); }
            if (!Loading) return;
            if (message.StartsWith("[FPS] midiendo", StringComparison.Ordinal))
            {
                _marker = new WindowMarker { start = DateTime.UtcNow.Ticks };
                WriteWindow(); ObserveWindow(_marker);
            }
            if (message.StartsWith("[FPS] etiqueta=", StringComparison.Ordinal))
            {
                if (_marker == null) return;
                _marker.end = DateTime.UtcNow.Ticks;
                string duration = message.Split(' ').First(s => s.StartsWith("duracion_s=", StringComparison.Ordinal)).Substring(11);
                _marker.duration = double.Parse(duration, CultureInfo.InvariantCulture);
                WriteWindow(); ObserveWindow(_marker);
            }
        }
        private void WriteWindow()
        {
            string path = Path.Combine(_folder, "window.json"), temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(_marker));
            if (File.Exists(path)) File.Replace(temp, path, null); else File.Move(temp, path);
        }
        private void ObserveWindow(WindowMarker marker)
        {
            if (marker == null || marker.start <= 0 || _windowEnded) return;
            if (double.IsNaN(_windowBegin))
            {
                _windowBegin = Wall - (DateTime.UtcNow.Ticks - marker.start) / (double)TimeSpan.TicksPerSecond;
                Row("window_start", "", "", _command.load, Vector3.zero, "utc_ticks=" + marker.start);
            }
            if (marker.end <= 0) return;
            _windowDuration = marker.duration; _windowEnded = true;
            if (_world != null && _world.Authority) _loadVerdict = !_loadPresenceValid
                ? "FALLA: ventana pierde 2P" : _load.Verdict(_command.load, _windowDuration);
            Row("window_end", "", "", _loadVerdict, Vector3.zero, "duration=" + N(_windowDuration)
                + ";pushes=" + _load.Pushes + ";gravities=" + _load.Gravities + ";recoveries=" + _load.Recoveries
                + ";downings=" + _load.Downings + ";respawns=" + _load.Respawns + ";2p=" + _loadPresenceValid); Done();
        }
        private static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);
        private static Vector3 V(N1bSceneBank.Point p) => new Vector3(p.X, p.Y, p.Z);
        private static string Q(string value) => "\"" + (value ?? "").Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"";
        private void Row(string name, string actor, string target, string value, Vector3 p, string detail)
        {
            if (_csv == null || _disposed) return;
            _csv.WriteLine(string.Join(",", new[] { N(Wall), _step.Tick.ToString(), Q(_role), _command.id.ToString(),
                Q(name), Q(actor), Q(target), Q(value), N(p.x), N(p.y), N(p.z), Q(detail) }));
        }
        private void Detach()
        {
            if (_missionWorld) _missionWorld.RestartStarted -= RestartStarted;
            _missionWorld = null;
            foreach (var off in _unsubscribe) off(); _unsubscribe.Clear();
            if (_runner && _runner.IsRunning)
            {
                if (_probe) _runner.RemoveGlobal(_probe);
            }
            // La observación de admisión sobrevive al cambio de mundo por R, incluido su tick cerrado.
            if (_probe) Destroy(_probe); _probe = null; _runner = null;
            if (_world != null) { if (_world.Input) _world.Input.ScriptedInput = null; _world.Dispose(); _world = null; }
            if (ReferenceEquals(SimulationInstrumentation.Observer, this)) SimulationInstrumentation.Observer = null;
            _inputs.Clear(); _observed.Clear();
            _velocities.Clear(); _applications.Clear();
            _bodies = null;
            _devicePreparation = null;
        }
        private void OnDestroy()
        {
            if (_folder == null) return;
            Detach(); RemoveCallbacks(); _disposed = true; _csv?.Dispose();
            Application.logMessageReceived -= Log; SceneManager.sceneLoaded -= SceneLoaded;
            if (_gateway) _gateway.SessionStateChanged -= SessionChanged;
            if (ReferenceEquals(SimulationInstrumentation.BootInput, this)) SimulationInstrumentation.BootInput = null;
            FpsProbe.QaReady = null;
        }
        private void RemoveCallbacks()
        {
            if (_callbackRunner && _callbacks != null) _callbackRunner.RemoveCallbacks(_callbacks);
            _callbackRunner = null; _callbacks = null;
        }
    }
}
