using System;
using System.Collections.Generic;
using Fracture.Contracts;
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
        private readonly NetworkObject _boxPrefab;
        private readonly Vector3[] _boxPositions;
        private bool _boxesSpawned;
        private readonly System.Collections.Generic.List<NetworkObject> _worldObjects = new System.Collections.Generic.List<NetworkObject>();
        private NetworkRunner _hostRunner;
        private readonly NetworkObject _sentinelPrefab;
        private readonly Vector3 _sentinelPosition;
        private readonly NetworkObject _missionStatePrefab;
        private readonly bool _autoFire;
        private readonly bool _autoFireGravity;
        private readonly bool _autoInteract;
        private readonly bool _autoRetry;
        private readonly bool _noSentinel; // QA: -fracture-nosentinel (solo el host lo lee)
        private readonly float? _forcedYaw, _forcedPitch;
        private float _pitch, _pendingMouseY;
        private bool _gravitySelected;
        /// <summary>Habilidad elegida en este equipo (el HUD local la resalta).</summary>
        public static AbilityKind LocalSelectedAbility { get; private set; } = AbilityKind.Push;
        private readonly Vector3 _spawnOrigin;
        private readonly NetWorldLayout _layout;
        private readonly List<PlayerRef> _pendingPlayers = new List<PlayerRef>();
        private readonly Dictionary<PlayerRef, NetworkObject> _avatars = new Dictionary<PlayerRef, NetworkObject>();
        private readonly bool _autoWalk;
        private float _yaw;
        private float _pendingMouseX;
        private bool _subscribed;

        public PlayerSyncCallbacks(NetworkObject prefab, Vector3 spawnOrigin, NetworkObject boxPrefab = null, Vector3[] boxPositions = null,
            NetworkObject sentinelPrefab = null, Vector3 sentinelPosition = default,
            NetworkObject missionStatePrefab = null, NetWorldLayout layout = null)
        {
            _layout = layout;
            _missionStatePrefab = missionStatePrefab;
            _sentinelPrefab = sentinelPrefab;
            _sentinelPosition = sentinelPosition;
            _prefab = prefab;
            _boxPrefab = boxPrefab;
            _boxPositions = boxPositions;
            _spawnOrigin = spawnOrigin;
            foreach (string argument in Environment.GetCommandLineArgs())
                {
                    if (argument == "-fracture-autowalk") _autoWalk = true;
                    if (argument == "-fracture-autointeract") _autoInteract = true;
                    if (argument == "-fracture-autoretry") _autoRetry = true;
                    if (argument == "-fracture-nosentinel") _noSentinel = true;
                    if (argument == "-fracture-autofire") _autoFire = true;
                    if (argument == "-fracture-autofire-gravity") { _autoFire = true; _autoFireGravity = true; }
                }
            string[] all = Environment.GetCommandLineArgs();
            for (int i = 0; i < all.Length - 1; i++)
            {
                if (all[i] == "-fracture-yaw" && float.TryParse(all[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float yawArg)) _forcedYaw = yawArg;
                if (all[i] == "-fracture-pitch" && float.TryParse(all[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float pitchArg)) _forcedPitch = pitchArg;
            }
            // El ratón se acumula en cada actualización del Input System, no solo cuando Fusion pide entrada.
            InputSystem.onAfterUpdate += AccumulateMouse;
            _subscribed = true;
        }

        private void AccumulateMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                _pendingMouseX += delta.x * 0.15f;
                _pendingMouseY -= delta.y * 0.15f;
            }
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            InputSystem.onAfterUpdate -= AccumulateMouse;
            _subscribed = false;
        }

        // F3-08b: las poses de escena son de pies; runner.Spawn recibe el centro de Avatar_Red.
        private bool FreeSpawn(int playerId, out Pose pose)
        {
            UnityEngine.Physics.SyncTransforms();
            if (_layout != null)
                return NetSpawnSelection.TrySelect(_layout.CaptureSpawnPoses(), (playerId - 1) & 1, NetSpawnSelection.IsFree, out pose);
            // Respaldo de Sala_Prueba_Red, con la misma comprobación y sin devolver una pose ocupada.
            float first = playerId % 2 == 0 ? 1.5f : -1.5f;
            float[] offsets = { first, -first, first * 3f, -first * 3f, 0f };
            var poses = new Pose[offsets.Length];
            for (int i = 0; i < poses.Length; ++i) poses[i] = new Pose(_spawnOrigin + Vector3.right * offsets[i], Quaternion.identity);
            return NetSpawnSelection.TrySelect(poses, 0, NetSpawnSelection.IsFree, out pose);
        }

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            if (!runner.IsServer || _prefab == null) return;
            // Relevo A4 (D-029): IsOpen no cancela conexiones ya en vuelo; no crearles un avatar al ganar/reiniciar.
            NetMissionWorld mission = NetMissionWorld.Instance;
            if (player != runner.LocalPlayer && mission != null && mission.IsHostReady && !mission.CanAcceptPlayers)
            {
                runner.Disconnect(player);
                return;
            }
            if (!_boxesSpawned)
            {
                _boxesSpawned = true;
                NetPhysicsWorld.Instance?.RestartForNewSession(); // relojes y registro nuevos antes de crear las cajas
                _hostRunner = runner;
                NetMissionWorld.WorldRestartRequested += RestartWorld;
                SpawnWorld(runner);
                if (_missionStatePrefab != null) runner.Spawn(_missionStatePrefab, Vector3.zero, Quaternion.identity);
            }
            if (!_avatars.ContainsKey(player) && !_pendingPlayers.Contains(player)) _pendingPlayers.Add(player);
            TrySpawnPending(runner);
        }

        /// <summary>Gateway reintenta las entradas bloqueadas. No reinicia el mundo para una entrada tardía (D-029).</summary>
        public void TrySpawnPending(NetworkRunner runner)
        {
            if (!runner.IsServer || _pendingPlayers.Count == 0) return;
            for (int i = _pendingPlayers.Count - 1; i >= 0; --i)
            {
                PlayerRef player = _pendingPlayers[i];
                NetMissionWorld mission = NetMissionWorld.Instance;
                if (mission != null && mission.IsHostReady && !mission.CanAcceptPlayers)
                {
                    if (!mission.IsRestarting)
                    {
                        _pendingPlayers.RemoveAt(i);
                        if (player != runner.LocalPlayer) runner.Disconnect(player);
                    }
                    continue;
                }
                if (!FreeSpawn(player.PlayerId, out Pose pose)) continue;
                _avatars[player] = runner.Spawn(_prefab, NetSpawnSelection.AvatarPosition(pose), pose.rotation, player);
                _pendingPlayers.RemoveAt(i);
            }
        }

        // Cajas y Centinela: se crean al empezar y se recrean al reiniciar la misión (el estado de misión persiste).
        private void SpawnWorld(NetworkRunner runner)
        {
            if (_boxPrefab != null)
            {
                if (_layout != null)
                {
                    for (int i = 0; i < _layout.BodyCount; ++i)
                    {
                        int index = i;
                        if (!_layout.TryGetBody(index, out NetWorldLayout.BodyEntry entry)) continue;
                        _worldObjects.Add(runner.Spawn(_boxPrefab, entry.Pose.position, entry.Pose.rotation,
                            onBeforeSpawned: (r, obj) => obj.GetComponent<NetManipulableBody>().CatalogId = index + 1));
                    }
                }
                else if (_boxPositions != null)
                    foreach (Vector3 boxPosition in _boxPositions) _worldObjects.Add(runner.Spawn(_boxPrefab, boxPosition, Quaternion.identity));
            }
            if (_sentinelPrefab != null && !_noSentinel)
            {
                Pose pose = _layout != null ? _layout.SentinelPose : new Pose(_sentinelPosition, Quaternion.identity);
                _worldObjects.Add(runner.Spawn(_sentinelPrefab, pose.position, pose.rotation));
            }
        }

        private void RestartWorld()
        {
            if (_hostRunner == null || !_hostRunner.IsRunning) return;
            foreach (NetworkObject spawned in _worldObjects) if (spawned != null) _hostRunner.Despawn(spawned);
            _worldObjects.Clear();
            NetPhysicsWorld.Instance?.RestartForNewSession();
            SpawnWorld(_hostRunner);
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            _pendingPlayers.Remove(player);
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
            _pitch = Mathf.Clamp(_pitch + _pendingMouseY, -85f, 85f);
            _pendingMouseX = _pendingMouseY = 0f;
            data.Yaw = _yaw;
            data.Pitch = _pitch;
            if (keyboard != null)
            {
                float x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
                float y = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
                data.Move = new Vector2(x, y);
                data.Buttons.Set(NetPlayerInput.ButtonJump, keyboard.spaceKey.isPressed);
                data.Buttons.Set(NetPlayerInput.ButtonSprint, keyboard.leftShiftKey.isPressed);
                if (keyboard.digit1Key.wasPressedThisFrame) _gravitySelected = false;
                if (keyboard.digit2Key.wasPressedThisFrame) _gravitySelected = true;
                data.Buttons.Set(NetPlayerInput.ButtonFire, keyboard.fKey.isPressed);
                data.Buttons.Set(NetPlayerInput.ButtonInteract, keyboard.eKey.isPressed);
                data.Buttons.Set(NetPlayerInput.ButtonRetry, keyboard.rKey.isPressed);
            }
            if (_autoWalk) data.Move = new Vector2(0f, 1f);
            if (_autoFire)
            {
                // pulsa 0,5 s y suelta 0,5 s; cada flanco de subida es un uso (la recarga la decide el host)
                data.Buttons.Set(NetPlayerInput.ButtonFire, (int)(Time.unscaledTime * 2f) % 2 == 0);
                _gravitySelected = _autoFireGravity;
                _pitch = 25f; // mira hacia las cajas del suelo; el host acota y valida el rayo
            }
            if (_autoInteract) data.Buttons.Set(NetPlayerInput.ButtonInteract, true);
            if (_autoRetry) data.Buttons.Set(NetPlayerInput.ButtonRetry, true);
            if (_forcedYaw.HasValue) data.Yaw = _forcedYaw.Value;
            if (_forcedPitch.HasValue) data.Pitch = _forcedPitch.Value;
            LocalSelectedAbility = _gravitySelected ? AbilityKind.Gravity : AbilityKind.Push;
            data.Buttons.Set(NetPlayerInput.ButtonGravity, _gravitySelected);
            input.Set(data);
        }

        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
        {
            _avatars.Clear();
            _pendingPlayers.Clear();
            NetMissionWorld.WorldRestartRequested -= RestartWorld;
            _hostRunner = null;
            Unsubscribe();
        }
        public void OnConnectedToServer(NetworkRunner runner) { }
        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
        {
            // Relevo A4 (D-029): misma guarda para solicitudes que aún no completaron la conexión.
            NetMissionWorld mission = NetMissionWorld.Instance;
            if (runner.IsServer && mission != null && mission.IsHostReady && !mission.CanAcceptPlayers) request.Refuse();
        }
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
