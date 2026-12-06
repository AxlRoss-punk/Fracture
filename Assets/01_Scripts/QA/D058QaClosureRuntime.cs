using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Networking.FusionAdapter;
using Fracture.Offline;
using Fracture.Physics;
using Fracture.UI;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.QA
{
    /// <summary>QA D058 optativa. Observa reglas reales; Q3 secuencia R y B8e conduce entrada normal.
    /// QBeam declara colocaciones sintéticas autoritativas. No escribe guardados ni concede permisos.
    /// Auto solo se habilita con CLI D058 explícita.</summary>
    public sealed partial class D058QaClosureRuntime : MonoBehaviour, IScriptedPlayerInput, IScriptedInputClock
    {
        public const string ScenarioFlag = "-fracture-qa-d058-scenario";
        public const string ControlFlag = "-fracture-qa-d058-control";
        public const string OperatorFlag = "-fracture-qa-d058-operator";
        public const string AutoFlag = "-fracture-qa-d058-auto";
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private string _scenario, _control, _operator, _watch;
        private int _controlConflicts;
        private int _lastCommand, _charged, _motion, _recovered, _checkpoints, _shots, _traps;
        private double _next, _releaseAt, _arrivalAt, _freshAt;
        private int _checkpointTicks;
        private bool _checked, _fresh;
        private readonly string _process = Guid.NewGuid().ToString("N");
        private readonly List<Action> _unsub = new List<Action>();
        private readonly Dictionary<ManipulableBody, Vector3> _positions = new Dictionary<ManipulableBody, Vector3>();
        private readonly Dictionary<ulong, PlayerResourceSnapshot> _resources = new Dictionary<ulong, PlayerResourceSnapshot>();
        private readonly Dictionary<ulong, int> _playerCharges = new Dictionary<ulong, int>();
        private readonly Dictionary<int, D058QaActor> _retryEvidence = new Dictionary<int, D058QaActor>();
        private CampaignRuntimePorts _scope;
        private NetworkRunner _runner;
        private OfflineSimulationDriver _driver;
        private FusionCampaignAdapter _netCampaign;
        private OfflineCampaignAdapter _offlineCampaign;
        private NetSaveAdapter _saveObserver;
        private OfflineSaveAdapter _offlineSaveObserver;
        private CampaignSnapshot _campaign;
        private CampaignSnapshot _phaseSnapshot;
        private bool _hasPhaseSnapshot;
        private CampaignFlow _observedFlow;
        private long _deadline;
        private ulong _countdownEpoch;
        private double _sceneStartTime;
        private int _q2Players;
        private string _trapState;
        private PlayerInputReader _input;
        private IScriptedPlayerInput _previous;
        private CampaignQaTickPlan _plan;
        private bool _armed, _pressed, _released;
        private long _firstInput, _requestTick = -1;
        private ulong _offlineRequestEpoch;
        private long _clockOffset, _lastClockTick;
        private int _hiddenShots;
        private float _nearHealth;
        private ulong _q3Epoch;
        private bool _measuring, _focusLost;
        private string _fpsScene;
        private double _fpsStart;
        private readonly List<float> _frames = new List<float>();
        private readonly HashSet<string> _automatic = new HashSet<string>();
        private bool _auto;
        private string _autoAction;
        private Collider _autoTarget;
        private SaveStation _autoStation;
        private double _autoLimit, _autoShotAt;
        private ulong _autoSequence, _autoRevision;
        private int _autoCharged, _autoMotion;
        private string _autoInventory;
        private ulong _autoPartId;
        private ulong _autoEpoch;
        private ulong _autoRun;
        private int _autoLives;
        private int _autoAvatars = 1;
        private SentinelController _autoSentinel;
        [Serializable] private sealed class FpsResult
        {
            public string contract = D058QaClosureContract.Version, role, scene;
            public int frames;
            public double seconds, mean, p95ms, worstMs;
            public bool valid;
        }
        public bool UseInputTick => true;

        private static string Argument(string flag, bool required = true)
        {
            var args = Environment.GetCommandLineArgs(); int at = Array.IndexOf(args, flag);
            if (at < 0 && !required) return null;
            if (at < 0 || at + 1 >= args.Length || args[at + 1].StartsWith("-", StringComparison.Ordinal)
                || Array.LastIndexOf(args, flag) != at) throw new ArgumentException("Flag B8b ausente/duplicado: " + flag);
            return args[at + 1];
        }
        internal static void Boot()
        {
            try
            {
                string scenario = Argument(ScenarioFlag), control = Argument(ControlFlag), actor = Argument(OperatorFlag);
                var qa = CampaignQaCommandLine.Current;
                int autoFlags = Environment.GetCommandLineArgs().Count(a => a == AutoFlag);
                if (!qa.IsValid || !qa.D058 || !D058QaClosureContract.Scenarios.Contains(scenario) || !SafePath(control)
                    || (actor != "Offline" && actor != "Host" && actor != "Client") || autoFlags > 1) throw new ArgumentException("CLI B8b/Auto inválida");
                // B8h-fix1: tampoco aceptar CLI directa que eluda la puerta del lanzador.
                if (autoFlags == 1 && !D058QaClosureContract.CanAuto(scenario))
                    throw new ArgumentException(D058QaClosureContract.AutoUnavailableReason(scenario));
                bool restoreAuto = autoFlags == 1 && (scenario == "Q6a" || scenario == "Q4b");
                if (scenario == "QBeam" && autoFlags != 1) throw new ArgumentException("QBeam requiere CLI -Auto explícita");
                if (restoreAuto && ((scenario == "Q6a" && actor == "Client") || (scenario == "Q4b" && qa.Offline)))
                    throw new ArgumentException("Auto B8h: Q6a solo Offline/Host y Q4b solo red");
                string count = restoreAuto ? Argument("-fracture-qa-d058-auto-avatars") : "1";
                if (count != "1" && count != "2") throw new ArgumentException("Auto B8h: censo esperado inválido");
                var go = new GameObject("QA-D058-Closure"); DontDestroyOnLoad(go);
                var observer = go.AddComponent<D058QaClosureRuntime>();
                observer._scenario = scenario; observer._control = control; observer._operator = actor;
                observer._auto = autoFlags == 1;
                if (observer._auto && (scenario == "Q6a" || scenario == "Q4b"))
                {
                    observer._autoAvatars = int.Parse(count, CultureInfo.InvariantCulture);
                    if (scenario == "Q4b" && actor != "Offline" && qa.Action == CampaignQaAction.Join) observer._watch = "joined";
                }
                Application.logMessageReceived += observer.Log;
                SceneManager.sceneLoaded += observer.SceneLoaded;
                Debug.Log("[QA-D058-Closure-Capabilities] " + D058QaClosureContract.Version);
                if (observer._auto) Debug.Log("[QA-D058-Closure-Auto-Capabilities] b8e-v1");
                if (observer._auto && (scenario == "Q6a" || scenario == "Q4b")) Debug.Log("[QA-D058-Closure-Auto-Capabilities] b8h-v1");
                if (observer._auto && scenario == "QBeam") Debug.Log("[QA-D058-Closure-Auto-Capabilities] qbeam-v1");
            }
            catch (ArgumentException error) { Debug.LogError("[QA-D058-Closure-Failure] " + error.Message); }
        }
        private static bool SafePath(string path)
        {
            if (!Path.IsPathRooted(path)) return false;
            var parent = new DirectoryInfo(Path.GetDirectoryName(path)); bool qa = false;
            while (parent != null)
            {
                qa |= parent.Name == "QA_Salida";
                if (parent.Exists && (parent.Attributes & FileAttributes.ReparsePoint) != 0) return false;
                parent = parent.Parent;
            }
            return qa && (!File.Exists(path) || (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0);
        }
        private string Role => CampaignQaCommandLine.Current.Offline ? "Offline" : CampaignQaCommandLine.Current.Action == CampaignQaAction.Join ? "Client" : "Host";
        private void LateUpdate()
        {
            try
            {
                Attach(); ObserveFlow(); ObserveRecovery(); AdvanceQ3();
                if (_auto) AdvanceAuto();
                if (_auto && _scenario == "QBeam") AdvanceBeamQa();
                if (_measuring)
                {
                    _frames.Add(Time.unscaledDeltaTime); _focusLost |= !Application.isFocused || SceneManager.GetActiveScene().path != _fpsScene;
                    if (Time.realtimeSinceStartupAsDouble - _fpsStart >= 60) FinishFps();
                }
                if (Time.realtimeSinceStartupAsDouble < _next) return;
                _next = Time.realtimeSinceStartupAsDouble + .1;
                var sample = Capture(""); Write(sample); Automatic(sample);
                if (!SafePath(_control) || !File.Exists(_control)) return;
                string text;
                // El lanzador sustituye el archivo con File.Replace: un conflicto de uso compartido momentáneo
                // se reintenta al siguiente muestreo (máx. 50 seguidos, ~5 s); cualquier otro error o la persistencia fallan.
                try
                {
                    using (var stream = new FileStream(_control, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var reader = new StreamReader(stream)) text = reader.ReadToEnd();
                    _controlConflicts = 0;
                }
                catch (IOException error) when (TransientControlConflict(error) && ++_controlConflicts <= MaxControlConflicts) { return; }
                var command = text.Trim().Split(' ');
                if (command.Length != 2 || !int.TryParse(command[0], out int id) || id <= _lastCommand) return;
                string label = command[1];
                if (label.StartsWith("auto-", StringComparison.Ordinal))
                { _lastCommand = id; AutoCommand(label); return; }
                bool watch = label.StartsWith("watch-", StringComparison.Ordinal) && D058QaClosureContract.Steps(_scenario).Contains(label.Substring(6));
                if (!D058QaClosureContract.Steps(_scenario).Contains(label) && label != "arm" && !watch)
                    throw new ArgumentException("Marca B8b desconocida: " + label);
                _lastCommand = id;
                if (label == "arm") _armed = true;
                if (watch) _watch = label.Substring(6);
                Write(Capture(label));
                if (label == "hiddenFire") _hiddenShots = sample.baseShots;
                if (label == "near") _nearHealth = sample.players.Single(p => p.id == sample.subject).health;
                if (label == "window")
                { _frames.Clear(); _focusLost = !Application.isFocused; _fpsScene = SceneManager.GetActiveScene().path; _fpsStart = Time.realtimeSinceStartupAsDouble; _measuring = true; }
            }
            catch (Exception error) { Fail(error); }
        }
        private void Fail(Exception error)
        {
            Cleanup(); enabled = false;
            Debug.LogError("[QA-D058-Closure-Failure] " + error.Message);
        }
        // Fusion no permite leer RuntimeConfig (DeltaTime) hasta el primer estado del servidor: el observador espera a que sea legible.
        // Solo se tolera esa excepción concreta de inicialización; cualquier otra llega a Fail con su mensaje original.
        private static bool RunnerReady(NetworkRunner runner)
        {
            try { return runner.DeltaTime > 0; }
            catch (Exception error) when (error.Message.Contains("RuntimeConfig can only be read after the first state update")) { return false; }
        }
        public const int MaxControlConflicts = 50;
        // Conflictos de uso compartido/bloqueo (Win32 32 y 33, o el mensaje de Mono) y el hueco de File.Replace (archivo ausente).
        public static bool TransientControlConflict(IOException error)
        {
            int code = error.HResult & 0xFFFF;
            return code == 32 || code == 33 || error is FileNotFoundException
                || error.Message.StartsWith("Sharing violation", StringComparison.Ordinal);
        }
        private void Attach()
        {
            var scene = SceneManager.GetActiveScene();
            _runner = FindObjectsByType<NetworkRunner>().SingleOrDefault(r => r.IsRunning && RunnerReady(r));
            _driver = FindObjectsByType<OfflineSimulationDriver>().SingleOrDefault(d => d.isActiveAndEnabled);
            CampaignFeatureSceneConfig.TryResolve(scene, out var config, out _, out _);
            var scope = config ? config.Runtime : null;
            var net = _runner ? FusionCampaignAdapter.ForRunner(_runner) : null;
            var offline = _driver ? _driver.Campaign : null;
            if (ReferenceEquals(scope, _scope) && net == _netCampaign && offline == _offlineCampaign) return;
            Unbind(); _scope = scope; _resources.Clear(); _positions.Clear(); _retryEvidence.Clear(); _trapState = null;
            _netCampaign = net; _offlineCampaign = offline; _campaign = default; _hasPhaseSnapshot = false;
            if (scope == null) return;
            scope.ResourcesChanged += Resource; _unsub.Add(() => scope.ResourcesChanged -= Resource);
            if (_netCampaign)
            {
                var campaign = _netCampaign; campaign.SnapshotChanged += Changed;
                _unsub.Add(() => { if (campaign) campaign.SnapshotChanged -= Changed; }); _campaign = campaign.Snapshot;
            }
            if (_offlineCampaign)
            {
                var campaign = _offlineCampaign; campaign.SnapshotChanged += Changed;
                _unsub.Add(() => { if (campaign) campaign.SnapshotChanged -= Changed; }); _campaign = campaign.Snapshot;
            }
            foreach (var world in FindObjectsByType<RaycastManipulationWorld>())
            {
                Action<BodyRecovered> recovered = _ => ++_recovered;
                world.BodyRecovered += recovered; _unsub.Add(() => { if (world) world.BodyRecovered -= recovered; });
            }
            if (_driver?.Life != null)
            {
                var life = _driver.Life;
                Action<PlayerRespawned> respawn = r => CountShortRetry((int)r.Player.Value);
                life.PlayerRespawned += respawn; _unsub.Add(() => life.PlayerRespawned -= respawn);
            }
            if (_driver)
            {
                var progression = _driver.GetComponent<OfflineProgressionAdapter>();
                if (progression)
                {
                    Action<BaseShotResult, Vector3> shot = (r, _) => { if (r.Accepted) ++_shots; };
                    progression.BaseShotResolved += shot; _unsub.Add(() => { if (progression) progression.BaseShotResolved -= shot; });
                }
            }
        }
        private void Resource(PlayerResourceSnapshot r)
        {
            if (_resources.TryGetValue(r.Player.Value, out var old) && old.Generation == r.Generation && r.Energy < old.Energy - .001f)
            {
                ++_charged; // Gasto confirmado por regla o foto replicada, sin inferir pulsaciones de teclado.
                _playerCharges[r.Player.Value] = Charges(r.Player.Value) + 1;
            }
            _resources[r.Player.Value] = r;
        }
        private int Charges(ulong player)
        {
            int count;
            return _playerCharges.TryGetValue(player, out count) ? count : 0;
        }
        private void ObserveRecovery()
        {
            var next = _runner && NetMissionState.Current && NetMissionState.Current.Object && NetMissionState.Current.Object.IsValid
                ? NetMissionState.Current.Saves : null;
            if (_saveObserver != next)
            {
                if (_saveObserver) _saveObserver.RecoveryChanged -= RecoveryChanged;
                _saveObserver = next; if (_saveObserver) _saveObserver.RecoveryChanged += RecoveryChanged;
            }
            var offline = _driver ? _driver.Saves : null;
            if (_offlineSaveObserver != offline)
            {
                if (_offlineSaveObserver) _offlineSaveObserver.RecoveryChanged -= RecoveryChanged;
                _offlineSaveObserver = offline; if (_offlineSaveObserver) _offlineSaveObserver.RecoveryChanged += RecoveryChanged;
            }
        }
        private void RecoveryChanged()
        {
            Guard(() =>
            {
                var sample = Capture("recovery");
                // Offline publica el comienzo de recuperación dentro del paso que aceptó R.
                if (_driver && sample.cause == "LevelRestart" && sample.recoveryId > 0 && _offlineRequestEpoch != sample.campaignEpoch)
                { _requestTick = sample.tick; _offlineRequestEpoch = sample.campaignEpoch; sample = Capture("restart_request"); Write(sample); }
                else Write(sample);
                Automatic(sample);
            });
        }
        private void Guard(Action action) { try { action(); } catch (Exception error) { Fail(error); } }
        // Como en D-053, escuchar el flujo puro conserva el tick de decisión dentro de Step.
        // SnapshotChanged del adaptador Fusion se publica en Pump y puede llegar varios ticks después.
        private void ObserveFlow()
        {
            var flow = _netCampaign ? Field<CampaignFlow>(_netCampaign, "_flow")
                : _offlineCampaign ? Field<CampaignFlow>(_offlineCampaign, "_flow") : null;
            if (ReferenceEquals(flow, _observedFlow)) return;
            if (_observedFlow != null) _observedFlow.SnapshotChanged -= FlowChanged;
            _observedFlow = flow;
            if (flow != null) flow.SnapshotChanged += FlowChanged;
        }
        private void FlowChanged(CampaignSnapshot snapshot)
        {
            Guard(() =>
            {
                _campaign = snapshot;
                if (_scenario == "Q2" && snapshot.State == CampaignState.VictoryCountdown) Write(Capture("q2_frozen"));
                if (_scenario.StartsWith("Q3", StringComparison.Ordinal) && snapshot.State == CampaignState.VictoryCountdown)
                {
                    _deadline = Deadline(snapshot); _countdownEpoch = snapshot.Epoch;
                    Write(Capture("q3_countdown"));
                }
                if (snapshot.State != CampaignState.Loading) return;
                if (_scenario == "Q2")
                { var departure = Capture("q2_departure"); _q2Players = departure.players.Length; Write(departure); }
                if (_scenario.StartsWith("Q3", StringComparison.Ordinal))
                { var sample = Capture("q3_decision"); sample.decisionTick = sample.tick; Write(sample); }
            });
        }
        private long Deadline(CampaignSnapshot snapshot) => (long)Math.Ceiling(snapshot.CountdownUntil / (_runner ? (double)_runner.DeltaTime : Time.fixedDeltaTime));
        private void Changed(CampaignSnapshot snapshot)
        { Guard(() => OnChanged(snapshot)); }
        private void OnChanged(CampaignSnapshot snapshot)
        {
            _campaign = snapshot;
            if (_armed && _plan == null && snapshot.State == CampaignState.VictoryCountdown)
            {
                double dt = _runner ? _runner.DeltaTime : Time.fixedDeltaTime;
                long deadline = Deadline(snapshot);
                int offset = _scenario == "Q3early" ? -8 : _scenario == "Q3late" ? 8 : 0;
                _checkpointTicks = CampaignQaTickPlan.DurationTicks(_driver ? _driver.Retry.CheckpointSeconds : LocalLife().CheckpointHold, dt);
                _plan = new CampaignQaTickPlan(deadline, CampaignQaTickPlan.DurationTicks(_driver ? _driver.Retry.RestartSeconds : LocalLife().RestartHold, dt), offset);
                _q3Epoch = _scope.WorldEpoch;
                AdvanceQ3();
            }
            // Fusion publica también cambios de reloj en Playing. Solo las transiciones necesitan
            // captura inmediata; LateUpdate ya conserva el muestreo periódico y RecoveryChanged la recuperación.
            if (!PhaseChanged(snapshot)) return;
            var sample = Capture("phase"); Write(sample); Automatic(sample);
        }
        private bool PhaseChanged(CampaignSnapshot snapshot)
        {
            bool changed = !_hasPhaseSnapshot || snapshot.State != _phaseSnapshot.State || snapshot.Epoch != _phaseSnapshot.Epoch
                || snapshot.RunId != _phaseSnapshot.RunId
                || snapshot.Current.Id != _phaseSnapshot.Current.Id || snapshot.Target.Id != _phaseSnapshot.Target.Id
                || snapshot.OperationId != _phaseSnapshot.OperationId;
            _phaseSnapshot = snapshot; _hasPhaseSnapshot = true;
            return changed;
        }
        private void Automatic(D058QaClosureSample sample)
        {
            if (_auto && (_scenario == "Q6a" || _scenario == "Q4b") && sample.ready && sample.canonical
                && ((_watch == "resumed" && sample.avatars == _autoAvatars) || (_watch == "joined" && sample.avatars == 2)) && _automatic.Add(_watch))
            { sample.label = _watch; Write(sample); return; }
            if (_scenario == "Q2" && sample.authority && sample.ready && sample.level == "N2" && _q2Players > 0 && sample.players.Length == _q2Players
                && sample.players.All(p => p.generation > 0) && _automatic.Add("q2_entry"))
            { var entry = Capture("q2_entry"); Write(entry); }
            if (_scenario.StartsWith("Q3", StringComparison.Ordinal) && sample.authority && _countdownEpoch > 0
                && sample.ready && sample.phase == "Playing" && sample.campaignEpoch > _countdownEpoch && _automatic.Add("q3_arrival"))
            { var arrival = Capture("q3_arrival"); Write(arrival); }
            string label = null;
            if (_scenario == "Q5a" && Role != "Client" && sample.phase == Argument("-fracture-qa-d058-cut")) label = "beforeClose";
            if (_scenario == "Q4a" && Role == "Host")
                label = sample.phase == "VictoryCountdown" ? "closedVictory" : sample.phase == "Loading" ? "closedLoading"
                    : sample.recovery == "GameOver" ? "closedGameOver" : sample.recovery == "Preparing" || sample.recovery == "Restoring" ? "closedRestore" : null;
            if (_scenario == "Camouflage" && sample.ready && _watch != null)
            {
                var subject = sample.players.SingleOrDefault(p => p.id == sample.subject);
                if (subject != null && ((_watch == "fire" && sample.baseShots > _hiddenShots && subject.camouflage != 2)
                    || (_watch == "sprint" && subject.camouflage != 2 && sample.inCamouflageVolume)
                    || (_watch == "exit" && subject.camouflage != 2 && !sample.inCamouflageVolume)
                    || (_watch == "caught" && subject.health < _nearHealth && subject.camouflage == 2))) label = _watch;
            }
            if (label == null || (_scenario == "Q4a" && label != _watch) || !_automatic.Add(label)) return;
            sample.label = label; Write(sample);
            if (_scenario == "Q5a") Application.Quit(); // Salida QA exacta dentro de la publicación de fase; no altera el flujo.
        }
        private void Log(string message, string stack, UnityEngine.LogType type)
        { Guard(() => OnLog(message)); }
        private void OnLog(string message)
        {
            if (message.StartsWith("[QA-D058", StringComparison.Ordinal)) return;
            if (message.StartsWith("[Vida] jugador ", StringComparison.Ordinal) && message.EndsWith(" reinicia la misión (D-028)", StringComparison.Ordinal))
            {
                if (!_runner || !_runner.IsServer || _runner.IsResimulation) return;
                var life = NetLife.All.FirstOrDefault(l => l && l.Object && l.Object.IsValid && l.Runner == _runner
                    && message == "[Vida] jugador " + l.Object.InputAuthority + " reinicia la misión (D-028)");
                if (!life) return;
                _requestTick = _runner.Tick.Raw;
                var sample = Capture("restart_request");
                sample.subject = life.Object.InputAuthority.PlayerId;
                if (_observedFlow != null) ApplySnapshot(sample, _observedFlow.Snapshot);
                Write(sample);
            }
            if (_runner && _runner.IsServer && message.Contains(" reaparece en el checkpoint "))
                foreach (var life in NetLife.All.Where(l => l && l.Object && l.Object.IsValid && l.Runner == _runner))
                    if (message.StartsWith("[Vida] jugador " + life.Object.InputAuthority + " reaparece en el checkpoint ", StringComparison.Ordinal))
                        CountShortRetry(life.Object.InputAuthority.PlayerId);
        }
        private void CountShortRetry(int id)
        {
            if (_retryEvidence.TryGetValue(id, out var r) && r.checkpointSeconds > 0
                && r.retrySeconds >= r.checkpointSeconds && r.retrySeconds < r.restartSeconds) ++_checkpoints;
            _retryEvidence.Remove(id);
        }
        private static T Field<T>(object target, string name)
        {
            if (target == null) return default;
            var field = target.GetType().GetField(name, Fields);
            if (field == null) throw new InvalidOperationException("Diagnóstico QA desactualizado: " + name);
            return (T)field.GetValue(target);
        }
        private NetLife LocalLife() => NetPlayer.All.First(p => p && p.Object && p.Object.IsValid && p.Runner == _runner && p.HasInputAuthority).GetComponent<NetLife>();
        private void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Guard(() => OnSceneLoaded());
        }
        private void OnSceneLoaded()
        {
            // Fusion ya tiene reloj continuo. Offline reinicia su tick al cargar: conservamos el
            // orden del reloj de entrada QA, sin modificar el reloj que recibe ninguna regla.
            if (_plan != null && CampaignQaCommandLine.Current.Offline) _clockOffset = _lastClockTick + 1;
            Attach(); ObserveFlow(); AdvanceQ3();
            _sceneStartTime = _runner ? _runner.SimulationTime : 0;
        }
        private void AdvanceQ3()
        {
            if (_plan == null || _operator != Role || _released) return;
            // Solo el puerto de entrada de la composición seleccionada. Nunca toma una entrada de Offline en Fusion.
            var input = CompositionInput();
            if (input && !ReferenceEquals(input.ScriptedInput, this))
            { RestoreInput(); _input = input; _previous = input.ScriptedInput; input.ScriptedInput = this; }
            if (_scope != null && _scope.WorldEpoch > _q3Epoch && _campaign.State == CampaignState.Playing && Capture("").ready)
            {
                double now = Time.realtimeSinceStartupAsDouble;
                if (_arrivalAt == 0)
                {
                    _arrivalAt = now;
                    // Offline reinicia su reloj de simulación al cargar; el plan sigue perteneciendo al origen.
                    if (_runner) _plan.ObserveArrival(_runner.Tick.Raw, _checkpointTicks);
                    _fresh = Capture("").lives == 3;
                    _releaseAt = now + (_fresh ? .3 : _plan.HoldTicks * (_runner ? _runner.DeltaTime : Time.fixedDeltaTime) + 1);
                }
                if (!_checked && now >= _releaseAt)
                { _checked = true; _freshAt = now + .5; Write(Capture("q3_checked")); }
                if (_checked && (!_fresh || (_scope.WorldEpoch > _q3Epoch + 1)))
                { _released = true; RestoreInput(); }
            }
        }
        private PlayerInputReader CompositionInput()
        {
            var input = _driver ? Field<PlayerInputReader>(_driver, "_input") : null;
            if (!input && _runner)
            {
                var scene = SceneManager.GetActiveScene();
                input = FindObjectsByType<FusionSessionGateway>(FindObjectsInactive.Include)
                    .OrderBy(g => g.gameObject.scene == scene ? 0 : 1)
                    .SelectMany(g => g.GetType().GetFields(Fields).Where(f => f.FieldType == typeof(PlayerInputReader))
                        .Select(f => f.GetValue(g) as PlayerInputReader)).FirstOrDefault(i => i && i.gameObject.scene == scene);
            }
            return input;
        }
        private Transform LocalTransform() => _driver ? _input.transform : NetPlayer.All
            .FirstOrDefault(p => p && p.Object && p.Object.IsValid && p.Runner == _runner && p.HasInputAuthority)?.transform;
        private Vector3 AutoEye(Transform player)
        {
            if (!_driver) return player.position + Vector3.up * Field<float>(player.GetComponent<NetAbilities>(), "_eyeHeight");
            var composition = FindObjectsByType<OfflineTargetComposition>().Single(c => c.IsReady);
            return composition.CameraPivot.position;
        }
        private void AdvanceAuto()
        {
            var input = CompositionInput();
            if (input && input != _input)
            {
                RestoreInput();
                if (input.ScriptedInput != null) throw new InvalidOperationException("Auto: entrada ya ocupada");
                _input = input; _previous = input.ScriptedInput; input.ScriptedInput = this;
            }
            if (_input && !ReferenceEquals(_input.ScriptedInput, this)) throw new InvalidOperationException("Auto: entrada cedida a otro consumidor");
            if (_autoAction == null) return;
            var s = Capture("");
            if ((_scenario == "Q6a" || _scenario == "Q4b") && _autoAction != "defeat"
                && (s.run != _autoRun || s.epoch != _autoEpoch)) throw new InvalidOperationException("Auto B8h: recuperación inesperada durante la acción");
            bool done = AutoEffectObserved(s);
            if (done) { _autoAction = null; _autoTarget = null; _autoStation = null; _autoSentinel = null; Write(Capture("auto-done")); return; }
            if (Time.realtimeSinceStartupAsDouble > _autoLimit)
            {
                var abilities = _autoAction == "save" && !_driver ? LocalTransform()?.GetComponent<NetAbilities>() : null;
                throw new TimeoutException("Auto: sin efecto real de entrada " + _autoAction + (abilities
                    ? "; BaseShot disponible=" + _input.IsAbilityAvailable(AbilityKind.BaseShot)
                        + "; foco estación=" + abilities.FocusSaveStation + "; objetivo=" + abilities.FocusActionTarget
                        + "; generación=" + abilities.FocusActionGeneration + "; progreso=" + abilities.FocusProgress : ""));
            }
        }
        private bool AutoEffectObserved(D058QaClosureSample s)
        {
            return _autoAction == "save" ? s.ready && !s.pendingWrites && s.writeSucceeded && s.saveRevision > _autoRevision
                && s.station == _autoStation.Data.StationId && s.durableRevision == s.saveRevision && s.durableStation == s.station
                : _autoAction == "part" ? s.ready && s.inventory != _autoInventory
                    && s.parts.Any(p => p.id == _autoPartId && p.state == (int)WeaponPartState.Collected)
                : _autoAction == "defeat" ? s.ready && s.canonical && s.epoch > _autoEpoch && s.lives == _autoLives - 1 && s.cause == "TeamDown"
                : s.ready && s.players.Single(p => p.local).charged > _autoCharged && s.movingBodies > _autoMotion;
        }
        private void AutoCommand(string label)
        {
            if (_auto && _scenario == "QBeam") { BeamCommand(label); return; }
            if (!_auto || _autoAction != null)
                throw new InvalidOperationException("Orden Auto fuera de CLI D058/escenario o con acción pendiente");
            if (!D058QaClosureContract.CanAuto(_scenario))
                throw new InvalidOperationException(D058QaClosureContract.AutoUnavailableReason(_scenario));
            if (label == "auto-menu" && _scenario == "Q6b")
            {
                Write(Capture(label)); RestoreInput();
                if (_driver) { CampaignLaunch.Clear(); SceneManager.LoadScene("Menu_Principal"); } // Misma ruta que F10 Offline.
                else
                {
                    var menu = FindAnyObjectByType<SessionDebugMenu>();
                    if (!menu) throw new InvalidOperationException("Auto: sin menú normal de sesión");
                    menu.ReturnToMenu();
                }
                return;
            }
            if ((label == "auto-new" || label == "auto-join") && _scenario == "Q6b")
            {
                var s = Capture("");
                if (!s.menu || s.runners != 0 || s.avatars != 0 || s.offline != 0 || s.pendingWrites
                    || (label == "auto-join") != (Role == "Client")) throw new InvalidOperationException("Auto: arranque fuera del menú limpio/rol");
                var menu = FindAnyObjectByType<MainMenuController>();
                if (!menu) throw new InvalidOperationException("Auto: sin menú de campaña");
                Write(Capture(label));
                // Mismos métodos públicos que los botones; conserva el almacén QA y el ciclo normal.
                var qa = CampaignQaCommandLine.Current;
                bool launched = qa.Offline ? menu.TryStartNewCampaign()
                    : label == "auto-join" ? menu.TryJoinCampaign(qa.Room) : menu.TryHostCampaign(qa.Room, false);
                if (!launched) throw new InvalidOperationException("Auto: el menú rechazó Nueva/Unirse");
                return;
            }
            var before = Capture("");
            if (!before.ready || !_input || !LocalTransform()) throw new InvalidOperationException("Auto: composición no preparada");
            var player = LocalTransform(); var eye = AutoEye(player);
            _autoRun = before.run; _autoEpoch = before.epoch;
            bool restoreCase = _scenario == "Q6a" || _scenario == "Q4b";
            if (restoreCase && before.level != "N2") throw new InvalidOperationException("Auto B8h: solo preparación N2 declarada");
            if (restoreCase && (Role == "Client" || (_scenario == "Q6a" && _operator == "Client")))
                throw new InvalidOperationException("Auto B8h: la preparación solo la conduce Offline/Host");
            if ((label == "auto-save" && _scenario == "Q5b" && Role != "Client") || (label == "auto-save-s1" && restoreCase))
            {
                if (!_driver && !_input.IsAbilityAvailable(AbilityKind.BaseShot))
                    throw new InvalidOperationException("Auto: sin selección base disponible para registrar BaseShot en Fusion");
                _autoStation = FindObjectsByType<SaveStation>().Where(s => s.Data && s.Data.StationId % 10 == (restoreCase ? 1UL : 0UL))
                    .OrderBy(s => Vector3.Distance(player.position, s.transform.position)).FirstOrDefault();
                _autoTarget = _autoStation ? _autoStation.GetComponentsInChildren<Collider>().FirstOrDefault(c => c.enabled && !c.isTrigger) : null;
                _autoRevision = before.saveRevision; _autoAction = "save";
            }
            else if (label == "auto-push" && ((_scenario == "T1Synthetic" && Role == _operator) || restoreCase))
            {
                if ((before.permissions & 1) == 0) throw new InvalidOperationException("Auto: Empuje sin permiso real");
                _autoTarget = FindObjectsByType<ManipulableBody>().Where(b => b.isActiveAndEnabled && !b.GetComponent<SentinelController>()
                        && (b.Capabilities & ManipulationCapabilities.Push) != 0 && (_driver ? b.Id.IsValid
                            : b.GetComponent<NetManipulableBody>() is NetManipulableBody net && net.Object && net.Object.IsValid && net.Runner == _runner))
                    .Select(b => b.GetComponentInChildren<Collider>()).Where(c => c && c.enabled && !c.isTrigger && AutoVisible(c, eye, player))
                    .OrderBy(c => Vector3.Distance(eye, c.bounds.center)).FirstOrDefault();
                _autoCharged = before.players.Single(p => p.local).charged; _autoMotion = before.movingBodies; _autoAction = "push";
            }
            else if (label == "auto-part" && restoreCase)
            {
                // Solo observar disponibilidad; E recorre la interacción/autoridad normal y decide la recogida.
                // D-062 §5: recoger una parte de emboscada despertaría a su robot y la recuperación del QA podría
                // acabar en captura incidental. Se excluyen las partes ligadas en AmbushSceneConfig.
                var ambushParts = AmbushSceneConfig.FindFor(SceneManager.GetActiveScene())?.CaptureSlots()
                    .Select(slot => slot.Part).ToArray() ?? Array.Empty<Transform>();
                var available = FindObjectsByType<WeaponPartPickup>().Where(p => p.isActiveAndEnabled && Field<bool>(p, "_available")).ToArray();
                var eligible = available.Where(p => !ambushParts.Any(part => p.transform == part || p.transform.IsChildOf(part))).ToArray();
                if (available.Length > 0 && eligible.Length == 0)
                    throw new InvalidOperationException("Auto FALLA: solo quedan partes de emboscada (D-062); disponibles="
                        + string.Join(",", available.Select(p => Field<ulong>(p, "_partId"))));
                _autoTarget = eligible
                    .Select(p => p.GetComponentsInChildren<Collider>().FirstOrDefault(c => c.enabled && !c.isTrigger))
                    .Where(c => c && AutoVisible(c, eye, player)).OrderBy(c => Vector3.Distance(eye, c.bounds.center)).FirstOrDefault();
                _autoInventory = before.inventory; _autoAction = "part";
                _autoPartId = _autoTarget ? Field<ulong>(_autoTarget.GetComponentInParent<WeaponPartPickup>(), "_partId") : 0;
            }
            else if (label == "auto-defeat" && _scenario == "Q4b" && Role == "Host" && before.avatars == 1)
            {
                _autoSentinel = FindObjectsByType<SentinelController>().Where(c => c.isActiveAndEnabled
                        && c.State != SentinelState.Neutralized && (!_runner || c.GetComponent<NetSentinel>()?.Runner == _runner))
                    .OrderBy(c => Vector3.Distance(player.position, c.transform.position)).FirstOrDefault();
                _autoTarget = _autoSentinel ? _autoSentinel.GetComponentInChildren<Collider>() : null;
                _autoEpoch = before.epoch; _autoLives = before.lives; _autoAction = "defeat";
            }
            else throw new InvalidOperationException("Orden Auto desconocida/rol incorrecto: " + label);
            if (!_autoTarget || Vector3.Distance(eye, _autoTarget.bounds.center) > (restoreCase && _autoAction != "push" ? 100 : 15))
                throw new InvalidOperationException("Auto: sin objetivo cercano; no se altera la geometría ni el alcance");
            _autoLimit = Time.realtimeSinceStartupAsDouble + (restoreCase && _autoAction != "push" ? 120 : 30); _autoShotAt = 0;
            Write(Capture(label));
        }
        private static bool AutoVisible(Collider target, Vector3 eye, Transform player)
        {
            var direction = target.bounds.center - eye;
            // El proxy Fusion no participa en PhysX (detectCollisions=false). Su bounds replicado
            // sirve para apuntar; los sólidos anteriores y el raycast autoritativo siguen decidiendo.
            if (!target.bounds.IntersectRay(new Ray(eye, direction.normalized), out float entry)) return false;
            return !UnityEngine.Physics.RaycastAll(eye, direction.normalized, direction.magnitude, ~0, QueryTriggerInteraction.Ignore)
                .Any(h => h.collider != target && !h.collider.transform.IsChildOf(player) && h.distance < entry - .02f);
        }
        private PlayerInputFrame AutoInput()
        {
            if (_scenario == "QBeam") return BeamInput();
            float yaw = _input ? _input.Orientation.x : 0, pitch = _input ? _input.Orientation.y : 0;
            // Q5b guarda antes de desbloquear Empuje. La entrada normal de arma base usa BaseShot
            // (sin disparar); None se traduce a Empuje en NetInputMapper y bloquearía igual el foco.
            var selection = _scenario == "Q5b" || _scenario == "Q6a" || _scenario == "Q4b" ? AbilityKind.BaseShot : AbilityKind.Push;
            // Reposo tras restaurar conserva el yaw del avatar canónico, incluso antes del primer input del nuevo proceso.
            if (_autoAction == null && (_scenario == "Q6a" || _scenario == "Q4b") && LocalTransform()) yaw = LocalTransform().eulerAngles.y;
            if (_autoAction == null) return new PlayerInputFrame(Vector2.zero, yaw, pitch, false, false, 0,
                selectedAbility: selection);
            // Durante una derrota el avatar/objetivo puede desaparecer antes de completar la restauración.
            if (_autoAction == "defeat" && (!LocalTransform() || !_autoTarget
                || (_scope != null && (!_scope.AdmissionOpen || _scope.WorldEpoch > _autoEpoch))))
                return new PlayerInputFrame(Vector2.zero, LocalTransform() ? LocalTransform().eulerAngles.y : yaw, pitch, false, false, 0, selectedAbility: selection);
            if (!_autoTarget || !LocalTransform()) throw new InvalidOperationException("Auto: objetivo/avatar perdido");
            var player = LocalTransform(); var eye = AutoEye(player); var direction = _autoTarget.bounds.center - eye;
            yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
            float distance = direction.magnitude;
            // Andar y mirar usan los mismos comandos que teclado/ratón. Los sólidos, rango, E y coste los valida la autoridad.
            float stop = _autoStation ? Mathf.Min(1.8f, _autoStation.Data.Range * .75f) : _autoAction == "part" ? 1.5f : _autoAction == "defeat" ? .6f : 3;
            bool near = distance <= stop;
            // Intentar también durante la aproximación: una baranda puede detener el andar antes
            // del stop de 3 m, aunque el objetivo siga visible y dentro del alcance real del arma.
            // El raycast autoritativo conserva alcance/coste/permisos; un intento rechazado no acredita efecto.
            bool fire = _autoAction == "push" && Time.realtimeSinceStartupAsDouble >= _autoShotAt;
            if (fire) { ++_autoSequence; _autoShotAt = Time.realtimeSinceStartupAsDouble + 1; }
            return new PlayerInputFrame(near ? Vector2.zero : Vector2.up, yaw, pitch, false, false, 0,
                abilityPressed: fire, abilitySequence: _autoSequence, selectedAbility: _autoAction == "push" ? AbilityKind.Push : selection,
                // La cápsula puede detenerse antes del umbral conservador ojo-centro, especialmente
                // en Fusion (origen vertical distinto de Offline). Mantener E durante la aproximación
                // deja que la estación real valide su rango, oclusión y duración; near solo frena el andar.
                interactHeld: _autoAction == "save" || _autoAction == "part");
        }
        public PlayerInputFrame Sample(in SimulationStep step)
        {
            try { return SampleInput(step); }
            catch (Exception error) { Fail(error); return default; }
        }
        private PlayerInputFrame SampleInput(in SimulationStep step)
        {
            if (_auto) return AutoInput();
            long inputTick = (long)step.Tick + _clockOffset; _lastClockTick = inputTick;
            bool held = !_released && _plan != null && (_arrivalAt == 0 ? _plan.Held(inputTick)
                : !_checked ? (_fresh ? _plan.Held(inputTick) : true) : _fresh && Time.realtimeSinceStartupAsDouble >= _freshAt);
            if (held && !_pressed)
            {
                _pressed = true; _firstInput = inputTick;
                var s = Capture("q3_press"); s.inputTick = _firstInput; Write(s);
            }
            return new PlayerInputFrame(Vector2.zero, _input ? _input.Orientation.x : 0, 0, false, false, 0, retryHeld: held);
        }
        private D058QaClosureSample Capture(string label)
        {
            var qa = CampaignQaCommandLine.Current; var scene = SceneManager.GetActiveScene();
            var s = new D058QaClosureSample { scenario = _scenario, role = Role, operatorRole = _operator, key = qa.ProgressKey, room = qa.Room, label = label,
                provenance = _auto ? "auto-script" : "guiado",
                utcTicks = DateTime.UtcNow.Ticks, frame = Time.frameCount, focused = Application.isFocused, process = _process,
                // El cliente no importa/escribe un guardado: declara el origen compartido del ensayo.
                // El validador cruza su partida con el host y exige allí la traza de importación real.
                synthetic = qa.SeedLevel != LevelId.None || (_auto && (_scenario == "Q6a" || _scenario == "Q4b" || _scenario == "QBeam")) || (_scenario == "T1Synthetic" && Role == "Client"),
                scene = scene.path, menu = scene.name == "Menu_Principal", notice = SessionLaunch.Notice ?? "", charged = _charged, movingBodies = _motion,
                bodyRecoveries = _recovered, retryCheckpoints = _checkpoints, baseShots = _shots, trapChanges = _traps,
                deadline = _plan?.Deadline ?? _deadline, inputTick = _firstInput, requestTick = _requestTick,
                sceneStartTime = _sceneStartTime,
                delta = _runner ? _runner.DeltaTime : Time.fixedDeltaTime };
            var all = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include).Where(b => b).ToArray();
            var behaviours = all.Where(b => b.isActiveAndEnabled).ToArray();
            s.runners = behaviours.OfType<NetworkRunner>().Count(r => r.IsRunning);
            s.offline = behaviours.OfType<OfflineSimulationDriver>().Count();
            s.gateways = behaviours.OfType<FusionSessionGateway>().Count();
            s.avatars = qa.Offline ? (s.offline > 0 ? 1 : 0) : NetPlayer.All.Count(p => p && p.Object && p.Object.IsValid);
            if (_scenario == "Q6b")
            {
                s.census = string.Join(";", all.GroupBy(b => b.GetType().FullName).OrderBy(g => g.Key).Select(g => g.Key + "=" + g.Count()));
                s.subscriptions = Subscriptions(all.Cast<object>().Concat(_scope == null ? Array.Empty<object>() : new object[] { _scope }));
            }
            s.pendingWrites = CampaignSaveQueue.HasPendingWrites;
            if (_scenario != "FPSb" && _scenario != "FPSc") ReadDurable(s, qa);
            if (_scope == null) return s;
            s.compatible = D058QaContract.ProfileReady(_scope.Profile);
            s.run = _scope.RunId; s.epoch = _scope.WorldEpoch; s.admission = _scope.AdmissionOpen;
            s.permissions = (int)_scope.Permissions.Granted;
            ApplySnapshot(s, _campaign);
            var energyConfig = EnergySceneConfig.FindFor(scene);
            if (energyConfig) { s.regenerationRate = energyConfig.Settings.Rate; s.regenerationCeiling = energyConfig.Settings.Ceiling; }
            var catalog = _driver ? _driver.Campaign?.Data : _netCampaign ? _netCampaign.Data : null;
            s.compatible &= catalog && D058QaContract.CatalogReady(catalog, catalog.name, catalog.NetworkContentVersion)
                && _campaign.IsValid && scene.path == D058QaContract.ScenePath(_campaign.Current.Id);
            WeaponInventorySnapshot inventory = null;
            Transform localTransform = null; SentinelController[] sentinels = Array.Empty<SentinelController>();
            CampaignSaveSession session = null;
            string energyWorld = "";
            if (qa.Offline && _driver && _driver.Saves && _driver.Saves.Session != null && _driver.Equipment != null
                && _driver.Life != null && _driver.Health != null && _driver.GetComponent<OfflineCamouflageAdapter>())
            {
                var d = _driver; session = d.Saves.Session;
                s.authority = true; s.authorityRules = d.Health != null && d.GetComponent<OfflineCamouflageAdapter>()?.Active == true;
                s.tick = (long)d.SimulationTick; s.simulationTime = d.SimulationTime; s.lives = session.Run.Lives; s.recovery = session.Run.Recovery.ToString();
                s.cause = d.Saves.RecoveryCause.ToString(); s.recoveryId = d.Saves.RecoveryId;
                s.saveRevision = session.ConfirmedRevision; s.station = session.ConfirmedStation; s.writeSucceeded = session.LastWriteSucceeded;
                var config = FindObjectsByType<OfflineTargetComposition>().FirstOrDefault(c => c.IsReady);
                localTransform = config ? config.Input.transform : null;
                var r = d.GetComponent<OfflineResourceAdapter>()?.Energy?.Resources ?? default;
                var world = d.GetComponent<OfflineResourceAdapter>()?.World;
                if (world != null) energyWorld = world.Snapshot.Broken + "/" + world.Snapshot.Collected;
                s.players = new[] { Actor(r.Player.Value, true, d.Life.State == PlayerLifeState.Active, d.Life.Generation,
                    d.Health.Snapshot.Health, r.Energy, d.GetComponent<OfflineCamouflageAdapter>().State.Status,
                    d.GetComponent<OfflineCamouflageAdapter>().State.Revision, localTransform) };
                s.players[0].retrySeconds = (float)d.Retry.HeldSeconds; s.players[0].checkpointSeconds = d.Retry.CheckpointSeconds; s.players[0].restartSeconds = d.Retry.RestartSeconds;
                s.players[0].damageCause = d.Health.Snapshot.Cause.ToString();
                s.players[0].playerRole = "Host"; s.players[0].regenerationAt = r.RegenerationAt;
                inventory = d.Equipment.Snapshot;
                s.bosses = d.GetComponent<OfflineProgressionAdapter>()?.Rules?.Progression.DefeatedMask ?? 0;
                s.flight = d.GetComponent<OfflineGrenadeAdapter>()?.Runtime?.GrenadeInFlight == true;
                sentinels = d.CaptureSentinels();
                // C1: sin un paso simulado, B7 aún no resolvió el camuflaje (OfflineCamouflageAdapter.Active).
                s.ready = d.IsCampaignReady && !d.Saves.BlocksGameplay && s.admission && d.SimulationTick > 0;
                s.anchor = session.RestoreDocument?.Station.StationId ?? 0;
            }
            else if (!qa.Offline && _runner && NetMissionState.Current && NetMissionState.Current.Object && NetMissionState.Current.Object.IsValid && NetMissionState.Current.Saves
                && NetMissionState.Current.Equipment && NetMissionState.Current.Resources && NetMissionState.Current.Grenades)
            {
                var m = NetMissionState.Current; var save = m.Saves; session = save.Session;
                energyWorld = m.Resources.BrokenMask + "/" + m.Resources.CollectedMask;
                s.authority = m.HasStateAuthority;
                s.authorityRules = m.ProfileCompatible && save.HasStateAuthority == _runner.IsServer
                    && save.HasLocalSaveSession == _runner.IsServer && (m.Equipment.Rules != null) == _runner.IsServer
                    && (m.Resources.Budget != null) == _runner.IsServer && (m.Grenades.Runtime != null) == _runner.IsServer;
                s.tick = _runner.Tick.Raw; s.simulationTime = _runner.SimulationTime; s.lives = save.TeamLives; s.recovery = save.Recovery.ToString();
                s.cause = save.RecoveryCause.ToString(); s.recoveryId = save.RecoveryId; s.anchor = ReadAnchor(save);
                s.saveRevision = save.ConfirmedRevision; s.station = save.StationId; s.writeSucceeded = save.WriteSucceeded;
                s.bosses = m.DefeatedBossMask; inventory = m.Equipment.Snapshot; s.flight = m.Grenades.FlightGeneration != 0;
                var peers = NetPlayer.All.Where(p => p && p.Object && p.Object.IsValid && p.Runner == _runner).OrderBy(p => p.Object.InputAuthority.PlayerId).ToArray();
                s.players = peers.Select(p =>
                {
                    var life = p.GetComponent<NetLife>(); var resources = p.GetComponent<NetPlayerResources>();
                    // El scope no reenvía todos los eventos personales remotos. Render sí actualiza
                    // Resources para cada avatar: observar esa foto permite acreditar el gasto remoto.
                    // Resource conserva una sola línea base por jugador, también para eventos locales.
                    if (resources.ResourceEpoch == _scope.WorldEpoch && resources.Resources.Generation != 0)
                        Resource(resources.Resources);
                    var c = p.GetComponents<MonoBehaviour>().OfType<ID058QaCamouflageDiagnostics>().SingleOrDefault();
                    if (c == null || !c.QaCamouflageReady || c.QaCamouflageHasRules != _runner.IsServer || c.QaCamouflageAuthority != _runner.IsServer
                        || c.QaCamouflageRun != s.run || c.QaCamouflageEpoch != s.epoch) s.authorityRules = false;
                    var actor = Actor((ulong)p.Object.InputAuthority.PlayerId, p.HasInputAuthority, !life.IsDowned, (ulong)life.LifeGeneration,
                        life.Health, resources.Energy, c?.QaCamouflageStatus ?? CamouflageStatus.Outside, c?.QaCamouflageRevision ?? 0, p.transform);
                    actor.retrySeconds = life.RetryHeldSeconds; actor.checkpointSeconds = life.CheckpointHold; actor.restartSeconds = life.RestartHold;
                    actor.damageCause = life.DamageCause.ToString(); return actor;
                }).ToArray();
                for (int i = 0; i < s.players.Length; ++i)
                { s.players[i].playerRole = i == 0 ? "Host" : "Companion"; s.players[i].regenerationAt = peers[i].GetComponent<NetPlayerResources>().RegenerationAt; }
                var subject = peers.FirstOrDefault(p => (_operator == Role) == p.HasInputAuthority);
                localTransform = subject ? subject.transform : null;
                s.subject = subject ? subject.Object.InputAuthority.PlayerId : 0;
                s.baseShots = subject ? (int)subject.GetComponent<NetAbilities>().BaseShotVersion : 0;
                sentinels = NetSentinel.All.Where(c => c && c.GetComponent<NetSentinel>().Runner == _runner).ToArray();
                s.ready = save.RestoreReady && !save.BlocksGameplay && s.admission && peers.All(p => p.CampaignReady);
                s.admission = s.admission && _runner.SessionInfo.IsOpen;
            }
            if (session?.Latest != null)
            { s.reserveHost = session.Latest.Station.EnergyFor(CampaignPlayerRole.Host); s.reserveCompanion = session.Latest.Station.EnergyFor(CampaignPlayerRole.Companion); }
            foreach (var actor in s.players) if (actor.retrySeconds > 0) _retryEvidence[actor.id] = actor;
            if (inventory != null)
            {
                s.parts = inventory.Parts.Select(p => new D058QaPart { id = p.Id, generation = p.Generation, bank = p.LocationId, state = (int)p.State }).ToArray();
                s.weapons = (int)inventory.Weapons; s.grenade = inventory.GrenadePrepared;
                s.inventory = string.Join(";", s.parts.Select(p => p.id + "/" + p.generation + "/" + p.state + "/" + p.bank))
                    + "|" + s.weapons + "|" + s.grenade + "|" + inventory.GrenadeAbility + "|" + inventory.GrenadeGeneration;
            }
            s.actorCount = sentinels.Length;
            var saveConfig = CampaignSaveSceneConfig.FindFor(scene);
            s.logical = s.bosses + "|" + energyWorld + "|" + (saveConfig ? string.Join(",", saveConfig.CaptureObjectives()) + "|"
                + string.Join(";", saveConfig.CaptureMechanisms().OrderBy(m => m.Id).Select(m => m.Id + "/" + m.StateId + "/" + m.ItemId + "/" + m.Polarity + "/" + m.PoseId)) : "")
                + "|" + string.Join(";", sentinels.OrderBy(c => c.Id.Value).Select(c => c.Id.Value + "/" + (_runner ? (bool)c.GetComponent<NetSentinel>().Neutralized : c.State == SentinelState.Neutralized)));
            s.canonical = saveConfig && s.anchor != 0 && s.players.Length > 0 && Canonical(saveConfig, s);
            if (localTransform)
            {
                if (qa.Offline) s.subject = s.players.Single().id;
                var camouflage = CamouflageSceneConfig.ResolveFor(scene, _scope.Profile);
                s.inCamouflageVolume = camouflage && camouflage.Contains(localTransform.position);
                s.pursuers = string.Join(";", sentinels.Where(c => c.State == SentinelState.Chase && TargetIs(c, localTransform)).OrderBy(c => c.Id.Value).Select(c => c.Id.Value));
                s.chasingLocal = s.pursuers.Length > 0;
                // CanCatchTarget conserva distancia/altura/oclusión del sensor real; la caída de salud acredita captura efectiva.
                var capsule = qa.Offline ? localTransform.GetComponent<CharacterController>() : null;
                Vector3 center = capsule ? capsule.transform.TransformPoint(capsule.center) : localTransform.position;
                s.canCatchLocal = sentinels.Any(c => c.CanCatchTarget(localTransform, center));
            }
            ObserveBodies(s, behaviours);
            foreach (var actor in s.players) actor.charged = Charges((ulong)actor.id);
            s.charged = _charged; // Incluir las fotos personales observadas durante esta captura.
            if (s.canonical && s.authority) s.canonical = CanonicalBodies(saveConfig, s.anchor, behaviours);
            if (_scenario == "QBeam" && s.ready) CaptureBeam(s);
            return s;
        }
        private static void ApplySnapshot(D058QaClosureSample s, CampaignSnapshot snapshot)
        {
            s.phase = snapshot.State.ToString(); s.level = snapshot.Current.Id.ToString(); s.target = snapshot.Target.Id.ToString();
            s.operation = snapshot.OperationId; s.campaignEpoch = snapshot.Epoch; s.canRestart = snapshot.CanRestart;
        }
        private static ulong ReadAnchor(NetSaveAdapter save) => save.HasStateAuthority ? Field<ulong>(save, "_restoredAnchor") : save.RecoveryStationId;
        private static bool TargetIs(SentinelController sentinel, Transform local)
        {
            var targets = Field<Transform[]>(sentinel, "_targets"); int index = sentinel.TargetIndex;
            return targets != null && index >= 0 && index < targets.Length && targets[index] == local;
        }
        private static D058QaActor Actor(ulong id, bool local, bool active, ulong generation, float health, float energy,
            CamouflageStatus camouflage, ulong revision, Transform pose)
        {
            Vector3 p = pose ? pose.position : Vector3.zero;
            Quaternion q = pose ? pose.rotation : Quaternion.identity;
            return new D058QaActor { id = (int)id, local = local, active = active, generation = generation,
                health = health, energy = energy, camouflage = (int)camouflage, camouflageRevision = revision, x = p.x, y = p.y, z = p.z,
                qx = q.x, qy = q.y, qz = q.z, qw = q.w };
        }
        private static bool Canonical(CampaignSaveSceneConfig config, D058QaClosureSample s)
        {
            Pose[] poses;
            try { poses = config.CapturePlayerPoses(s.anchor); } catch (ArgumentException) { return false; }
            return s.players.All(p => poses.Any(a => PoseMatches(new Pose(s.role == "Offline" ? a.position : NetSpawnSelection.AvatarPosition(a), a.rotation),
                    new Pose(new Vector3(p.x, p.y, p.z), new Quaternion(p.qx, p.qy, p.qz, p.qw)), .8f)))
                && s.players.SelectMany((p, i) => s.players.Skip(i + 1).Select(q =>
                    Vector3.Distance(new Vector3(p.x, p.y, p.z), new Vector3(q.x, q.y, q.z)) > .6f)).All(v => v);
        }
        private static bool PoseMatches(Pose expected, Pose actual, float distance)
            => Vector3.Distance(expected.position, actual.position) < distance && Quaternion.Angle(expected.rotation, actual.rotation) < 5f;
        private static bool CanonicalBodies(CampaignSaveSceneConfig config, ulong anchor, MonoBehaviour[] behaviours)
        {
            var bodies = behaviours.OfType<ManipulableBody>().Where(b => b.gameObject.scene == config.gameObject.scene && !b.GetComponent<SentinelController>()).ToArray();
            var captured = new Dictionary<ManipulableBody, Pose>();
            foreach (var state in config.CaptureMechanisms())
            {
                if (!TryMechanismPose(config, anchor, state, out var body, out var pose) || !bodies.Contains(body) || captured.ContainsKey(body)) return false;
                captured.Add(body, pose);
            }
            return bodies.All(body =>
            {
                if (!captured.TryGetValue(body, out var expected))
                {
                    var recovery = Field<object>(body, "_recovery"); if (recovery == null) return false;
                    expected = new Pose(Field<Vector3>(recovery, "_position"), Field<Quaternion>(recovery, "_rotation"));
                }
                return PoseMatches(expected, new Pose(body.transform.position, body.transform.rotation), .5f);
            });
        }
        private static bool TryMechanismPose(CampaignSaveSceneConfig config, ulong anchor, CampaignMechanismState state, out ManipulableBody body, out Pose pose)
        {
            body = null; pose = default;
            var station = config.Stations.SingleOrDefault(s => s.Data.StationId == anchor);
            if (!station || !station.Data.RestoreProfile) return false;
            var matches = station.Data.RestoreProfile.MechanismPoses.Where(p => p.Id == state.Id && p.Pose == state.PoseId && p.State == state.StateId
                && p.Polarity == state.Polarity && (p.Item == state.ItemId || p.AlternativeItems.Contains(state.ItemId))).ToArray();
            var bindings = Field<MonoBehaviour[]>(config, "_mechanisms").OfType<MagnetismSaveBinding>().Where(b => b.PersistentMechanismId == state.Id).ToArray();
            if (matches.Length != 1 || bindings.Length != 1 || !bindings[0].MatchesPose(state.PoseId, matches[0].Position, matches[0].Euler)) return false;
            // ItemId es de contenido. ManipulableBody.Id se asigna por registro y puede ser distinto.
            // Reutilizar el resolvedor de la composición identifica tanto la plantilla Offline como el clon Fusion.
            var items = Field<MagnetismSaveBinding.Item[]>(bindings[0], "_items").Where(i => i.Id == state.ItemId).ToArray();
            var resolve = Field<Func<MagnetismBody, MagnetismBody>>(bindings[0], "_resolve");
            var live = items.Length == 1 ? resolve?.Invoke(items[0].Template) : null;
            if (!live) return false;
            body = live.GetComponent<ManipulableBody>(); pose = new Pose(matches[0].Position, Quaternion.Euler(matches[0].Euler));
            return body;
        }
        private void ObserveBodies(D058QaClosureSample s, MonoBehaviour[] behaviours)
        {
            var bodies = behaviours.OfType<ManipulableBody>().Where(b => !b.GetComponent<SentinelController>()).OrderBy(b => b.Id.Value).ToArray();
            var rows = new List<string>();
            foreach (var body in bodies)
            {
                var p = body.transform.position;
                if (_positions.TryGetValue(body, out var last) && Vector3.Distance(last, p) > .01f) ++_motion;
                _positions[body] = p;
                rows.Add(body.Id.Value + ":" + p.x.ToString("F2", CultureInfo.InvariantCulture) + "/" + p.y.ToString("F2", CultureInfo.InvariantCulture) + "/" + p.z.ToString("F2", CultureInfo.InvariantCulture));
            }
            s.world = string.Join(";", rows); s.movingBodies = _motion;
            string traps = string.Join(";", behaviours.OfType<EnvironmentalTrap>().OrderBy(t => t.Id.Value).Select(t => t.Id.Value + "/" + t.Armed + "/" + t.ActionTargetGeneration));
            if (_trapState != null && traps != _trapState) ++_traps;
            _trapState = traps; s.trapChanges = _traps;
        }
        private static string Subscriptions(IEnumerable<object> objects)
        {
            return string.Join(";", objects.GroupBy(o => o.GetType()).OrderBy(g => g.Key.FullName).Select(g => g.Key.Name + "=" + g.Sum(o =>
                o.GetType().GetFields(Fields).Where(f => typeof(Delegate).IsAssignableFrom(f.FieldType))
                    .Sum(f => (f.GetValue(o) as Delegate)?.GetInvocationList().Length ?? 0))));
        }
        private static string Digest(byte[] bytes)
        { using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", ""); }
        private static void ReadDurable(D058QaClosureSample s, CampaignQaCommandLine qa)
        {
            if (s.pendingWrites) return;
            // Mismo algoritmo público de CampaignSaveFiles; únicamente los dos slots QA de ESTE rol.
            // La lectura comparte Delete: observar nunca debe bloquear el rename atómico del escritor.
            string prefix = qa.SavePrefix, key = "fracture:" + prefix;
            string folder;
            using (var sha = SHA256.Create()) folder = "D058-" + BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(key)), 0, 16).Replace("-", "");
            string directory = Path.Combine(Application.persistentDataPath, "CampaignSaves", folder);
            var hashes = new List<string>(); CampaignSaveDocument latest = null;
            for (int i = 0; i < 2; ++i)
            {
                byte[] bytes = ReadSlot(Path.Combine(directory, prefix + i + ".bin")); hashes.Add(bytes == null ? "missing" : Digest(bytes));
                if (CampaignSaveCodec.Decode(bytes, out var doc) == CampaignSaveReadStatus.Valid && (latest == null || doc.Revision > latest.Revision)) latest = doc;
            }
            s.durable = string.Join("/", hashes);
            if (latest != null) { s.durableRevision = latest.Revision; s.durableStation = latest.Station.StationId; s.durableLevel = latest.Station.Level.ToString(); }
        }
        private static byte[] ReadSlot(string path)
        {
            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    int length = (int)Math.Min(stream.Length, CampaignSaveCodec.MaxRecordBytes + 1L);
                    var bytes = new byte[length]; int offset = 0;
                    while (offset < length)
                    { int count = stream.Read(bytes, offset, length - offset); if (count == 0) throw new EndOfStreamException(); offset += count; }
                    return bytes;
                }
            }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
        }
        private static void Write(D058QaClosureSample sample) => Debug.Log("[QA-D058-Closure] " + JsonUtility.ToJson(sample));
        private void FinishFps()
        {
            _measuring = false; Write(Capture("windowEnd"));
            var sorted = _frames.OrderBy(f => f).ToArray(); double duration = _frames.Sum(f => (double)f);
            var result = new FpsResult { role = Role, scene = _fpsScene, frames = sorted.Length, seconds = duration,
                mean = duration > 0 ? sorted.Length / duration : 0, p95ms = sorted.Length == 0 ? 0 : sorted[(int)Math.Ceiling(sorted.Length * .95) - 1] * 1000,
                worstMs = sorted.Length == 0 ? 0 : sorted.Last() * 1000, valid = !_focusLost && duration >= 60 };
            string path = Path.Combine(Path.GetDirectoryName(_control), "d058-fps-" + Role.ToLowerInvariant());
            File.WriteAllText(path + ".json", JsonUtility.ToJson(result));
            File.WriteAllLines(path + ".csv", new[] { "frame,delta_s" }.Concat(_frames.Select((f, i) => i + "," + f.ToString("R", CultureInfo.InvariantCulture))));
        }
        private void Unbind() { foreach (var action in _unsub) action(); _unsub.Clear(); }
        private void RestoreInput()
        {
            if (_input && ReferenceEquals(_input.ScriptedInput, this)) _input.ScriptedInput = _previous;
            _input = null; _previous = null;
        }
        private void OnDisable() => Cleanup();
        private void OnDestroy() => Cleanup();
        private void Cleanup()
        {
            _autoAction = null; _autoTarget = null; _autoStation = null; _autoSentinel = null;
            _released = true; _armed = _measuring = false; RestoreInput();
            Unbind(); Application.logMessageReceived -= Log;
            SceneManager.sceneLoaded -= SceneLoaded;
            if (_saveObserver) _saveObserver.RecoveryChanged -= RecoveryChanged;
            if (_offlineSaveObserver) _offlineSaveObserver.RecoveryChanged -= RecoveryChanged;
            if (_observedFlow != null) _observedFlow.SnapshotChanged -= FlowChanged;
            _observedFlow = null; _saveObserver = null; _offlineSaveObserver = null;
            _scope = null; _netCampaign = null; _offlineCampaign = null;
            _resources.Clear(); _positions.Clear(); _retryEvidence.Clear();
        }
    }
}
