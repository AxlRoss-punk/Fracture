using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Networking.FusionAdapter;
using Fracture.Physics;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;
using LogType = UnityEngine.LogType;

namespace Fracture.QA
{
    /// <summary>Dos Players Windows, exclusivamente WindQaOptions. Solo entrada y observación, sin colocar cuerpos.</summary>
    public sealed class WindQaRuntime : MonoBehaviour, IScriptedPlayerInput, IScriptedInputClock, IScriptedAbilityHold
    {
        [Serializable] public sealed class Command
        {
            public int id, tick;
            public string action = "idle", ability = "Wind", room = "";
            public float seconds = 1, yaw, pitch, x, y, z;
            public bool held;
            public string route = "";
            public Vector3[] waypoints = Array.Empty<Vector3>();
        }
        [Serializable] public sealed class Current
        {
            public int catalog, player;
            public uint body;
            public ulong effect, epoch, bodyEpoch, start, end;
            public double remaining;
            public Vector3 direction;
        }
        [Serializable] public sealed class Cooldown
        { public int player; public uint avatar; public ulong generation, ready; }
        [Serializable] public sealed class Body
        {
            public int catalog, polarity;
            public uint networkId;
            public bool gravity, attached, kinematic;
            public float mass;
            public Vector3 position, velocity, poseVelocity;
            public bool poseVelocityValid;
        }
        [Serializable] public sealed class Actor
        {
            public int player, life, pushReady, gravityReady, resultTick;
            public uint avatar, windVersion, magneticVersion;
            public ulong windEpoch;
            public string windReason, magneticReason;
            public Vector3 position;
        }
        [Serializable] public sealed class Evidence
        {
            public string eventName, role, scene, action, failure, detail;
            public int id, tick, inputTick, localPlayer, players, errors, restarts, latched, runners, windWorlds, session;
            public bool ready, done, capturing, gate, captureRequiresGravity;
            public ulong epoch, snapshotTick;
            public double wall, dt, remoteRenderTime;
            public Vector3 feet, eye;
            public Current[] currents = Array.Empty<Current>();
            public Cooldown[] cooldowns = Array.Empty<Cooldown>();
            public Body[] bodies = Array.Empty<Body>();
            public Actor[] actors = Array.Empty<Actor>();
        }
        private WindQaOptions _options;
        private readonly WindQaSequence _source = new WindQaSequence();
        private StreamWriter _events;
        private FusionSessionGateway _gateway;
        private NetworkRunner _runner;
        private PlayerInputReader _input;
        private NetPlayer _local;
        private NetAbilities _presented;
        private WindQaBeforeProbe _before;
        private WindQaAfterProbe _after;
        private N1bNetworkCallbacks _callbacks;
        private readonly Dictionary<int, Vector3> _pre = new Dictionary<int, Vector3>();
        private readonly Dictionary<int, (Vector3 Position, double Time)> _poses = new Dictionary<int, (Vector3, double)>();
        private Command _command = new Command();
        private WindQaRoute _route;
        private string _lastBlocker = "ninguno observado";
        private bool _done = true, _busy, _captureDisabled;
        private int _errors, _session, _preTick, _lastInputTick = -1;
        private string _failure = "";
        private double _nextPoll, _nextState, _began;
        private ulong _observedTick = ulong.MaxValue;
        public bool UseInputTick => true;
        public bool AbilityHeld => !_done && Ready && _source.AbilityHeld;
        private double Wall => Time.realtimeSinceStartupAsDouble;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (!WindQaOptions.TryParse(Environment.GetCommandLineArgs(), out var options, out string error))
            { if (error != null) Debug.LogError("[QA-Wind] " + error); return; }
            var go = new GameObject("QA-Wind"); DontDestroyOnLoad(go);
            go.AddComponent<WindQaRuntime>().Initialize(options);
        }
        private void Initialize(WindQaOptions options)
        {
            _options = options;
            Directory.CreateDirectory(options.Directory);
            string path = Path.Combine(options.Directory, options.Role + ".jsonl");
            // Nunca truncar una evidencia anterior, tampoco si se duplica el proceso.
            _events = new StreamWriter(new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read)) { AutoFlush = true };
            Application.logMessageReceived += Log;
            SimulationInstrumentation.BootInput = this;
            Record("boot", "windqa-v1;input-reader;absolute-angles;no-physics-writes;" + Application.unityVersion);
        }
        private bool Ready => _runner && _runner.IsRunning && _local && _local.Object && _local.Object.IsValid
            && _local.CampaignReady && _input && _input.gameObject.scene.isLoaded
            && NetMissionState.Current && NetMissionState.Current.Object && NetMissionState.Current.Object.IsValid;

        private void Update()
        {
            if (_options == null || _events == null) return;
            try
            {
                Attach();
                ulong restoreTick = _source.StartTick + (_source.EndTick - _source.StartTick) / 2;
                if (_captureDisabled && _runner && _runner.IsRunning && (ulong)_runner.Tick.Raw >= restoreTick)
                { _input.enabled = true; _captureDisabled = false; Record("capture_restored", "lector habilitado"); }
                if (Wall >= _nextPoll)
                {
                    _nextPoll = Wall + .025;
                    string path = Path.Combine(_options.Directory, _options.Role + ".command.json");
                    if (!_busy && File.Exists(path))
                    {
                        var command = ReadCommand(path);
                        if (command != null && command.id > _command.id) Begin(command);
                    }
                }
                if (!_done && !_busy && Ready)
                {
                    if (_command.action == "capture" && !_captureDisabled && _runner.Tick.Raw >= _command.tick + 2
                        && (ulong)_runner.Tick.Raw < restoreTick)
                    { _input.enabled = false; _captureDisabled = true; Record("capture_lost", "OnDisable normal del lector QA"); }
                    if (_command.action == "move")
                    {
                        if ((ulong)_runner.InputTick.Raw >= _source.StartTick)
                        {
                            int prior = _route.Index;
                            _source.Move = _route.Advance(new Vector2(Feet.x, Feet.z));
                            if (_route.Index != prior) Record("waypoint", MoveDetail());
                            ObserveBlocker();
                            if (_route.Complete) Done();
                            else if ((ulong)_runner.InputTick.Raw >= _source.EndTick) MoveTimeout();
                        }
                    }
                    else if ((ulong)_runner.Tick.Raw >= _source.EndTick) Done();
                }
                if (!_done && !_busy && Wall - _began > Math.Max(30, _command.seconds + 15))
                {
                    if (_command.action == "move") MoveTimeout();
                    else { _failure = "SIN EVIDENCIA: timeout de orden"; Done(); }
                }
                if (Wall >= _nextState)
                {
                    _nextState = Wall + .05;
                    WriteState();
                }
            }
            catch (Exception e) { Failure(e); }
        }
        private static Command ReadCommand(string path)
        {
            string text;
            try { text = File.ReadAllText(path); }
            catch (IOException) { return null; } // Solo reemplazo concurrente de una orden: no fabricar ack.
            return JsonUtility.FromJson<Command>(text);
        }
        private Vector3 Feet
        {
            get
            {
                if (!_local) return default;
                var capsule = _local.GetComponent<CharacterController>();
                return _local.transform.TransformPoint(capsule.center) - Vector3.up * capsule.height * _local.transform.lossyScale.y * .5f;
            }
        }
        private void Attach()
        {
            _gateway = FusionSessionGateway.Active;
            if (!_gateway) _gateway = FindObjectsByType<FusionSessionGateway>().FirstOrDefault(g => g.enabled);
            var runner = _gateway ? _gateway.Runner : null;
            // AddGlobal exige un runner arrancado (SimulationBehaviourUpdater); esperar al siguiente Update.
            if (runner && !runner.IsRunning) runner = null;
            if (_runner != runner)
            {
                Detach(); _runner = runner;
                if (_runner)
                {
                    ++_session;
                    _callbacks = new N1bNetworkCallbacks((name, detail) => Record(name, detail), true);
                    _runner.AddCallbacks(_callbacks);
                    _before = _runner.gameObject.AddComponent<WindQaBeforeProbe>(); _before.Owner = this; _runner.AddGlobal(_before);
                    _after = _runner.gameObject.AddComponent<WindQaAfterProbe>(); _after.Owner = this; _runner.AddGlobal(_after);
                }
            }
            _local = _gateway ? _gateway.LocalAvatar : null;
            if (!_local || !_local.Object || !_local.Object.IsValid) return;
            var abilities = _local.GetComponent<NetAbilities>();
            if (_presented != abilities)
            {
                if (_presented) _presented.WindResolved -= Presented;
                _presented = abilities;
                if (_presented) _presented.WindResolved += Presented;
                Record("presentation_bound", "base local;no replay esperado");
            }
            if ((_options.Role == "Host") != _runner.IsServer) throw new InvalidOperationException("Rol QA distinto del runner.");
            var input = FindObjectsByType<PlayerInputReader>().FirstOrDefault(i => i.isActiveAndEnabled);
            if (!_captureDisabled && input && input != _input)
            {
                if (input.ScriptedInput != null && !ReferenceEquals(input.ScriptedInput, this))
                    throw new InvalidOperationException("Otro guion ocupa el lector.");
                _input = input; _input.ScriptedInput = this;
            }
        }
        private void Begin(Command command)
        {
            if (!_done) throw new InvalidOperationException("Orden anterior sin terminar.");
            _command = command; _done = false; _failure = ""; _began = Wall; _lastInputTick = -1;
            _route = null; _source.Move = Vector2.zero; _lastBlocker = "ninguno observado";
            Record("command", JsonUtility.ToJson(command));
            if (command.action == "leave" || command.action == "session") { SessionAction(command.action == "session"); return; }
            if (command.action == "sample" || command.action == "idle") { Done(); return; }
            if (!Ready) { _failure = "SIN EVIDENCIA: composición no disponible"; Done(); return; }
            if (Array.IndexOf(new[] { "shot", "reset", "retry", "unknown", "move", "capture" }, command.action) < 0)
                throw new ArgumentException("Orden WindQA desconocida.");
            if (!Enum.TryParse(command.ability, out AbilityKind kind) || !Enum.IsDefined(typeof(AbilityKind), kind))
                throw new ArgumentException("Habilidad QA desconocida.");
            if (!WindQaSequence.TrySchedule(command.tick, _runner.InputTick.Raw, out int start))
            { _failure = "SIN EVIDENCIA: orden recibida tarde"; Done(); return; }
            command.tick = start;
            if (command.action == "move")
                _route = new WindQaRoute(command.waypoints != null && command.waypoints.Length > 0
                    ? command.waypoints.Select(p => new Vector2(p.x, p.z)).ToArray()
                    : new[] { new Vector2(command.x, command.z) });
            _source.Arm(command.action, kind, (ulong)command.tick,
                WindSettings.SecondsToTicks(command.seconds, _runner.DeltaTime), command.yaw, command.pitch, command.held);
            Record("armed", "start=" + start + ";inputTick=" + _runner.InputTick.Raw + ";route=" + command.route);
        }
        private string MoveDetail()
            => "route=" + _command.route + ";waypointIndex=" + (_route?.Index ?? -1)
                + ";feet=" + V(Feet) + ";destination=" + (_route == null ? "?" : N(_route.Destination.x) + "," + N(_route.Destination.y))
                + ";waypoint=" + (_route == null ? "?" : N(_route.Waypoint.x) + "," + N(_route.Waypoint.y))
                + ";lastCollider=" + _lastBlocker;
        private void ObserveBlocker()
        {
            if (!Ready || _route == null || _route.Complete) return;
            Vector3 direction = new Vector3(_route.Waypoint.x - Feet.x, 0, _route.Waypoint.y - Feet.z);
            // Observación corta a altura de repisa. No toca el motor ni agrega componentes al avatar.
            if (direction.sqrMagnitude > .0001f && _local.gameObject.scene.GetPhysicsScene().Raycast(
                Feet + Vector3.up * .6f, direction.normalized, out RaycastHit hit, 1.25f, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider && !hit.collider.transform.IsChildOf(_local.transform))
            {
                string path = hit.collider.name;
                for (Transform parent = hit.collider.transform.parent; parent; parent = parent.parent) path = parent.name + "/" + path;
                _lastBlocker = path + ";hit=" + V(hit.point) + ";observedWall=" + Wall.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
            }
        }
        private void MoveTimeout()
        {
            _source.Move = Vector2.zero; ObserveBlocker();
            _failure = "SIN EVIDENCIA: timeout de trayecto;" + MoveDetail();
            Record("move_timeout", _failure); Done();
        }
        public PlayerInputFrame Sample(in SimulationStep step)
        {
            if (_done || !Ready) return new PlayerInputFrame(Vector2.zero, _source.Yaw, _source.Pitch, false, false, 0,
                selectedAbility: AbilityKind.None);
            var frame = _source.Sample(step);
            if (_lastInputTick != (int)step.Tick && (frame.AbilityPressed || frame.MagnetismResetPressed || frame.RetryHeld
                || (ulong)step.Tick == _source.StartTick || (ulong)step.Tick + 1 == _source.EndTick))
            {
                _lastInputTick = (int)step.Tick;
                Record("input", "inputTick=" + step.Tick + ";fire=" + frame.AbilityPressed + ";held=" + AbilityHeld
                    + ";R=" + frame.RetryHeld + ";reset=" + frame.MagnetismResetPressed + ";kind=" + frame.SelectedAbility
                    + ";yaw=" + frame.Yaw.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    + ";pitch=" + frame.Pitch.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            return frame;
        }
        private void Done()
        {
            _done = true;
            if (_source.Missed && _failure.Length == 0) _failure = "SIN EVIDENCIA: InputTick programado no muestreado";
            Record("done", _failure); WriteState();
        }
        private async void SessionAction(bool restart)
        {
            _busy = true;
            try
            {
                if (!_gateway) throw new InvalidOperationException("Sesión sin gateway.");
                Record("before_leave", "cierre por API normal");
                await _gateway.RequestLeaveAsync();
                await Awaitable.NextFrameAsync();
                Record("closed", "runner anterior retirado");
                if (restart)
                {
                    if (!SessionRequest.TryNormalizeName(_command.room, out string room)) throw new ArgumentException("Sala nueva inválida.");
                    if (_options.Role == "Host") _gateway.RequestHost(new SessionRequest(room));
                    else _gateway.RequestJoin(new SessionRequest(room));
                }
                Done();
            }
            catch (Exception e) { Failure(e); }
            finally { _busy = false; }
        }
        internal void BeforeWind()
        {
            if (!Ready || !_runner.IsServer || !_runner.IsForward) return;
            try
            {
                _pre.Clear(); _preTick = _runner.Tick.Raw;
                foreach (var b in Bodies()) _pre[b.CatalogId] = b.GetComponent<Rigidbody>().linearVelocity;
                foreach (var player in NetPlayer.All)
                    if (Valid(player) && player.GetInput(out NetPlayerInput input)
                        && (input.Buttons.IsSet(NetPlayerInput.ButtonFire) || input.Buttons.IsSet(NetPlayerInput.ButtonMagneticReset)))
                        Record("consumed", "player=" + player.Object.InputAuthority.PlayerId + ";tick=" + _runner.Tick.Raw
                            + ";buttons=" + input.Buttons.Bits + ";capture=" + (bool)input.Capturing
                            + ";selection=" + (input.TrySelection(out var kind) ? kind.ToString() : "Invalid"));
            }
            catch (Exception e) { Failure(e); }
        }
        internal void AfterWind()
        {
            if (!Ready || !_runner.IsForward || !_runner.IsServer) return;
            try
            {
                var wind = NetWindWorld.ForRunner(_runner);
                if (wind && _preTick == _runner.Tick.Raw)
                    foreach (var b in Bodies())
                    {
                        var active = wind.Currents.Where(c => c.IsCurrent(wind.Epoch, wind.SnapshotTick) && c.CatalogId == b.CatalogId).ToArray();
                        if (active.Length == 0 || !_pre.TryGetValue(b.CatalogId, out var before)) continue;
                        Vector3 acceleration = Vector3.zero;
                        foreach (var c in active) acceleration += c.Direction * wind.Configuration.Acceleration;
                        acceleration = Vector3.ClampMagnitude(acceleration, wind.Configuration.MaxAcceleration);
                        Vector3 horizontal = Vector3.ClampMagnitude(new Vector3(before.x, 0, before.z) + acceleration * _runner.DeltaTime,
                            wind.Configuration.MaxHorizontalSpeed);
                        Vector3 expected = new Vector3(horizontal.x, before.y, horizontal.z);
                        Vector3 after = b.GetComponent<Rigidbody>().linearVelocity;
                        Record("motion", "catalog=" + b.CatalogId + ";mass=" + N(b.GetComponent<Rigidbody>().mass)
                            + ";players=" + string.Join(",", active.Select(c => c.Player))
                            + ";before=" + V(before) + ";after=" + V(after) + ";expected=" + V(expected)
                            + ";acceleration=" + V(acceleration) + ";error=" + N(Vector3.Distance(expected, after))
                            + ";yError=" + N(Math.Abs(before.y - after.y)) + ";limit=" + N(wind.Configuration.MaxHorizontalSpeed));
                    }
                Record("tick", "after-wind-before-magnetism");
            }
            catch (Exception e) { Failure(e); }
        }
        private void LateUpdate()
        {
            if (!Ready || _runner.IsServer) return;
            try
            {
                var wind = NetWindWorld.ForRunner(_runner);
                ulong tick = wind ? wind.SnapshotTick : (ulong)_runner.LatestServerTick.Raw;
                if (_observedTick == tick) return;
                _observedTick = tick;
                Record("snapshot", "local-proxy;velocity=rb-kinematic;poseVelocity=render-estimate");
            }
            catch (Exception e) { Failure(e); }
        }
        private bool Valid(NetPlayer player) => player && player.Object && player.Object.IsValid && player.Runner == _runner;
        private NetManipulableBody[] Bodies() => FindObjectsByType<NetManipulableBody>()
            .Where(b => b && b.Object && b.Object.IsValid && b.Runner == _runner).OrderBy(b => b.CatalogId).ToArray();
        private Evidence Capture(string name, string detail)
        {
            var e = new Evidence { eventName = name, role = _options.Role, scene = SceneManager.GetActiveScene().name,
                action = _command.action, id = _command.id, ready = Ready, done = _done, errors = _errors,
                failure = _failure, wall = Wall, detail = detail, session = _session,
                runners = FindObjectsByType<NetworkRunner>(FindObjectsInactive.Include).Length,
                windWorlds = FindObjectsByType<NetWindWorld>(FindObjectsInactive.Include).Length };
            if (!Ready) return e;
            e.tick = _runner.Tick.Raw; e.inputTick = _runner.InputTick.Raw; e.dt = _runner.DeltaTime; e.remoteRenderTime = _runner.RemoteRenderTime;
            e.localPlayer = _runner.LocalPlayer.PlayerId;
            e.feet = Feet; e.capturing = _input.IsCapturing;
            // Misma altura serializada que NetAbilities, solo lectura. No deducirla de los pies de la cápsula.
            e.eye = _local.transform.position + Vector3.up * EquivalenceWorld.Read<float>(_local.GetComponent<NetAbilities>(), "_eyeHeight");
            e.restarts = (int)NetMissionState.Current.RestartCount;
            var players = NetPlayer.All.Where(Valid).ToArray(); e.players = players.Length;
            e.actors = players.Select(p => {
                var a = p.GetComponent<NetAbilities>(); var life = p.GetComponent<NetLife>();
                return new Actor { player = p.Object.InputAuthority.PlayerId, avatar = p.Object.Id.Raw,
                    life = life ? life.LifeGeneration : 0, position = p.transform.position,
                    pushReady = a.PushReadyTick, gravityReady = a.GravityReadyTick, resultTick = a.LastResultTick,
                    windVersion = a.WindResultVersion, windEpoch = a.WindResultEpoch, windReason = ((WindReason)a.WindResultReason).ToString(),
                    magneticVersion = a.MagneticResultVersion, magneticReason = ((MagneticReason)a.MagneticResultReason).ToString() };
            }).ToArray();
            var wind = NetWindWorld.ForRunner(_runner);
            if (wind)
            {
                e.epoch = wind.Epoch; e.snapshotTick = wind.SnapshotTick;
                e.currents = wind.Currents.Where(c => c.IsCurrent(wind.Epoch, wind.SnapshotTick)).Select(c => new Current {
                    catalog = c.CatalogId, body = c.Body.Raw, player = c.Player, effect = c.Effect, epoch = c.Epoch,
                    bodyEpoch = c.BodyEpoch, start = c.StartTick, end = c.EndTick, direction = c.Direction,
                    remaining = c.RemainingSeconds(wind.Epoch, wind.SnapshotTick, wind.StepSeconds) }).ToArray();
                e.cooldowns = wind.Cooldowns.Where(c => c.Player > 0).Select(c => new Cooldown {
                    player = c.Player, avatar = c.Avatar.Raw, generation = c.Generation, ready = c.ReadyTick }).ToArray();
            }
            var physics = NetPhysicsWorld.Instance;
            var config = physics ? MagnetismSceneConfig.FindFor(physics.gameObject.scene) : null;
            e.captureRequiresGravity = config && config.CaptureRequiresAlteredGravity;
            var mag = NetMagnetismWorld.ForRunner(_runner);
            if (mag) { e.latched = mag.LatchedBody; e.gate = mag.GateOpen; }
            e.bodies = Bodies().Select(b => {
                var rb = b.GetComponent<Rigidbody>(); var g = b.GetComponent<NetGravityState>(); var m = b.GetComponent<NetMagnetismBody>();
                var result = new Body { catalog = b.CatalogId, networkId = b.Object.Id.Raw,
                    mass = rb.mass, kinematic = rb.isKinematic, position = b.transform.position, velocity = rb.linearVelocity,
                    gravity = g && g.GravityState.IsActive, attached = m && m.Attached, polarity = m ? (int)m.Polarity : 0 };
                double at = _runner.IsServer ? e.tick * e.dt : e.remoteRenderTime;
                if (_poses.TryGetValue(b.CatalogId, out var previous) && at > previous.Time)
                { result.poseVelocity = (result.position - previous.Position) / (float)(at - previous.Time); result.poseVelocityValid = true; }
                if (name == "tick" || name == "snapshot") _poses[b.CatalogId] = (result.position, at);
                return result;
            }).ToArray();
            return e;
        }
        private void Record(string name, string detail)
        { if (_events != null) _events.WriteLine(JsonUtility.ToJson(Capture(name, detail))); }
        private int _stateWriteFailures;
        private void WriteState()
        {
            string path = Path.Combine(_options.Directory, _options.Role + ".state.json");
            File.WriteAllText(path + ".tmp", JsonUtility.ToJson(Capture("state", "")));
            // El lanzador lee este archivo en paralelo: reintentar el reemplazo concurrente unas veces; si sigue
            // ocupado, la siguiente escritura periódica (50 ms) lo sustituye. Las trazas JSONL conservan la historia.
            for (int attempt = 0; ; ++attempt)
            {
                try { if (File.Exists(path)) File.Replace(path + ".tmp", path, null); else File.Move(path + ".tmp", path); return; }
                catch (IOException) when (attempt < 20) { System.Threading.Thread.Sleep(2); }
                catch (IOException e)
                {
                    // Si 20 reintentos no bastan, no ocultarlo: queda en las trazas y el caso no puede dar PASA.
                    if (++_stateWriteFailures >= 10 && _failure.Length == 0) _failure = "SIN EVIDENCIA: estado no publicado: " + e.Message;
                    Record("state_write_retry", e.Message); return;
                }
            }
        }
        private void Log(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            ++_errors; _failure = "FALLA: " + message;
            // No capturar un mundo desde un callback de error posiblemente causado por su retirada.
            _events?.WriteLine(JsonUtility.ToJson(new Evidence { eventName = "error", role = _options.Role,
                wall = Wall, detail = message + "\n" + stack, errors = _errors, failure = _failure }));
        }
        private void Failure(Exception error)
        {
            ++_errors; _failure = "FALLA: " + error; _done = true;
            _events?.WriteLine(JsonUtility.ToJson(new Evidence { eventName = "harness_error", role = _options.Role,
                wall = Wall, id = _command.id, errors = _errors, failure = _failure }));
        }
        private void Detach()
        {
            if (_presented) _presented.WindResolved -= Presented;
            _presented = null;
            if (_input && ReferenceEquals(_input.ScriptedInput, this))
            { if (_captureDisabled) _input.enabled = true; _input.ScriptedInput = null; }
            _captureDisabled = false; _input = null; _local = null;
            if (_runner)
            {
                if (_callbacks != null) _runner.RemoveCallbacks(_callbacks);
                if (_runner.IsRunning) { if (_before) _runner.RemoveGlobal(_before); if (_after) _runner.RemoveGlobal(_after); }
            }
            if (_before) Destroy(_before); if (_after) Destroy(_after);
            _callbacks = null; _before = null; _after = null; _runner = null;
            _pre.Clear(); _poses.Clear(); _observedTick = ulong.MaxValue;
        }
        private static string N(float value) => value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        private void Presented(WindReason reason) => Record("wind_message", reason.ToString());
        private static string V(Vector3 value) => N(value.x) + "," + N(value.y) + "," + N(value.z);
        private void OnDestroy()
        {
            if (_options == null) return;
            Application.logMessageReceived -= Log;
            if (ReferenceEquals(SimulationInstrumentation.BootInput, this)) SimulationInstrumentation.BootInput = null;
            Detach(); _events?.Dispose(); _events = null;
        }
    }
}
