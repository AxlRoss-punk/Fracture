using System;
using System.Collections;
using System.IO;
using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Networking.FusionAdapter;
using Fracture.Physics;
using UnityEngine;

namespace Fracture.QA
{
    /// <summary>F5-2.e/f: transporte de órdenes/evidencia; las acciones pasan por el lector normal.
    /// El lanzador evalúa las trazas y devuelve el veredicto. Sin CLI explícita no se crea nada.</summary>
    public sealed class N2QaRuntime : MonoBehaviour, IScriptedPlayerInput, IScriptedInputClock,
        IScriptedAbilityHold, ISimulationObserver
    {
        [Serializable] public sealed class Command
        {
            public int id;
            public ulong tick;
            public string action = "wait", target = "M1", ability = "Magnetism", fixture = "", result = "", reason = "", room = "";
            public int sign = 1, checks, player;
            public float seconds = .2f;
            public float yaw;
            [NonSerialized] public bool hasYaw;
            public Vector3 position;
            public Vector3[] waypoints = Array.Empty<Vector3>();
        }
        [Serializable] private sealed class Evidence
        {
            public string eventName, role, scene, detail, action, target, failure, result, qaCase, hud;
            public int id, players, positive, negative, capacity, latched, errors, player, resolvedTarget;
            public ulong tick, inputTick, start, end, sampled, impactor;
            public double time, dt, wall, renderTime;
            public bool ready, done, authority, gate, gatePending, recoveryPending, requiresGravity, adhesionEnabled, joinReady, hudLimit;
            public Vector3 feet, eye;
            public Vector2 qaOrientation;
            public int waypoint;
            public float waypointDistance;
            public double commandWallSeconds, tickStallSeconds;
            public N2QaWorld.Body[] bodies = Array.Empty<N2QaWorld.Body>();
            public N2QaWorld.Sentinel[] sentinels = Array.Empty<N2QaWorld.Sentinel>();
            public N2QaWorld.Sentinel guardian;
            public N2QaWorld.Body guardianBox;
            public bool guardianParked;
            public N2QaWorld.Actor[] actors = Array.Empty<N2QaWorld.Actor>();
            public N2QaSignals.Snapshot signals;
            public int localPlayer;
            public N2QaWorld.ActionProbe preflight;
        }
        private EquivalenceArguments _options;
        private N2QaWorld _world;
        private N2QaProbe _probe;
        private N2QaAfterProbe _after;
        private StreamWriter _events;
        private Command _command = new Command();
        private WindQaRoute _route;
        private SimulationStep _step;
        private ulong _lastInputTick, _start, _end, _shots, _sampledShot, _cachedTick = ulong.MaxValue;
        private PlayerInputFrame _cached;
        private bool _bound, _done = true, _finished, _busy, _sawInput;
        private string _failure = "", _result = "";
        private int _errors;
        private double _created, _began, _lastCommand, _nextPoll, _nextWrite;
        private float _yaw, _pitch;
        private bool _previousBackground;
        private Evidence _lastReady;
        private N2QaWorld.ActionProbe _preflight;
        private string _signalTarget;
        private int _signalSign = 1;
        private N2QaSignalWatch _signalWatch;
        private double _nextSignalFrame, _watchBegan;
        private bool _signalCapturing;
        private ulong _progressTick, _watchTick;
        private double _progressWall;
        private string ExpectedRole => Array.IndexOf(Environment.GetCommandLineArgs(), "-fracture-host") >= 0 ? "Host"
            : Array.IndexOf(Environment.GetCommandLineArgs(), "-fracture-join") >= 0 ? "Cliente" : "Offline";
        public bool UseInputTick => true;
        public bool AbilityHeld => !_done && _sawInput && _command.action == "shot"
            && _sampledShot == _start && _lastInputTick >= _start && _lastInputTick < _start
                + (_options.N2Case == "S" ? WindSettings.SecondsToTicks(.3f, _step.DeltaTime) : 2);
        private double Wall => Time.realtimeSinceStartupAsDouble;

        internal static void Boot(EquivalenceArguments config)
        {
            var go = new GameObject("QA-N2"); DontDestroyOnLoad(go);
            var runtime = go.AddComponent<N2QaRuntime>();
            runtime._options = config; runtime._created = runtime._lastCommand = runtime.Wall;
            runtime._previousBackground = Application.runInBackground; Application.runInBackground = true;
            Directory.CreateDirectory(config.Output);
            runtime._events = new StreamWriter(new FileStream(Path.Combine(config.Output, "events.jsonl"),
                FileMode.CreateNew, FileAccess.Write, FileShare.Read)) { AutoFlush = true };
            Application.logMessageReceived += runtime.Log;
            SimulationInstrumentation.BootInput = runtime;
            runtime.Record("boot", (config.N2Case == "S" ? "base=4516eab" : "base=0cb30ef")
                + (config.N2Case == "S" ? ";arnes=F5-2b-CK" : "")
                + ";entrada-normal;preparaciones-explicitas;unity=" + Application.unityVersion);
            if (config.N2Case == "S") runtime.StartCoroutine(runtime.ObserveSignals());
        }
        private void Update()
        {
            if (_options == null || _finished) return;
            try
            {
                if (!_bound)
                {
                    if (Wall - _created > 120) { Finish("SIN EVIDENCIA", "timeout de montaje N2"); return; }
                    var candidate = new N2QaWorld();
                    if (candidate.Bind(Resolved, Neutralized, Recovered, detail => Record("ability-applied", detail)))
                    {
                        _world = candidate; _bound = true;
                        if (_world.Runner)
                        {
                            _probe = _world.Runner.gameObject.AddComponent<N2QaProbe>();
                            _probe.Owner = this; _world.Runner.AddGlobal(_probe);
                            _after = _world.Runner.gameObject.AddComponent<N2QaAfterProbe>();
                            _after.Owner = this; _world.Runner.AddGlobal(_after);
                        }
                        else SimulationInstrumentation.Observer = this;
                        if (_world.Input.ScriptedInput != null && !ReferenceEquals(_world.Input.ScriptedInput, this))
                            throw new InvalidOperationException("Otro guion ocupa PlayerInputReader.");
                        _world.Input.ScriptedInput = this;
                        Record("ready", "composicion=" + _world.Role);
                    }
                    else candidate.Dispose();
                }
                if (Wall >= _nextPoll)
                {
                    _nextPoll = Wall + .025;
                    var path = Path.Combine(_options.Output, "command.json");
                    if (!_busy && File.Exists(path))
                    {
                        Command command = null;
                        try
                        {
                            string json = File.ReadAllText(path);
                            // Overwrite conserva el marcador si falta yaw; cero es un rumbo explícito válido.
                            command = new Command { yaw = float.NaN };
                            JsonUtility.FromJsonOverwrite(json, command);
                            command.hasYaw = !float.IsNaN(command.yaw);
                            if (!command.hasYaw) command.yaw = 0f;
                        }
                        catch (IOException) { }
                        if (command != null && command.id > _command.id) Begin(command);
                    }
                }
                if (_progressTick != _step.Tick) { _progressTick = _step.Tick; _progressWall = Wall; }
                if (!_done && !_busy)
                {
                    if (_world == null || !_world.Ready) { _failure = "SIN EVIDENCIA: composición retirada"; Done(); }
                    else if (_command.action == "move" && _route != null && _route.Complete) Done();
                    else if (_step.Tick >= _end)
                    {
                        if (_command.action == "move") _failure = "SIN EVIDENCIA: timeout de recorrido;waypoint=" + _route.Index + ";pies=" + _world.Feet;
                        Done();
                    }
                    else if (_options.N2Case == "S" ? Wall - _progressWall > 60
                        : Wall - _began > Math.Max(15, _command.seconds + 10))
                    { _failure = "SIN EVIDENCIA: timeout de orden"; Done(); }
                }
                if (Wall - _lastCommand > 180) { Finish("SIN EVIDENCIA", "timeout sin órdenes del lanzador"); return; }
                if (Wall >= _nextWrite) { _nextWrite = Wall + .05; WriteState(); }
            }
            catch (Exception e)
            {
                _failure = e.Message.StartsWith("SIN EVIDENCIA", StringComparison.Ordinal) ? e.Message : "FALLA: arnes: " + e;
                _done = true; Record("harness_error", _failure); WriteState();
            }
        }
        private void Begin(Command command)
        {
            if (!_done) throw new InvalidOperationException("Orden anterior sin terminar.");
            _command = command; _done = false; _failure = ""; _sawInput = false; _sampledShot = 0;
            _began = _lastCommand = Wall; _cachedTick = ulong.MaxValue;
            _progressTick = _step.Tick; _progressWall = Wall;
            Record("command", JsonUtility.ToJson(command));
            if (command.action == "finish")
            {
                if (command.result == "PASA" && command.checks < 1) throw new ArgumentException("PASA sin comprobaciones.");
                Finish(command.result, command.reason); return;
            }
            if (command.action == "leave") { Leave(); return; }
            if (command.action == "join")
            {
                var gateway = FindObjectsByType<FusionSessionGateway>().FirstOrDefault(g => g.isActiveAndEnabled);
                if (!gateway || !SessionRequest.TryNormalizeName(command.room, out string room))
                    throw new InvalidOperationException("SIN EVIDENCIA: gateway/sala no disponible para entrada tardía.");
                gateway.RequestJoin(new SessionRequest(room));
                Record("joining", "RequestJoin;room=" + room); _done = true; WriteState(); return;
            }
            if (!_bound || !_world.Ready) { _failure = "SIN EVIDENCIA: composición no disponible"; Done(); return; }
            if (command.action == "probe")
            {
                if ((_options.N2Case != "S" && _options.N2Case != "G") || !_world.Authority
                    || !Enum.TryParse(command.ability, out AbilityKind probeAbility)
                    || (probeAbility != AbilityKind.Magnetism && probeAbility != AbilityKind.Push && probeAbility != AbilityKind.Gravity)
                    || Array.IndexOf(new[] { "shot", "remove", "reset" }, command.fixture) < 0)
                    throw new ArgumentException("Probe QA S inválido.");
                _preflight = _world.Probe(command.player, command.fixture, command.target, probeAbility, _step.Tick);
                Record("preflight", JsonUtility.ToJson(_preflight)); Done(); return;
            }
            if (command.action.StartsWith("signals-", StringComparison.Ordinal))
            {
                if (_options.N2Case != "S") throw new ArgumentException("Señales requiere caso QA S.");
                if (command.action == "signals-look" || command.action == "signals-watch")
                {
                    if (command.sign != 1 && command.sign != -1) throw new ArgumentException("Signo QA inválido.");
                    N2QaSignals.Aim(_world, command.target); // Validar identidad, sin tocar el objetivo.
                    _signalTarget = command.target; _signalSign = command.sign;
                    if (command.action == "signals-watch")
                    {
                        if (command.target != "S1" && command.target != "S2") throw new ArgumentException("Watch requiere Centinela.");
                        _signalWatch = new N2QaSignalWatch(command.target, command.reason);
                        _watchBegan = Wall; _watchTick = _step.Tick;
                    }
                    Done(); return;
                }
                if (command.action == "signals-capture")
                {
                    if (_signalCapturing) throw new InvalidOperationException("SIN EVIDENCIA: captura previa pendiente.");
                    _busy = true; StartCoroutine(CaptureSignals(command.reason, true)); return;
                }
                throw new ArgumentException("Orden de señales desconocida.");
            }
            if (command.action == "prepare")
            {
                if (command.fixture == "guardian-park" && _options.N2Case == "G")
                    throw new ArgumentException("Aparcamiento artificial prohibido en G.");
                if ((command.fixture == "sentinel-park" || command.fixture == "sentinel-unpark")
                    && _options.N2Case != "G" && _options.N2Case != "S" && _options.N2Case != "F3")
                    throw new ArgumentException("Aislamiento S1/S2 exclusivo de G/S/F3.");
                var detail = _world.Prepare(command.fixture, command.target, command.position,
                    command.hasYaw ? (float?)command.yaw : null);
                Debug.Log("[QA-N2] preparacion=" + detail + ";rol=" + _world.Role + ";tick=" + _step.Tick);
                Record("preparation", detail); Done(); return;
            }
            if (Array.IndexOf(new[] { "shot", "remove", "reset", "move", "wait" }, command.action) < 0
                || !Enum.TryParse(command.ability, out AbilityKind kind) || !Enum.IsDefined(typeof(AbilityKind), kind)
                || !WindSettings.Positive(command.seconds) || command.seconds > 90 || (command.sign != 1 && command.sign != -1))
                throw new ArgumentException("Orden N2 inválida.");
            ulong clock = _world.Runner ? (ulong)_world.Runner.InputTick.Raw : Math.Max(_step.Tick, _lastInputTick);
            _start = command.tick == 0 ? clock + (_options.N2Case == "S" ? 32ul : 8ul) : command.tick;
            if (_start <= clock + 1) { _failure = "SIN EVIDENCIA: cita recibida tarde"; Done(); return; }
            _end = _start + WindSettings.SecondsToTicks(command.seconds, _world.Runner ? _world.Runner.DeltaTime : Time.fixedDeltaTime);
            if (command.action == "move")
            {
                if (command.waypoints == null || command.waypoints.Length == 0) throw new ArgumentException("Ruta vacía.");
                _route = new WindQaRoute(command.waypoints.Select(p => new Vector2(p.x, p.z)).ToArray());
                _yaw = 0; _pitch = 0;
            }
            Record("armed", "cita=" + _start);
        }
        public PlayerInputFrame Sample(in SimulationStep step)
        {
            if (_cachedTick == step.Tick) return _cached;
            _lastInputTick = step.Tick;
            Vector2 move = Vector2.zero;
            bool active = !_finished && !_done && _world != null && _world.Ready && step.Tick >= _start && step.Tick < _end;
            bool fire = active && step.Tick == _start && _command.action == "shot";
            bool remove = active && step.Tick == _start && _command.action == "remove";
            bool reset = active && step.Tick == _start && _command.action == "reset";
            // Apuntar desde que se arma la orden: el rayo del disparo usa la orientación ya aplicada,
            // no la del mismo tick (Claude; si no, solo acierta en objetivos alineados con la marcha).
            bool aiming = !_finished && !_done && _world != null && _world.Ready && step.Tick < _end;
            if (aiming && (_command.action == "shot" || _command.action == "remove"))
            {
                Vector3 aim = _world.Aim(_command.target) - _world.Eye;
                _yaw = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
                _pitch = -Mathf.Atan2(aim.y, new Vector2(aim.x, aim.z).magnitude) * Mathf.Rad2Deg;
            }
            else if (!_finished && _signalTarget != null && _world != null && _world.Ready && _command.action != "move")
            {
                var aim = N2QaSignals.LookDirection(_world, _signalTarget);
                _yaw = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
                _pitch = -Mathf.Atan2(aim.y, new Vector2(aim.x, aim.z).magnitude) * Mathf.Rad2Deg;
            }
            if (active && _command.action == "move") move = _route.Advance(new Vector2(_world.Feet.x, _world.Feet.z));
            // La habilidad se selecciona ya en la ventana previa: si el cambio de habilidad cae en el tick del
            // disparo, la pulsación se pierde (Claude; E2–E5 sin resolución con la build F5-2ef-c).
            var ability = (active || aiming) && Enum.TryParse(_command.ability, out AbilityKind selected) ? selected : AbilityKind.None;
            bool signalSelection = _signalTarget != null && _command.action != "shot" && _command.action != "remove";
            if (signalSelection) ability = AbilityKind.Magnetism;
            if (fire)
            {
                ++_shots; _sampledShot = step.Tick;
                // Diagnóstico de solo lectura: qué toca el rayo desde el ojo con la orientación enviada (Claude).
                var dir = Quaternion.Euler(_pitch, _yaw, 0f) * Vector3.forward;
                string hit = UnityEngine.Physics.Raycast(_world.Eye, dir, out var h, 12f, ~0, QueryTriggerInteraction.Ignore)
                    ? h.collider.name + "@" + h.distance.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) : "nada";
                Record("aim", "objetivo=" + _command.target + ";yaw=" + _yaw.ToString("F1") + ";pitch=" + _pitch.ToString("F1")
                    + ";ojo=" + _world.Eye.ToString("F2") + ";rayo=" + hit);
            }
            if (fire || remove || reset)
            {
                _sawInput = true;
                Record("input", "inputTick=" + step.Tick + ";fire=" + fire + ";remove=" + remove + ";reset=" + reset
                    + ";ability=" + ability + ";sign=" + _command.sign,
                    _world.Runner ? _world.Runner.LocalPlayer.PlayerId : 1);
            }
            _cachedTick = step.Tick;
            _cached = new PlayerInputFrame(move, _yaw, _pitch, false, false, 0, fire, _shots, ability,
                magneticPolarity: (MagneticPolarity)(signalSelection ? _signalSign : _command.sign),
                magnetismRemovePressed: remove, magnetismResetPressed: reset);
            return _cached;
        }
        private IEnumerator ObserveSignals()
        {
            while (!_finished)
            {
                // Leer tras Render/LateUpdate, cuando las vistas han presentado la fuente de este frame.
                yield return new WaitForEndOfFrame();
                ObserveSignalsFrame();
            }
        }
        private void ObserveSignalsFrame()
        {
            if (_finished || _signalWatch == null || _world == null || !_world.Ready || Wall < _nextSignalFrame) return;
            _nextSignalFrame = Wall + .05;
            try
            {
                var e = Capture("signals-frame", _signalWatch.Moment);
                e.signals = N2QaSignals.Read(_world, _signalWatch.Moment, _signalTarget, new Vector2(_yaw, _pitch));
                _events.WriteLine(JsonUtility.ToJson(e));
                var s = e.sentinels[_signalWatch.Target[1] - '1'];
                var moment = _signalCapturing ? null : _signalWatch.Advance(s.adhered, s.ai == "Neutralized");
                if (moment != null)
                {
                    // Guardar el frame que observó el cambio; otra espera EndOfFrame puede perder la adhesión.
                    e.eventName = "signals-capture"; e.detail = moment; e.signals.moment = moment;
                    Texture2D texture = null;
                    try { SaveSignalsCapture(e, moment, ref texture); }
                    finally { if (texture) Destroy(texture); }
                }
                if (_signalWatch.Complete || (_step.Tick - _watchTick) * _step.DeltaTime > 24 || Wall - _watchBegan > 180) _signalWatch = null;
            }
            catch (Exception e) { _failure = "FALLA: lectura de señales: " + e.Message; _signalWatch = null; Record("harness_error", _failure); }
        }
        private IEnumerator CaptureSignals(string moment, bool completeCommand)
        {
            _signalCapturing = true;
            Evidence capture = null;
            Texture2D texture = null;
            try
            {
                yield return new WaitForEndOfFrame();
                try
                {
                    capture = Capture("signals-capture", moment);
                    capture.signals = N2QaSignals.Read(_world, moment, _signalTarget, new Vector2(_yaw, _pitch));
                }
                catch (Exception e) { capture = null; CaptureFailure(e); }
                if (capture == null) yield break;
                SaveSignalsCapture(capture, moment, ref texture);
            }
            finally
            {
                if (texture) Destroy(texture);
                _signalCapturing = false;
                if (completeCommand) { _busy = false; Done(); }
            }
        }
        private void CaptureFailure(Exception e)
        {
            _failure = e.Message.StartsWith("SIN EVIDENCIA", StringComparison.Ordinal) ? e.Message : "FALLA: captura: " + e.Message;
            Record("harness_error", _failure);
        }
        private void SaveSignalsCapture(Evidence e, string moment, ref Texture2D texture)
        {
            try
            {
                if (string.IsNullOrEmpty(moment) || moment.Length > 80 || moment.Any(c => !char.IsLetterOrDigit(c) && c != '-'))
                    throw new ArgumentException("Nombre de captura inválido.");
                var folder = Path.Combine(_options.Output, "senales"); Directory.CreateDirectory(folder);
                var path = Path.Combine(folder, moment + ".png");
                if (File.Exists(path)) throw new IOException("La evidencia de señales ya existe: " + path);
                texture = ScreenCapture.CaptureScreenshotAsTexture();
                if (!texture) throw new InvalidOperationException("SIN EVIDENCIA: framebuffer no disponible.");
                var pixels = texture.GetPixels32();
                e.signals.blackFraction = pixels.Length == 0 ? 1f
                    : pixels.Count(p => p.r <= 8 && p.g <= 8 && p.b <= 8) / (float)pixels.Length;
                e.signals.width = texture.width; e.signals.height = texture.height;
                e.signals.png = "senales/" + moment + ".png";
                File.WriteAllBytes(path, texture.EncodeToPNG());
                var json = JsonUtility.ToJson(e);
                File.WriteAllText(Path.ChangeExtension(path, ".json"), json);
                _events.WriteLine(json);
            }
            catch (Exception error) { CaptureFailure(error); }
        }
        private void Done()
        {
            if ((_command.action == "shot" || _command.action == "remove" || _command.action == "reset") && !_sawInput && _failure.Length == 0)
                _failure = "SIN EVIDENCIA: tick de entrada no muestreado";
            _done = true; Record("done", _failure); WriteState();
        }
        private async void Leave()
        {
            _busy = true;
            try
            {
                if (_world == null || !_world.Runner || _world.Runner.IsServer)
                    throw new InvalidOperationException("Esta corrida solo desconecta al cliente por la API normal.");
                Record("before_leave", "RequestLeaveAsync");
                // La prueba de desconexión necesita el veredicto después de cerrar el runner.
                await FusionSessionGateway.Active.RequestLeaveAsync();
                _done = true; Record("left", "salida normal;Host Mode no migra host"); WriteState();
            }
            catch (Exception e) { _failure = "SIN EVIDENCIA: salida: " + e.Message; _done = true; WriteState(); }
            finally { _busy = false; }
        }
        public void BeforeStep(in SimulationStep step) { _step = step; _world?.MaintainQaIsolation(); }
        public void InputConsumed(in PlayerInputFrame input, in SimulationStep step, ulong player)
        {
            if (input.AbilityPressed || input.MagnetismRemovePressed || input.MagnetismResetPressed)
                Record("consumed", "player=" + player + ";tick=" + step.Tick + ";ability=" + input.SelectedAbility);
        }
        public void AuthorityEvent(string name, string actor, string target, string value, Vector3 position, string detail, int sourceTick, int sequence) { }
        public void AfterStep(in SimulationStep step)
        {
            if (!_bound || _finished || _world == null || !_world.Ready) return;
            _step = step; Record("tick", "pose=" + (_world.Authority ? "fisica" : "render"));
            _world.MaintainQaIsolation();
        }
        internal void NetworkBefore()
        {
            if (!_bound || !_world.Ready || !_world.Runner.IsForward) return;
            var runner = _world.Runner;
            _step = new SimulationStep((ulong)runner.Tick.Raw, runner.DeltaTime, runner.Tick.Raw * (double)runner.DeltaTime);
            if (!_world.Authority) return;
            _world.MaintainQaIsolation();
            foreach (var p in NetPlayer.All)
                if (p && p.Object && p.Object.IsValid && p.Runner == runner && p.GetInput(out NetPlayerInput input)
                    && (input.Buttons.IsSet(NetPlayerInput.ButtonFire) || input.Buttons.IsSet(NetPlayerInput.ButtonMagneticReset)
                        || input.Buttons.IsSet(NetPlayerInput.ButtonMagneticRemove)))
                    Record("consumed", "player=" + p.Object.InputAuthority.PlayerId + ";tick=" + runner.Tick.Raw
                        + ";ability=" + (input.TrySelection(out var kind) ? kind.ToString() : "Invalid"));
        }
        private void Resolved(MagneticResolution resolution)
        {
            Record("resolved", "player=" + resolution.Command.Player + ";target=" + resolution.Command.Target
                + ";action=" + resolution.Command.Action + ";reason=" + resolution.Reason,
                resolution.Command.Player, resolution.Command.Target);
        }
        private void Neutralized(SentinelNeutralized e)
        {
            var evidence = Capture("neutralized", "cause=" + e.Cause + ";tick=" + e.Tick + ";sentinel=" + e.Sentinel.Value);
            evidence.impactor = e.Impactor.Value;
            _events?.WriteLine(JsonUtility.ToJson(evidence));
        }
        private void Recovered(BodyRecovered e) => Record("recovered", "body=" + e.EntityId.Value + ";tick=" + e.Tick);
        private Evidence Capture(string name, string detail, int player = 0, int target = 0)
        {
            var e = new Evidence { eventName = name, role = ExpectedRole, qaCase = _options.N2Case,
                scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, wall = Wall, tick = _step.Tick,
                time = _step.Time, dt = _step.DeltaTime, inputTick = _lastInputTick, id = _command.id,
                action = _command.action, target = _command.target, start = _start, end = _end, sampled = _sampledShot,
                done = _done, ready = _bound && _world.Ready, failure = _failure, errors = _errors,
                detail = detail, result = _result, player = player, resolvedTarget = target };
            e.joinReady = FindObjectsByType<FusionSessionGateway>().Any(g => g.isActiveAndEnabled);
            if (!e.ready) return e;
            var state = _world.State;
            e.authority = _world.Authority; e.players = _world.Players; e.feet = _world.Feet; e.eye = _world.Eye;
            e.localPlayer = _world.Runner ? _world.Runner.LocalPlayer.PlayerId : 1;
            e.preflight = _command.action == "probe" ? _preflight : null;
            e.qaOrientation = new Vector2(_yaw, _pitch);
            e.commandWallSeconds = Wall - _began; e.tickStallSeconds = Wall - _progressWall;
            e.waypoint = _route?.Index ?? -1;
            e.waypointDistance = _route == null ? -1 : Vector2.Distance(new Vector2(e.feet.x, e.feet.z), _route.Waypoint);
            e.positive = state.Positive; e.negative = state.Negative; e.capacity = state.Capacity; e.latched = state.LatchedBody;
            e.gate = _world.Gate; e.gatePending = state.GateClosePending; e.recoveryPending = state.RecoveryPending;
            e.requiresGravity = _world.Config.CaptureRequiresAlteredGravity; e.adhesionEnabled = _world.Config.SentinelAdhesionEnabled;
            e.hud = _world.HudText;
            e.hudLimit = e.hud.Contains(Fracture.UI.MagnetismHudView.Message(MagneticReason.ChargeLimit));
            e.bodies = _world.ReadBodies(); e.sentinels = _world.ReadSentinels(_step.Tick); e.actors = _world.ReadActors();
            e.guardian = _world.ReadGuardian(_step.Tick); e.guardianBox = _world.ReadGuardianBox(); e.guardianParked = _world.GuardianParked;
            e.renderTime = _world.Runner ? _world.Runner.RemoteRenderTime : _step.Time;
            _lastReady = e;
            return e;
        }
        private void Record(string name, string detail, int player = 0, int target = 0)
        { _events?.WriteLine(JsonUtility.ToJson(Capture(name, detail, player, target))); }
        private void WriteState()
        {
            var path = Path.Combine(_options.Output, "state.json");
            File.WriteAllText(path + ".tmp", JsonUtility.ToJson(Capture("state", "")));
            try { if (File.Exists(path)) File.Replace(path + ".tmp", path, null); else File.Move(path + ".tmp", path); }
            catch (IOException) { /* Un lector concurrente: la traza JSONL conserva evidencia; reintentar en Update. */ }
        }
        private void Finish(string result, string reason)
        {
            if (_finished) return;
            if (result != "PASA" && result != "FALLA" && result != "SIN EVIDENCIA") result = "SIN EVIDENCIA";
            if (_errors > 0) { result = "FALLA"; reason += ";errores=" + _errors; }
            _done = true; _result = result;
            var measured = Capture("result", reason);
            if (!measured.ready && _lastReady != null)
            {
                measured.bodies = _lastReady.bodies; measured.sentinels = _lastReady.sentinels;
                measured.guardian = _lastReady.guardian; measured.guardianBox = _lastReady.guardianBox;
                measured.positive = _lastReady.positive; measured.negative = _lastReady.negative;
                measured.latched = _lastReady.latched; measured.gate = _lastReady.gate;
                measured.detail += ";ultima-muestra-lista-tick=" + _lastReady.tick;
            }
            _events.WriteLine(JsonUtility.ToJson(measured)); WriteState();
            Debug.Log("[QA-N2] caso=" + _options.N2Case + " resultado=" + result + " motivo=" + reason.Replace('\n', ' ')
                + " rol=" + measured.role + " ticks=" + measured.tick + " plazas+=" + measured.positive + " plazas-=" + measured.negative
                + " latched=" + measured.latched + " compuerta=" + measured.gate + " medidas=" + JsonUtility.ToJson(measured));
            _finished = true; _events.Flush();
            Application.Quit(result == "PASA" ? 0 : result == "FALLA" ? 1 : 2);
        }
        private void Log(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            ++_errors;
            _events?.WriteLine(JsonUtility.ToJson(new Evidence { eventName = "error", qaCase = _options.N2Case,
                wall = Wall, detail = message + "\n" + stack, errors = _errors }));
        }
        private void OnDestroy()
        {
            Application.logMessageReceived -= Log;
            Application.runInBackground = _previousBackground;
            if (_world != null)
            {
                if (_world.Input && ReferenceEquals(_world.Input.ScriptedInput, this)) _world.Input.ScriptedInput = null;
                if (_world.Runner && _probe) _world.Runner.RemoveGlobal(_probe);
                if (_world.Runner && _after) _world.Runner.RemoveGlobal(_after);
                _world.Dispose();
            }
            if (_probe) Destroy(_probe);
            if (_after) Destroy(_after);
            if (ReferenceEquals(SimulationInstrumentation.BootInput, this)) SimulationInstrumentation.BootInput = null;
            if (ReferenceEquals(SimulationInstrumentation.Observer, this)) SimulationInstrumentation.Observer = null;
            _events?.Dispose();
        }
    }
}
