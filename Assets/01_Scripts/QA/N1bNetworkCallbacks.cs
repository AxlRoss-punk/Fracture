using System;
using System.Collections.Generic;
using Fracture.Networking.FusionAdapter;
using Fusion;
using Fusion.Sockets;
using UnityEngine;

namespace Fracture.QA
{
    /// <summary>Solo observa solicitudes reales; no acepta/rechaza ni prolonga el reinicio de un tick.</summary>
    internal sealed class N1bNetworkCallbacks : INetworkRunnerCallbacks
    {
        private readonly Action<string, string> _record;
        private readonly bool _observeScenes;
        public N1bNetworkCallbacks(Action<string, string> record, bool observeScenes = false)
        { _record = record; _observeScenes = observeScenes; }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
        {
            var world = NetMissionWorld.Instance;
            _record("connect_request", world && world.IsHostReady
                ? "restarting=" + world.IsRestarting + ";victory=" + world.Director.Snapshot.IsCompleted
                    + ";can_accept=" + world.CanAcceptPlayers + ";tick=" + runner.Tick.Raw : "world_not_ready");
        }
        public void OnConnectFailed(NetworkRunner r, NetAddress a, NetConnectFailedReason reason) => _record("connect_failed", reason.ToString());
        public void OnPlayerJoined(NetworkRunner r, PlayerRef p)
        {
            var world = NetMissionWorld.Instance;
            _record("joined", p + ";restarting=" + (world && world.IsRestarting) + ";tick=" + r.Tick.Raw);
        }
        public void OnPlayerLeft(NetworkRunner r, PlayerRef p) => _record("left", p.ToString());
        public void OnShutdown(NetworkRunner r, ShutdownReason reason) => _record("shutdown", reason.ToString());
        public void OnDisconnectedFromServer(NetworkRunner r, NetDisconnectReason reason) => _record("disconnected", reason.ToString());
        public void OnConnectedToServer(NetworkRunner r) { }
        public void OnInput(NetworkRunner r, NetworkInput input) { }
        public void OnInputMissing(NetworkRunner r, PlayerRef p, NetworkInput input) { }
        public void OnReliableDataReceived(NetworkRunner r, PlayerRef p, ReliableKey k, ReadOnlySpan<byte> d) { }
        public void OnReliableDataProgress(NetworkRunner r, PlayerRef p, ReliableKey k, float v) { }
        public void OnSessionListUpdated(NetworkRunner r, List<SessionInfo> s) { }
        public void OnCustomAuthenticationResponse(NetworkRunner r, Dictionary<string, object> d) { }
        public void OnHostMigration(NetworkRunner r, HostMigrationToken t) { }
        public void OnSceneLoadDone(NetworkRunner r) { if (_observeScenes) _record("scene_done", r.Tick.Raw.ToString()); }
        public void OnSceneLoadStart(NetworkRunner r) { if (_observeScenes) _record("scene_start", r.Tick.Raw.ToString()); }
        public void OnObjectEnterAOI(NetworkRunner r, NetworkObject o, PlayerRef p) { }
        public void OnObjectExitAOI(NetworkRunner r, NetworkObject o, PlayerRef p) { }
    }
}
