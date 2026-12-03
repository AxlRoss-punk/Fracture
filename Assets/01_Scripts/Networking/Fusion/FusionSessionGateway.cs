using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fusion;
using Fusion.Sockets;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Adaptador de ISessionGateway sobre Photon Fusion 2 (Host Mode, 2 plazas, F3-02/F3-03).
    /// Solo gestiona sesión: crear, unirse, salir y reportar jugadores. No sincroniza gameplay.
    /// Cada sesión usa un GameObject propio para el NetworkRunner: Shutdown lo destruye y este
    /// componente debe sobrevivir. El cierre es único e idempotente (Close).
    /// El App ID vive en PhotonAppSettings (fuera del repositorio).
    /// </summary>
    public sealed class FusionSessionGateway : MonoBehaviour, ISessionGateway, INetworkRunnerCallbacks
    {
        public static FusionSessionGateway Active { get; private set; }
        public FusionCampaignAdapter Campaign { get; private set; }
        private Guid _owner;
        private bool _persistent, _sceneReady, _sceneRetired;
        private FusionSessionGateway _sceneBinding;
        private byte[] _connectionToken;
        private CampaignFeatureProfile _featureProfile = CampaignFeatureProfile.Legacy;
        private string _featureRejection;
        private bool _hasBoundScene;
        private UnityEngine.SceneManagement.Scene _retiredScene;
        private readonly HashSet<PlayerRef> _campaignMembers = new HashSet<PlayerRef>();
        public NetPlayer LocalAvatar => _players != null ? _players.LocalAvatar : null;
        public bool HasLocalAvatar => LocalAvatar != null;
        public bool WorldReady => _players != null && _players.WorldReady;

        private void Awake()
        {
            Campaign = GetComponent<FusionCampaignAdapter>();
            // La copia del destino solo aporta referencias de escena; nunca arranca otro runner.
            if (Active != null && Active != this)
            {
                enabled = false;
                // El descriptor del destino no emite audio ni atiende F10 antes de ser consumido.
                var menu = GetComponent<SessionDebugMenu>(); if (menu != null) menu.enabled = false;
                var latency = GetComponent<NetLatencyReport>(); if (latency != null) latency.enabled = false;
                var audio = GetComponent<NetFeedbackAudio>(); if (audio != null) audio.enabled = false;
            }
        }
        [Tooltip("Avatar de red por jugador (F3-04). Vacío = solo sesión, sin avatares.")]
        [SerializeField] private NetworkObject _playerPrefab;
        [Tooltip("Caja manipulable de red (F3-05); el host crea una por posición.")]
        [SerializeField] private NetworkObject _boxPrefab;
        [SerializeField] private Vector3[] _boxPositions = { new Vector3(1.5f, 0.5f, 4f), new Vector3(-1.5f, 0.5f, 4f), new Vector3(4f, 0.5f, 2f) };
        [Tooltip("Centinela de red (F3-06); lo crea el host.")]
        [SerializeField] private NetworkObject _sentinelPrefab;
        [SerializeField] private Vector3 _sentinelPosition = new Vector3(0f, 0f, 9f);
        [Tooltip("Estado de misión replicado (F3-06b); lo crea el host.")]
        [SerializeField] private NetworkObject _missionStatePrefab;
        [SerializeField] private Vector3 _spawnOrigin = new Vector3(0f, 0.5f, 0f);
        [Tooltip("Diseño compartido del laboratorio. Vacío conserva el banco Sala_Prueba_Red.")]
        [SerializeField] private NetWorldLayout _layout;
        [SerializeField] private PlayerInputReader _input;
        [Tooltip("Mundo de viento opcional; un único NetworkObject con NetWindWorld, solo lo crea el host.")]
        [SerializeField] private NetworkObject _windWorldPrefab;
        private NetworkObject _windWorldObject;
        private bool _windSpawnFailed;

        private GameObject _runnerObject;
        private NetworkRunner _runner;
        private Task _closeTask;
        private int _operation;
        private PlayerSyncCallbacks _players;
        private bool _autoMagNewSession;
        private SessionSnapshot _current = new SessionSnapshot(SessionState.Inactive, SessionRole.None, string.Empty, 0);

        public SessionSnapshot Current => _current;
        /// <summary>Runner activo (solo lectura para mediciones y diagnósticos).</summary>
        public NetworkRunner Runner => _runner;
        public event Action<SessionSnapshot> SessionStateChanged;

        public void RequestHost(in SessionRequest request) => Begin(request, SessionRole.Host);
        public void RequestJoin(in SessionRequest request) => Begin(request, SessionRole.Client);

        private async void Begin(SessionRequest request, SessionRole role)
        {
            if (!request.IsValid || _current.State != SessionState.Inactive || _runner != null || _closeTask != null) return;
            if (Active != null && Active != this) return;
            if (!CampaignFeatureSceneConfig.TryResolve(gameObject.scene, out _, out _featureProfile, out string featureDiagnostic))
            {
                SessionLaunch.SetNotice(featureDiagnostic);
                Debug.LogError("[Campaña] " + featureDiagnostic, this);
                GetComponent<SessionDebugMenu>()?.ReturnToMenu(); return;
            }
            _featureRejection = null;
            NetWorldLayout physicsLayout = NetPhysicsWorld.Instance != null ? NetPhysicsWorld.Instance.Layout : null;
            if (_layout != physicsLayout || (_layout != null && !_layout.IsComplete))
            {
                Debug.LogError("[Red] La disposición debe estar completa y ser la misma en el gateway y NetPhysicsWorld.", this);
                if (CampaignLaunch.Pending.IsValid)
                {
                    SessionLaunch.SetNotice("Configuración del mundo cooperativo incompleta. Has vuelto al menú.");
                    GetComponent<SessionDebugMenu>()?.ReturnToMenu();
                }
                return;
            }
            int operation = ++_operation;
            _owner = Guid.NewGuid();
            if (!NetworkSessionContext.TryAcquire(_owner)) return;
            Active = this;
            _sceneBinding = this; _sceneReady = false; _sceneRetired = false; _hasBoundScene = false;
            _campaignMembers.Clear();

            // Se prepara antes de notificar: un suscriptor puede cancelar desde el propio evento.
            _runnerObject = new GameObject("FusionRunner_" + role);
            NetworkRunner runner = _runnerObject.AddComponent<NetworkRunner>();
            _runner = runner;
            Campaign = GetComponent<FusionCampaignAdapter>();
            if ((CampaignLaunch.Pending.IsValid && Campaign == null)
                || (Campaign != null && !Campaign.Begin(this, runner, role)))
            {
                Publish(SessionState.Creating, role, request.SessionName, 0);
                SessionLaunch.SetNotice("Configuración de campaña cooperativa incompleta.");
                await Close(SessionEndReason.IncompatibleVersion);
                return;
            }
            bool campaign = Campaign != null && Campaign.IsActive;
            try
            {
                _connectionToken = CampaignConnectionToken.CreateWithProfile(Campaign != null ? Campaign.Data : null,
                    FusionCampaignAdapter.SceneIndex, campaign, _featureProfile);
            }
            catch (Exception)
            {
                Publish(SessionState.Creating, role, request.SessionName, 0);
                await Close(SessionEndReason.IncompatibleVersion);
                return;
            }
            if (campaign)
            {
                // Este GameObject debe contener únicamente gateway, adaptador, menú y diagnósticos de sesión.
                transform.SetParent(null, true);
                DontDestroyOnLoad(gameObject);
                DontDestroyOnLoad(_runnerObject);
                _persistent = true;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-fracture-report") >= 0)
                _runnerObject.AddComponent<NetWorldReport>().Initialize(runner);
            runner.ProvideInput = true;
            runner.AddCallbacks(this);
            if (_playerPrefab != null && !campaign)
            {
                _players = new PlayerSyncCallbacks(_playerPrefab, _spawnOrigin, _boxPrefab, _boxPositions,
                    _sentinelPrefab, _sentinelPosition, _missionStatePrefab, _layout, _input, enableAutoMag: !_autoMagNewSession);
                runner.AddCallbacks(_players);
            }
            var args = new StartGameArgs
            {
                GameMode = role == SessionRole.Host ? GameMode.Host : GameMode.Client,
                SessionName = request.SessionName,
                PlayerCount = SessionSnapshot.MaximumPlayers,
                SceneManager = _runnerObject.AddComponent<NetworkSceneManagerDefault>(),
                ConnectionToken = _connectionToken
            };
            // Solo QA (-fracture-region <código>): host y cliente lanzados por separado podían elegir regiones distintas
            // por ping («cae»/«sa»), y el cliente recibía GameNotFound. Copia de los ajustes globales con región fija;
            // sin el argumento, el comportamiento no cambia y el asset (App ID) no se toca (Claude, 23-nov).
            if (TryQaRegion(out string qaRegion))
            {
                var settings = new Fusion.Photon.Realtime.FusionAppSettings();
                Fusion.Photon.Realtime.PhotonAppSettings.Global.AppSettings.CopyTo(settings);
                settings.FixedRegion = qaRegion;
                args.CustomPhotonAppSettings = settings;
            }
            if (campaign)
            {
                ((NetworkSceneManagerDefault)args.SceneManager).IsSceneTakeOverEnabled = true;
                if (role == SessionRole.Host)
                {
                    int index = FusionCampaignAdapter.SceneIndex(Campaign.Data.GetLevel(Campaign.Data.IndexOf(Campaign.SceneLevel)));
                    if (index < 0)
                    {
                        Publish(SessionState.Creating, role, request.SessionName, 0);
                        await Close(SessionEndReason.IncompatibleVersion);
                        return;
                    }
                    args.Scene = SceneRef.FromIndex(index);
                }
            }

            Publish(role == SessionRole.Host ? SessionState.Creating : SessionState.Joining, role, request.SessionName, 0);
            if (operation != _operation) return; // cancelada desde el evento

            StartGameResult result;
            try { result = await runner.StartGame(args); }
            catch (Exception exception)
            {
                Debug.LogWarning("Fusion StartGame falló: " + exception.Message);
                if (operation == _operation) await Close(SessionEndReason.ConnectionLost);
                return;
            }
            if (operation != _operation) return; // cerrada mientras conectaba; Close ya publicó

            if (!result.Ok)
            {
                RememberRefusal(result.ShutdownReason);
                await Close(Map(result.ShutdownReason));
                return;
            }
            Publish(SessionState.Playing, role, request.SessionName, CountPlayers());
        }

        public Task RequestLeaveAsync() => RequestLeaveInternal();
        public async void RequestLeave() => await RequestLeaveInternal();

        // F3-08b: si todas las poses estaban ocupadas, esperar a una libre sin inventar otra aparición.
        private void Update()
        {
            if (_featureRejection != null)
            {
                string diagnostic = _featureRejection; _featureRejection = null;
                SessionLaunch.SetNotice(diagnostic);
                if (Campaign != null && Campaign.IsActive) Campaign.Fail(diagnostic);
                else RequestLeave();
                return;
            }
            if (Campaign != null && Campaign.IsActive && _runner != null && _runner.IsRunning)
            {
                if (_sceneReady && _players == null) BindLoadedScene();
                Campaign.Pump();
                if (_runner != null && _runner.IsServer) RefreshAdmission();
            }
            EnsureWindWorld();
            _players?.RefreshLocalInput();
            if (_runner != null && _runner.IsRunning && _runner.IsServer) _players?.TrySpawnPending(_runner);
            if (_current.State == SessionState.Playing && _players != null && _players.TakeAutoMagSessionAction(out bool newSession))
                RunAutoMagSessionAction(newSession);
        }
        internal void RejectFeatureProfile(string diagnostic)
        {
            _featureRejection = diagnostic;
            if (_runner != null && _runner.IsServer && _runner.SessionInfo.IsValid) _runner.SessionInfo.IsOpen = false;
        }

        private void EnsureWindWorld()
        {
            if (_runner == null || !_runner.IsRunning || !_runner.IsServer || _sceneRetired || _windSpawnFailed
                || (_windWorldObject && _windWorldObject.IsValid) || NetWindWorld.ExistsForRunner(_runner)) return;
            if (Campaign != null && Campaign.IsActive && _players == null) return;
            var physics = NetPhysicsWorld.Instance;
            if (!physics || !Fracture.Physics.WindSceneConfig.FindFor(physics.gameObject.scene)) return;
            if (!_windWorldPrefab || !_windWorldPrefab.GetComponent<NetWindWorld>())
            { _windSpawnFailed = true; Debug.LogError("[Viento] Falta el prefab NetWindWorld en el gateway.", this); return; }
            try { _windWorldObject = _runner.Spawn(_windWorldPrefab, Vector3.zero, Quaternion.identity); }
            catch (Exception exception)
            { _windSpawnFailed = true; Debug.LogError("[Viento] No se pudo crear el mundo: " + exception.Message, this); }
        }

        private async void RunAutoMagSessionAction(bool newSession)
        {
            NetworkRunner previous = _runner;
            // Sala nueva también en Photon: no depender del plazo de liberación del nombre anterior.
            string name = _current.SessionName;
            var request = new SessionRequest((name.Length > 34 ? name.Substring(0, 34) : name) + "-mag2");
            NetMagnetismWorld.ForRunner(previous)?.ReportQaSnapshot(newSession ? "antes_sesion_nueva" : "antes_salida_local");
            Debug.Log("[Magnetismo] QA_SESSION " + (newSession ? "nueva_solicitada" : "salida_solicitada"));
            // Marcar antes de cerrar: el segundo runner no reinterpreta automag ni vuelve a prepararlo.
            if (newSession) _autoMagNewSession = true;
            await RequestLeaveAsync();
            await Awaitable.NextFrameAsync(); // Destroy del runner anterior debe concluir antes de recrear.
            if (this == null) return;
            int bodies = 0, worlds = NetMagnetismWorld.CountForRunner(previous);
            foreach (var body in NetMagnetismBody.All) if (body && body.Runner == previous) ++bodies;
            Debug.Log("[Magnetismo] QA_SESSION cerrada mundos_anteriores=" + worlds + " cuerpos_anteriores=" + bodies);
            if (!newSession || _current.State != SessionState.Inactive) return;
            Debug.Log("[Magnetismo] QA_SESSION nueva_inicio automag_desactivado");
            RequestHost(request);
        }

        private Task RequestLeaveInternal()
        {
            if (_current.State == SessionState.Inactive || _current.State == SessionState.Closing)
                return _closeTask ?? Task.CompletedTask;
            return Close(SessionEndReason.Cancelled);
        }

        /// <summary>Cierre único: invalida la operación, publica Closing, apaga el runner y publica Inactive.</summary>
        private Task Close(SessionEndReason reason)
        {
            if (_closeTask != null) return _closeTask;
            if (_current.State == SessionState.Inactive) return Task.CompletedTask;
            // F3-08d: reservar antes de notificar o ejecutar Shutdown (ambos pueden completar/reentrar sin await).
            var completion = new TaskCompletionSource<bool>();
            _closeTask = completion.Task;
            ++_operation;
            Publish(SessionState.Closing, _current.Role, _current.SessionName, 0, reason);
            _ = CloseAsync(reason, completion);
            return completion.Task;
        }

        private async Task CloseAsync(SessionEndReason reason, TaskCompletionSource<bool> completion)
        {
            NetworkRunner runner = _runner;
            GameObject runnerObject = _runnerObject;
            PlayerSyncCallbacks players = _players;
            NetWindWorld.CloseForRunner(runner);
            _windWorldObject = null; _windSpawnFailed = false;
            Campaign?.End();
            _runner = null;
            _runnerObject = null;
            _players = null;
            try
            {
                if (runner != null) await runner.Shutdown();
            }
            catch (Exception exception) { Debug.LogWarning("Shutdown: " + exception.Message); }
            players?.Dispose(); // también si Fusion no alcanzó OnShutdown al cancelar StartGame
            _campaignMembers.Clear();
            if (runner != null)
            {
                runner.RemoveCallbacks(this);
                if (players != null) runner.RemoveCallbacks(players);
            }
            if (runnerObject != null) Destroy(runnerObject);
            NetworkSessionContext.Release(_owner);
            if (Active == this) Active = null;
            _closeTask = null;
            Publish(SessionState.Inactive, SessionRole.None, string.Empty, 0, reason);
            completion.TrySetResult(true);
        }

        private int CountPlayers()
        {
            int count = 0;
            if (_runner != null) foreach (PlayerRef _ in _runner.ActivePlayers) count++;
            return Mathf.Clamp(count, 1, SessionSnapshot.MaximumPlayers);
        }

        private void Publish(SessionState state, SessionRole role, string name, int players,
            SessionEndReason reason = SessionEndReason.None)
        {
            var snapshot = new SessionSnapshot(state, role, name, players, reason);
            if (state != SessionState.Closing && state != SessionState.Inactive && snapshot == _current) return;
            _current = snapshot;
            SessionStateChanged?.Invoke(snapshot);
        }

        private static SessionEndReason Map(ShutdownReason reason)
        {
            switch (reason)
            {
                case ShutdownReason.GameIsFull: return SessionEndReason.RoomFull;
                case ShutdownReason.GameNotFound: return SessionEndReason.SessionNotFound;
                case ShutdownReason.IncompatibleConfiguration: return SessionEndReason.IncompatibleVersion;
                default: return SessionEndReason.ConnectionLost;
            }
        }
        private static void RememberRefusal(ShutdownReason reason)
        {
            // Fusion no devuelve la causa particular de ConnectRequest.Refuse: puede ser firma o admisión.
            if (reason == ShutdownReason.ConnectionRefused && string.IsNullOrEmpty(SessionLaunch.Notice))
                SessionLaunch.SetNotice("El anfitrión rechazó la conexión. Comprueba que ambos usan la misma versión y perfil y que la sala admite jugadores.");
        }

        private void OnDestroy()
        {
            // Salvaguarda; el flujo normal aguarda RequestLeaveAsync antes de descargar la escena.
            _ = Close(SessionEndReason.Cancelled);
            NetworkSessionContext.Release(_owner);
            if (Active == this) Active = null;
        }

        internal void CloseAdmission()
        { if (_runner != null && _runner.SessionInfo.IsValid) _runner.SessionInfo.IsOpen = false; }
        internal void RefreshAdmission()
        {
            if (_runner == null || !_runner.IsServer || !_runner.SessionInfo.IsValid) return;
            var mission = NetMissionWorld.Instance;
            bool open = (Campaign == null || Campaign.CanAcceptPlayers) && WorldReady
                && mission != null && mission.CanAcceptPlayers;
            if (_runner.SessionInfo.IsOpen != open) _runner.SessionInfo.IsOpen = open;
        }
        internal void RetireScene()
        {
            if (_sceneRetired) return;
            _sceneRetired = true; _sceneReady = false;
            _retiredScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            Campaign?.SceneLoadStarted();
            NetWindWorld.CloseForRunner(_runner);
            if (_runner != null && _runner.IsServer && _windWorldObject && _windWorldObject.IsValid)
                _runner.Despawn(_windWorldObject);
            _windWorldObject = null; _windSpawnFailed = false;
            if (_players != null)
            {
                _runner.RemoveCallbacks(_players);
                _players.RetireWorld(_runner);
                _players.Dispose(); _players = null;
            }
        }
        private void BindLoadedScene()
        {
            string path = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            // SceneLoadDone puede preceder al snapshot de campaña del cliente. Reintentar el enlace en Update.
            if (!Campaign.CanBindPath(path)) return;
            FusionSessionGateway binding = null;
            // En el arranque la raíz de sesión ya se separó de la escena, pero sus referencias siguen vigentes.
            if (_sceneBinding != null && _sceneBinding._layout != null && _sceneBinding._layout.gameObject.scene.path == path)
                binding = _sceneBinding;
            foreach (var candidate in FindObjectsByType<FusionSessionGateway>(FindObjectsInactive.Include))
                if (candidate != this && candidate.gameObject.scene.path == path)
                {
                    if (binding != null && binding != candidate) { Campaign.Fail("Hay dos gateways en el nivel."); return; }
                    binding = candidate;
                }
            if (binding == null || binding._playerPrefab == null || binding._missionStatePrefab == null
                || binding._layout == null || !binding._layout.IsComplete || binding._input == null
                || NetPhysicsWorld.Instance == null || !NetPhysicsWorld.Instance.IsReady
                || NetPhysicsWorld.Instance.Layout != binding._layout || NetMissionWorld.Instance == null) return;
            if (!CampaignFeatureSceneConfig.TryResolve(binding._layout.gameObject.scene, out _, out var profile, out string diagnostic)
                || !_featureProfile.Matches(profile.Ruleset, profile.Signature))
            { RejectFeatureProfile(string.IsNullOrEmpty(diagnostic) ? "El perfil del nivel es incompatible con la campaña." : diagnostic); return; }
            if (!Campaign.BindScene(binding.GetComponent<FusionCampaignAdapter>(), path))
            { Campaign.Fail("El nivel cargado no coincide con la campaña de la sala."); return; }
            _sceneBinding = binding;
            _players = new PlayerSyncCallbacks(binding._playerPrefab, binding._spawnOrigin, binding._boxPrefab,
                binding._boxPositions, binding._sentinelPrefab, binding._sentinelPosition,
                binding._missionStatePrefab, binding._layout, binding._input, enableAutoMag: false);
            _players.Campaign = Campaign;
            _runner.AddCallbacks(_players);
            try { _players.BeginScene(_runner, Campaign.SpawnEpoch, ConnectedCampaignMembers()); }
            catch (Exception)
            { Campaign.Fail("No se pudo crear el mundo del nivel. Revisa sus referencias de red."); return; }
            _hasBoundScene = true;
            if (binding != this)
            {
                // Consumida la configuración del destino, solo queda un gateway de sesión en la jerarquía.
                _playerPrefab = binding._playerPrefab; _boxPrefab = binding._boxPrefab; _boxPositions = binding._boxPositions;
                _sentinelPrefab = binding._sentinelPrefab; _sentinelPosition = binding._sentinelPosition;
                _missionStatePrefab = binding._missionStatePrefab; _spawnOrigin = binding._spawnOrigin;
                _layout = binding._layout; _input = binding._input; _sceneBinding = this;
                _windWorldPrefab = binding._windWorldPrefab;
                // La raíz de sesión del destino solo contiene servicios de sesión (adaptador, menú,
                // diagnósticos y gateway): se retira entera. Destruir componente a componente choca
                // con los RequireComponent (adaptador → menú → gateway) y deja errores en el log.
                Destroy(binding.gameObject);
            }
        }
        public void DestroySessionRoot()
        { if (_persistent && _runner == null) Destroy(gameObject); }

        private IEnumerable<PlayerRef> ConnectedCampaignMembers()
        {
            // ActivePlayers aún puede contener una conexión en vuelo que acaba de ser rechazada.
            foreach (PlayerRef member in _runner.ActivePlayers)
                if (member == _runner.LocalPlayer || _campaignMembers.Contains(member)) yield return member;
        }

        // --- Callbacks de Fusion que usamos ---
        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            if (runner == _runner && runner.IsServer && Campaign != null && Campaign.IsActive
                && player != runner.LocalPlayer && !Campaign.CanAcceptPlayers)
            { runner.Disconnect(player); return; }
            if (runner == _runner && runner.IsServer && Campaign != null && Campaign.IsActive)
                _campaignMembers.Add(player);
            if (runner != _runner || _current.State != SessionState.Playing) return;
            Publish(SessionState.Playing, _current.Role, _current.SessionName, CountPlayers());
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            if (runner == _runner) _campaignMembers.Remove(player);
            if (runner != _runner || _current.State != SessionState.Playing) return;
            Publish(SessionState.Playing, _current.Role, _current.SessionName, CountPlayers());
        }

        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
        {
            if (runner != _runner || _current.State == SessionState.Inactive) return;
            // Cierre iniciado por Fusion (no por nosotros): conserva la causa real.
            Debug.Log("[Sesión] Fusion OnShutdown: " + shutdownReason + " (rol " + _current.Role + ")");
            RememberRefusal(shutdownReason);
            SessionEndReason reason = shutdownReason == ShutdownReason.Ok
                ? (_current.Role == SessionRole.Client ? SessionEndReason.HostLeft : SessionEndReason.Cancelled)
                : Map(shutdownReason);
            _ = Close(reason);
        }

        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
        {
            if (runner != _runner || _current.State == SessionState.Inactive) return;
            // ByRemote/Requested: el host cerró o nos expulsó; el resto es pérdida de conexión propia.
            bool hostEnded = _current.Role == SessionRole.Client
                && (reason == NetDisconnectReason.ByRemote || reason == NetDisconnectReason.Requested);
            _ = Close(hostEnded ? SessionEndReason.HostLeft : SessionEndReason.ConnectionLost);
        }

        // --- Callbacks sin uso en F3-03 ---
        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
        { if (runner == _runner && reason == NetConnectFailedReason.ServerRefused) RememberRefusal(ShutdownReason.ConnectionRefused); }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
        {
            if (!runner.IsServer) return;
            if (runner != _runner) { request.Refuse(); return; }
            bool open = Campaign == null || !Campaign.IsActive || Campaign.CanAcceptPlayers;
            if (!open || !CampaignConnectionToken.Matches(_connectionToken, token)) request.Refuse();
        }
        public void OnConnectedToServer(NetworkRunner runner) { }
        public void OnInput(NetworkRunner runner, NetworkInput input) { }
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }
        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
        public void OnSceneLoadDone(NetworkRunner runner)
        {
            if (runner == _runner && Campaign != null && Campaign.IsActive) Campaign.TraceQa("scene_done");
            if (runner != _runner || Campaign == null || !Campaign.IsActive || _players != null) return;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (_hasBoundScene && scene == _retiredScene) return;
            _sceneRetired = false; _sceneReady = true;
        }
        public void OnSceneLoadStart(NetworkRunner runner)
        {
            if (runner == _runner && Campaign != null && Campaign.IsActive)
            { Campaign.TraceQa("scene_start"); RetireScene(); }
        }
        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }

        /// <summary>Región fija de QA: 2–6 letras minúsculas tras -fracture-region; cualquier otro valor se ignora.</summary>
        internal static bool TryQaRegion(out string region) => TryQaRegion(Environment.GetCommandLineArgs(), out region);

        internal static bool TryQaRegion(string[] args, out string region)
        {
            region = null;
            int i = args == null ? -1 : Array.IndexOf(args, "-fracture-region");
            if (i < 0 || i + 1 >= args.Length) return false;
            string value = args[i + 1];
            if (value == null || value.Length < 2 || value.Length > 6) return false;
            foreach (char c in value) if (c < 'a' || c > 'z') return false;
            region = value;
            return true;
        }
    }
}
