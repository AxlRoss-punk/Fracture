using System;
using System.IO;
using System.Linq;
using Fracture.Contracts;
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
    public sealed class CampaignQaRuntime : MonoBehaviour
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
            public int id, tick, runners, gateways, rawGateways, avatars, avatarObjects, missions, worlds, offline, closing, inactive;
            public bool menu, notice, ready, first, second, completed, loadingActive, transitioning;
            public bool n2Available;
            public string progress;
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
            _instance.Emit("capabilities", "q456-v2");
            _instance.Emit("q1_capabilities", "q1-v1;scenes=" + string.Join(",", Enumerable.Range(0,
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
            if (Time.realtimeSinceStartupAsDouble < _nextPoll) return;
            _nextPoll = Time.realtimeSinceStartupAsDouble + .1;
            try
            {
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
            if (name == "scene_start") _control.SceneStarted(_sawCountdown);
            if (name == "scene_start") _sceneLoading = true;
            if (name == "scene_done") { _control.SceneDone(); _sceneDoneFrame = Time.frameCount; _sceneLoading = false; }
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
                _busy = true;
                if (command == "menu")
                {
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

        private Evidence Capture(string name, string detail)
        {
            var mission = NetMissionState.Current;
            var world = NetMissionWorld.Instance;
            var players = NetPlayer.All.Where(p => p && p.Object && p.Object.IsValid).ToArray();
            var evidence = new Evidence {
                eventName = name, detail = detail, command = _command, id = _control.LastId,
                phase = Phase, level = _trace.level, ready = _trace.ready, scene = SceneManager.GetActiveScene().name,
                runner = _runner ? _runner.GetEntityId().ToString() : null,
                runners = FindObjectsByType<NetworkRunner>(FindObjectsInactive.Include).Length,
                gateways = GatewayCensus(out int rawGateways), rawGateways = rawGateways,
                avatars = players.Length,
                avatarObjects = FindObjectsByType<NetPlayer>(FindObjectsInactive.Include).Length,
                missions = FindObjectsByType<NetMissionState>(FindObjectsInactive.Include).Length,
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
            if (_gateway) _gateway.SessionStateChanged -= SessionChanged;
            if (_runner && _callbacks != null) _runner.RemoveCallbacks(_callbacks);
            if (_instance == this) _instance = null;
        }
    }
}
