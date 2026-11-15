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
            NetWorldLayout physicsLayout = NetPhysicsWorld.Instance != null ? NetPhysicsWorld.Instance.Layout : null;
            if (_layout != physicsLayout || (_layout != null && !_layout.IsComplete))
            {
                Debug.LogError("[Red] La disposición debe estar completa y ser la misma en el gateway y NetPhysicsWorld.", this);
                return;
            }
            int operation = ++_operation;

            // Se prepara antes de notificar: un suscriptor puede cancelar desde el propio evento.
            _runnerObject = new GameObject("FusionRunner_" + role);
            NetworkRunner runner = _runnerObject.AddComponent<NetworkRunner>();
            _runner = runner;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-fracture-report") >= 0)
                _runnerObject.AddComponent<NetWorldReport>().Initialize(runner);
            runner.ProvideInput = true;
            runner.AddCallbacks(this);
            if (_playerPrefab != null)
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
                SceneManager = _runnerObject.AddComponent<NetworkSceneManagerDefault>()
            };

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
            _players?.RefreshLocalInput();
            if (_runner != null && _runner.IsRunning && _runner.IsServer) _players?.TrySpawnPending(_runner);
            if (_current.State == SessionState.Playing && _players != null && _players.TakeAutoMagSessionAction(out bool newSession))
                RunAutoMagSessionAction(newSession);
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
            _runner = null;
            _runnerObject = null;
            _players = null;
            try
            {
                if (runner != null) await runner.Shutdown();
            }
            catch (Exception exception) { Debug.LogWarning("Shutdown: " + exception.Message); }
            players?.Dispose(); // también si Fusion no alcanzó OnShutdown al cancelar StartGame
            if (runner != null)
            {
                runner.RemoveCallbacks(this);
                if (players != null) runner.RemoveCallbacks(players);
            }
            if (runnerObject != null) Destroy(runnerObject);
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

        private void OnDestroy()
        {
            // Salvaguarda; el flujo normal aguarda RequestLeaveAsync antes de descargar la escena.
            _ = Close(SessionEndReason.Cancelled);
        }

        // --- Callbacks de Fusion que usamos ---
        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            if (runner != _runner || _current.State != SessionState.Playing) return;
            Publish(SessionState.Playing, _current.Role, _current.SessionName, CountPlayers());
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            if (runner != _runner || _current.State != SessionState.Playing) return;
            Publish(SessionState.Playing, _current.Role, _current.SessionName, CountPlayers());
        }

        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
        {
            if (runner != _runner || _current.State == SessionState.Inactive) return;
            // Cierre iniciado por Fusion (no por nosotros): conserva la causa real.
            Debug.Log("[Sesión] Fusion OnShutdown: " + shutdownReason + " (rol " + _current.Role + ")");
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
        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
        public void OnConnectedToServer(NetworkRunner runner) { }
        public void OnInput(NetworkRunner runner, NetworkInput input) { }
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }
        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
        public void OnSceneLoadDone(NetworkRunner runner) { }
        public void OnSceneLoadStart(NetworkRunner runner) { }
        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    }
}
