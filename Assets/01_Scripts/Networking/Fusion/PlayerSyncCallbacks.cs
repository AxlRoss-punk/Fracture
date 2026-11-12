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
        private float _pendingMouseX;
        private bool _subscribed;

        public PlayerSyncCallbacks(NetworkObject prefab, Vector3 spawnOrigin)
        {
            _prefab = prefab;
            _spawnOrigin = spawnOrigin;
            foreach (string argument in Environment.GetCommandLineArgs())
                if (argument == "-fracture-autowalk") _autoWalk = true;
            // El ratón se acumula en cada actualización del Input System, no solo cuando Fusion pide entrada.
            InputSystem.onAfterUpdate += AccumulateMouse;
            _subscribed = true;
        }

        private void AccumulateMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed) _pendingMouseX += mouse.delta.ReadValue().x * 0.15f;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            InputSystem.onAfterUpdate -= AccumulateMouse;
            _subscribed = false;
        }

        // Elige la primera plaza libre (cápsula sin solapar) para no superponer cuerpos (D-016, simplificado).
        private Vector3 FreeSpawn(int playerId)
        {
            float first = playerId % 2 == 0 ? 1.5f : -1.5f;
            float[] offsets = { first, -first, first * 3f, -first * 3f, 0f };
            foreach (float offset in offsets)
            {
                Vector3 candidate = _spawnOrigin + new Vector3(offset, 0f, 0f);
                if (!Physics.CheckCapsule(candidate + Vector3.up * 0.5f, candidate + Vector3.up * 1.5f, 0.5f)) return candidate;
            }
            return _spawnOrigin + new Vector3(first, 0f, 0f);
        }

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            if (!runner.IsServer || _prefab == null) return;
            _avatars[player] = runner.Spawn(_prefab, FreeSpawn(player.PlayerId), Quaternion.identity, player);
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
            _yaw += _pendingMouseX;
            _pendingMouseX = 0f;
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
        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) { _avatars.Clear(); Unsubscribe(); }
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
