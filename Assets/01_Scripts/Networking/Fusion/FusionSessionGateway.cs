using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Fracture.Contracts;
using Fusion;
using Fusion.Sockets;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Adaptador de ISessionGateway sobre Photon Fusion 2 (Host Mode, 2 plazas, F3-02/F3-03).
    /// Solo gestiona sesión: crear, unirse, salir y reportar jugadores. No sincroniza gameplay.
    /// Usa el hilo principal de Unity; el App ID vive en PhotonAppSettings (fuera del repositorio).
    /// </summary>
    public sealed class FusionSessionGateway : MonoBehaviour, ISessionGateway, INetworkRunnerCallbacks
    {
        private NetworkRunner _runner;
        private int _operation;
        private bool _leaving;
        private SessionSnapshot _current = new SessionSnapshot(SessionState.Inactive, SessionRole.None, string.Empty, 0);

        public SessionSnapshot Current => _current;
        public event Action<SessionSnapshot> SessionStateChanged;

        public void RequestHost(in SessionRequest request) => Begin(request, SessionRole.Host);
        public void RequestJoin(in SessionRequest request) => Begin(request, SessionRole.Client);

        private async void Begin(SessionRequest request, SessionRole role)
        {
            if (!request.IsValid || _current.State != SessionState.Inactive || _runner != null) return;
            int operation = ++_operation;
            _leaving = false;
            Publish(role == SessionRole.Host ? SessionState.Creating : SessionState.Joining, role, request.SessionName, 0);

            NetworkRunner runner = gameObject.AddComponent<NetworkRunner>();
            _runner = runner;
            runner.ProvideInput = true;
            runner.AddCallbacks(this);
            var args = new StartGameArgs
            {
                GameMode = role == SessionRole.Host ? GameMode.Host : GameMode.Client,
                SessionName = request.SessionName,
                PlayerCount = SessionSnapshot.MaximumPlayers,
                SceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>()
            };

            StartGameResult result;
            try { result = await runner.StartGame(args); }
            catch (Exception exception)
            {
                Debug.LogWarning("Fusion StartGame falló: " + exception.Message);
                if (operation == _operation) await Fail(SessionEndReason.ConnectionLost, role, request.SessionName);
                return;
            }
            if (operation != _operation) return; // cancelada o sustituida mientras conectaba

            if (!result.Ok)
            {
                await Fail(Map(result.ShutdownReason), role, request.SessionName);
                return;
            }
            Publish(SessionState.Playing, role, request.SessionName, CountPlayers());
        }

        public async void RequestLeave()
        {
            if (_runner == null || _leaving || _current.State == SessionState.Inactive
                || _current.State == SessionState.Closing) return;
            _leaving = true;
            ++_operation;
            Publish(SessionState.Closing, _current.Role, _current.SessionName, 0, SessionEndReason.Cancelled);
            await Teardown();
            Publish(SessionState.Inactive, SessionRole.None, string.Empty, 0, SessionEndReason.Cancelled);
        }

        private async Task Fail(SessionEndReason reason, SessionRole role, string name)
        {
            Publish(SessionState.Closing, role, name, 0, reason);
            await Teardown();
            Publish(SessionState.Inactive, SessionRole.None, string.Empty, 0, reason);
        }

        private async Task Teardown()
        {
            NetworkRunner runner = _runner;
            _runner = null;
            if (runner == null) return;
            try { await runner.Shutdown(); }
            catch (Exception exception) { Debug.LogWarning("Shutdown: " + exception.Message); }
            NetworkSceneManagerDefault sceneManager = GetComponent<NetworkSceneManagerDefault>();
            if (sceneManager != null) Destroy(sceneManager);
            if (runner != null) Destroy(runner);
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
                case ShutdownReason.GameClosed: return SessionEndReason.HostLeft;
                default: return SessionEndReason.ConnectionLost;
            }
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

        public async void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
        {
            if (runner != _runner || _leaving || _current.State == SessionState.Inactive) return;
            SessionEndReason reason = shutdownReason == ShutdownReason.Ok
                ? (_current.Role == SessionRole.Client ? SessionEndReason.HostLeft : SessionEndReason.Cancelled)
                : Map(shutdownReason);
            await Fail(reason, _current.Role, _current.SessionName);
        }

        public async void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
        {
            if (runner != _runner || _leaving || _current.State == SessionState.Inactive) return;
            await Fail(_current.Role == SessionRole.Client ? SessionEndReason.HostLeft : SessionEndReason.ConnectionLost,
                _current.Role, _current.SessionName);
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
