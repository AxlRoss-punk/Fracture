using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Crea el avatar de cada jugador (solo el host), lo retira al salir y captura la entrada local
    /// con el Input System (WASD, Shift, Espacio; giro con botón derecho + ratón).
    /// Argumento de QA: -fracture-autowalk hace avanzar al jugador local sin teclado.
    /// </summary>
    public sealed class PlayerSyncCallbacks : INetworkRunnerCallbacks
    {
        private readonly NetworkObject _prefab;
        private readonly Vector3 _spawnOrigin;
        private readonly Dictionary<PlayerRef, NetworkObject> _avatars = new Dictionary<PlayerRef, NetworkObject>();
        private readonly bool _autoWalk;
        private float _yaw;

        public PlayerSyncCallbacks(NetworkObject prefab, Vector3 spawnOrigin)
        {
            _prefab = prefab;
            _spawnOrigin = spawnOrigin;
            foreach (string argument in Environment.GetCommandLineArgs())
                if (argument == "-fracture-autowalk") _autoWalk = true;
        }

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            if (!runner.IsServer || _prefab == null) return;
            // Dos plazas separadas 3 m para que no se superpongan (D-016 simplificado).
            Vector3 position = _spawnOrigin + new Vector3((player.PlayerId % 2 == 0 ? 1.5f : -1.5f), 0f, 0f);
            _avatars[player] = runner.Spawn(_prefab, position, Quaternion.identity, player);
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            if (!runner.IsServer || !_avatars.TryGetValue(player, out NetworkObject avatar)) return;
            if (avatar != null) runner.Despawn(avatar);
            _avatars.Remove(player);
        }

        public void OnInput(NetworkRunner runner, NetworkInput input)
        {
            var data = new NetPlayerInput();
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed) _yaw += mouse.delta.ReadValue().x * 0.15f;
            data.Yaw = _yaw;
            if (keyboard != null)
            {
                float x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
                float y = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
                data.Move = new Vector2(x, y);
                data.Buttons.Set(NetPlayerInput.ButtonJump, keyboard.spaceKey.isPressed);
                data.Buttons.Set(NetPlayerInput.ButtonSprint, keyboard.leftShiftKey.isPressed);
            }
            if (_autoWalk) data.Move = new Vector2(0f, 1f);
            input.Set(data);
        }

        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) { _avatars.Clear(); }
        public void OnConnectedToServer(NetworkRunner runner) { }
        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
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
