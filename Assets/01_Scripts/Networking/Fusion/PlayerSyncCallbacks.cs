using System;
using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.QA;
using Fusion;
using Fusion.Sockets;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Crea el avatar de cada jugador (solo el host), lo retira al salir y captura la entrada local
    /// con el mismo PlayerInputReader y las mismas acciones que el modo individual.
    /// Argumento de QA: -fracture-autowalk hace avanzar al jugador local sin teclado.
    /// </summary>
    public sealed class PlayerSyncCallbacks : INetworkRunnerCallbacks, IDisposable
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
        private bool _gravitySelected;
        private readonly PlayerInputReader _input;
        private readonly DeviceAssemblySceneConfig _device;
        private CampaignRuntimePorts _featurePorts;
        private readonly bool _usesD058;
        private readonly NetInputMapper _inputMapper = new NetInputMapper();
        private NetPlayer _local;
        private bool _inputAllowed = true, _completed, _captureOnResume = true;
        private int _lifeGeneration = -1;
        private bool _disposed;
        /// <summary>Habilidad elegida en este equipo (el HUD local la resalta).</summary>
        public static AbilityKind LocalSelectedAbility { get; private set; } = AbilityKind.Push;
        public static event Action LocalInventoryToggled;
        private void ToggleInventory() => LocalInventoryToggled?.Invoke();
        private readonly Vector3 _spawnOrigin;
        private readonly NetWorldLayout _layout;
        private readonly List<PlayerRef> _pendingPlayers = new List<PlayerRef>();
        private readonly Dictionary<PlayerRef, NetworkObject> _avatars = new Dictionary<PlayerRef, NetworkObject>();
        private readonly bool _autoWalk;
        private readonly bool _qaRelay;
        private readonly Queue<(QaObservationMessage Message, int Tick, string Source)> _qaMessages;
        private readonly MagnetismQaSequence _autoMag;
        private readonly bool _autoMagPrepare;
        private readonly MagnetismQaOptions _autoMagOptions;
        private readonly List<GameObject> _autoMagBlockers = new List<GameObject>();
        private int _autoMagPlayers = -1;
        private NetworkObject _missionObject;
        private ulong _campaignEpoch;
        private readonly HashSet<PlayerRef> _existingMembers = new HashSet<PlayerRef>();
        public FusionCampaignAdapter Campaign { get; set; }
        public NetPlayer LocalAvatar => _local;
        public bool WorldReady => _boxesSpawned && NetMissionState.Current != null
            && NetMissionWorld.Instance != null && NetMissionWorld.Instance.IsHostReady
            && (Campaign == null || !Campaign.IsActive || Campaign.SceneMechanicsReady);

        /// <summary>Los miembros conectados se recrean sin otro OnPlayerJoined y sin tratarlos como admisiones.</summary>
        public void BeginScene(NetworkRunner runner, ulong epoch, IEnumerable<PlayerRef> admittedMembers)
        {
            _campaignEpoch = epoch;
            if (!runner.IsServer) return;
            foreach (PlayerRef member in admittedMembers) _existingMembers.Add(member);
            CreateWorld(runner);
            foreach (PlayerRef member in _existingMembers) _pendingPlayers.Add(member);
            TrySpawnPending(runner);
        }
        private void CreateWorld(NetworkRunner runner)
        {
            if (_boxesSpawned) return;
            _boxesSpawned = true;
            NetPhysicsWorld.Instance?.RestartForNewSession();
            _hostRunner = runner;
            NetMissionWorld.WorldRestartRequested += RestartWorld;
            SpawnWorld(runner);
            if (_missionStatePrefab != null)
                _missionObject = runner.Spawn(_missionStatePrefab, Vector3.zero, Quaternion.identity,
                    onBeforeSpawned: (r, obj) => obj.GetComponent<NetMissionState>().CampaignEpoch = _campaignEpoch);
        }
        public void RetireWorld(NetworkRunner runner)
        {
            if (!runner.IsServer) return;
            foreach (var avatar in _avatars.Values) Retire(avatar, runner);
            foreach (var body in _worldObjects) Retire(body, runner);
            Retire(_missionObject, runner);
            _avatars.Clear(); _worldObjects.Clear(); _missionObject = null;
            _pendingPlayers.Clear(); _existingMembers.Clear(); _boxesSpawned = false;
        }
        private static void Retire(NetworkObject obj, NetworkRunner runner)
        {
            if (obj == null || !obj.IsValid) return;
            obj.GetComponent<Fracture.Physics.ManipulableBody>()?.RestoreGravity();
            foreach (var collider in obj.GetComponentsInChildren<Collider>()) collider.enabled = false;
            runner.Despawn(obj);
        }

        // Firma anterior a F5-MAG-tardia: la usan pruebas por reflexión (Activator no aplica opcionales).
        public PlayerSyncCallbacks(NetworkObject prefab, Vector3 spawnOrigin, NetworkObject boxPrefab, Vector3[] boxPositions,
            NetworkObject sentinelPrefab, Vector3 sentinelPosition, NetworkObject missionStatePrefab, NetWorldLayout layout,
            PlayerInputReader input)
            : this(prefab, spawnOrigin, boxPrefab, boxPositions, sentinelPrefab, sentinelPosition, missionStatePrefab,
                layout, input, true) { }

        public PlayerSyncCallbacks(NetworkObject prefab, Vector3 spawnOrigin, NetworkObject boxPrefab = null, Vector3[] boxPositions = null,
            NetworkObject sentinelPrefab = null, Vector3 sentinelPosition = default,
            NetworkObject missionStatePrefab = null, NetWorldLayout layout = null, PlayerInputReader input = null,
            bool enableAutoMag = true)
        {
            _input = input;
            if (_input && CampaignFeatureSceneConfig.TryResolve(_input.gameObject.scene, out _, out var profile, out _))
            {
                _usesD058 = profile.Ruleset == CampaignRuleset.D058;
                _input.ConfigureEquipment(_usesD058 && profile.Uses(CampaignSystems.Equipment));
                _input.ConfigureGrenades(_usesD058 && profile.Uses(CampaignSystems.Grenades));
                _input.InventoryToggled += ToggleInventory;
            }
            if (_usesD058) _input.SetCampaignPermissions(default);
            _device = _input ? DeviceAssemblySceneConfig.FindFor(_input.gameObject.scene) : null;
            if (_device) _device.SnapshotChanged += OnDevice;
            OnDevice(_device ? _device.Snapshot : DeviceAssemblySnapshot.Unrestricted);
            if (_device && _device.BlockingEnabled)
                for (int i = 0; i < _device.Catalog.Count; ++i)
                    foreach (var kind in _device.Catalog[i].Abilities) _inputMapper.RegisterAbility(kind);
            if (_input) _input.SetMagnetismAvailable(Fracture.Physics.MagnetismSceneConfig.FindFor(_input.gameObject.scene) != null);
            LocalSelectedAbility = AbilityKind.Push;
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
            _qaRelay = EquivalenceArguments.TryParse(all, out var qaConfig, out _) && !qaConfig.AdhesionRequested;
            if (_qaRelay) _qaMessages = new Queue<(QaObservationMessage, int, string)>();
            for (int i = 0; i < all.Length - 1; i++)
            {
                if (all[i] == "-fracture-yaw" && float.TryParse(all[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float yawArg)) _forcedYaw = yawArg;
                if (all[i] == "-fracture-pitch" && float.TryParse(all[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float pitchArg)) _forcedPitch = pitchArg;
            }
            string magError = null;
            if (enableAutoMag && MagnetismQaOptions.TryParse(all, out var magOptions, out magError))
            {
                if (!_input || !Fracture.Physics.MagnetismSceneConfig.FindFor(_input.gameObject.scene)
                    || _input.ScriptedInput != null || _qaRelay || _autoFire || _autoWalk || _autoInteract || _autoRetry
                    || _forcedYaw.HasValue || _forcedPitch.HasValue)
                    Debug.LogError("[Magnetismo] automag requiere banco configurado y entrada QA exclusiva.");
                else
                {
                    _autoMagOptions = magOptions;
                    _autoMag = new MagnetismQaSequence(magOptions.Script);
                    _autoMagPrepare = magOptions.Prepare;
                    _input.ScriptedInput = _autoMag;
                }
            }
            else if (enableAutoMag && magError != null) Debug.LogError("[Magnetismo] " + magError);
        }

        /// <summary>Bloqueo local y cursor con el mismo lector del offline; R sigue disponible tras victoria.</summary>
        public void RefreshLocalInput()
        {
            if (_disposed) return;
            FlushQaObservations();
            if (_local != null && Campaign != null && Campaign.IsActive && _local.CampaignEpoch != Campaign.SpawnEpoch)
                _local = null;
            if (_local == null || _local.Object == null || !_local.Object.IsValid)
            {
                _local = null;
                foreach (NetPlayer player in NetPlayer.All)
                    if (player != null && player.Object != null && player.Object.IsValid && player.HasInputAuthority
                        && (Campaign == null || !Campaign.IsActive || (player.Runner == FusionSessionGateway.Active.Runner
                            && player.CampaignEpoch == Campaign.SpawnEpoch)))
                    {
                        _local = player;
                        _input?.ResetOrientation(player.transform.eulerAngles.y, player.Pitch);
                        break;
                    }
            }
            if (_input == null) return;
            var featureState = NetMissionState.Current;
            var ports = featureState && _local && featureState.Runner == _local.Runner ? featureState.Features : null;
            if (!ReferenceEquals(_featurePorts, ports))
            {
                if (_featurePorts != null) _featurePorts.PermissionsChanged -= OnPermissions;
                if (_featurePorts != null) _featurePorts.WorldInvalidated -= OnWorldInvalidated;
                _featurePorts = ports;
                if (ports != null)
                {
                    ports.PermissionsChanged += OnPermissions; ports.WorldInvalidated += OnWorldInvalidated;
                    OnPermissions(ports.Permissions);
                }
                else if (_usesD058) _input.SetCampaignPermissions(default);
            }
            bool completed = NetMissionState.Current != null && NetMissionState.Current.Completed;
            NetLife life = _local != null ? _local.GetComponent<NetLife>() : null;
            if (life != null && life.LifeGeneration != _lifeGeneration)
            {
                _lifeGeneration = life.LifeGeneration;
                _input.ResetOrientation(_local.Yaw, _local.Pitch);
            }
            bool ready = Campaign == null || !Campaign.IsActive || (_local != null && _local.CampaignReady);
            bool allowed = _local != null && ready && (life == null || !life.IsDowned) && !completed;
            if (_usesD058) allowed &= featureState && featureState.ProfileCompatible && ports != null && ports.AdmissionOpen;
            if (featureState && featureState.Saves) allowed &= !featureState.Saves.BlocksGameplay;
            if (_completed && !completed) _captureOnResume = true;
            bool capture = allowed && _captureOnResume;
            if (allowed != _inputAllowed || completed != _completed || capture)
                _input.SetGameplayEnabled(allowed, releaseCursor: completed, captureCursor: capture);
            if (capture) _captureOnResume = false;
            _inputAllowed = allowed;
            _completed = completed;
        }

        // F3-08b: las poses de escena son de pies; runner.Spawn recibe el centro de Avatar_Red.
        private bool FreeSpawn(int playerId, out Pose pose)
        {
            UnityEngine.Physics.SyncTransforms();
            var mission = NetMissionState.Current;
            if (mission && mission.Runner == _hostRunner && mission.Saves && mission.Saves.HasRestoredAnchor)
                return mission.Saves.TrySelectRestoredSpawn(playerId, out pose);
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
            if (_disposed || !runner.IsServer || _prefab == null) return;
            if (Campaign != null && Campaign.IsActive && !Campaign.CanAcceptPlayers && player != runner.LocalPlayer)
            { runner.Disconnect(player); return; }
            // Relevo A4 (D-029): IsOpen no cancela conexiones ya en vuelo; no crearles un avatar al ganar/reiniciar.
            NetMissionWorld mission = NetMissionWorld.Instance;
            if (_boxesSpawned && player != runner.LocalPlayer && mission != null && mission.IsHostReady && !mission.CanAcceptPlayers)
            {
                runner.Disconnect(player);
                return;
            }
            CreateWorld(runner);
            if (!_avatars.ContainsKey(player) && !_pendingPlayers.Contains(player)) _pendingPlayers.Add(player);
            TrySpawnPending(runner);
        }

        /// <summary>Gateway reintenta las entradas bloqueadas. No reinicia el mundo para una entrada tardía (D-029).</summary>
        public void TrySpawnPending(NetworkRunner runner)
        {
            if (_disposed || !runner.IsServer || _pendingPlayers.Count == 0) return;
            for (int i = _pendingPlayers.Count - 1; i >= 0; --i)
            {
                PlayerRef player = _pendingPlayers[i];
                NetMissionWorld mission = NetMissionWorld.Instance;
                bool open = (Campaign == null || Campaign.CanAcceptPlayers)
                    && (mission == null || !mission.IsHostReady || mission.CanAcceptPlayers);
                if (!CampaignReadiness.CanSpawnMember(player == runner.LocalPlayer, _existingMembers.Contains(player), open))
                {
                    if (mission == null || !mission.IsRestarting)
                    {
                        _pendingPlayers.RemoveAt(i);
                        if (player != runner.LocalPlayer) runner.Disconnect(player);
                    }
                    continue;
                }
                if (!FreeSpawn(player.PlayerId, out Pose pose)) continue;
                _avatars[player] = runner.Spawn(_prefab, NetSpawnSelection.AvatarPosition(pose), pose.rotation, player,
                    onBeforeSpawned: (r, obj) =>
                    {
                        var avatar = obj.GetComponent<NetPlayer>();
                        avatar.CampaignEpoch = _campaignEpoch; avatar.CampaignReady = _campaignEpoch == 0;
                    });
                _pendingPlayers.RemoveAt(i);
                _existingMembers.Remove(player);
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
            if (_sentinelPrefab != null)
                ForEachSentinelSpawn((catalogId, pose) =>
                    _worldObjects.Add(runner.Spawn(_sentinelPrefab, pose.position, pose.rotation,
                        onBeforeSpawned: (r, obj) => obj.GetComponent<NetSentinel>().CatalogId = catalogId)));
        }

        // La misma selección ordenada se usa al comenzar y en cada reinicio global.
        private void ForEachSentinelSpawn(Action<int, Pose> spawn)
        {
            if (_noSentinel) return;
            int count = _layout != null ? _layout.SentinelCount : 1;
            for (int i = 0; i < count; ++i)
            {
                Pose pose;
                if (_layout != null)
                {
                    if (!_layout.TryGetSentinel(i, out NetWorldLayout.SentinelEntry entry)) continue;
                    pose = entry.Pose;
                }
                else pose = new Pose(_sentinelPosition, Quaternion.identity);
                spawn(i + 1, pose);
            }
        }

        private void RestartWorld()
        {
            if (_hostRunner == null || !_hostRunner.IsRunning) return;
            foreach (NetworkObject spawned in _worldObjects)
            {
                if (spawned == null) continue;
                // F3-08d: Destroy puede diferirse hasta fin de frame; no dejar colliders ni gravedad del mundo viejo.
                spawned.GetComponent<Fracture.Physics.ManipulableBody>()?.RestoreGravity();
                foreach (Collider collider in spawned.GetComponentsInChildren<Collider>()) collider.enabled = false;
                _hostRunner.Despawn(spawned);
            }
            _worldObjects.Clear();
            NetPhysicsWorld.Instance?.RestartForNewSession();
            SpawnWorld(_hostRunner);
            UnityEngine.Physics.SyncTransforms();
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            if (runner.IsServer && NetMissionState.Current)
                NetMissionState.Current.RemoveDevicePlayer(new PlayerId(checked((ulong)player.PlayerId)));
            if (_autoMag != null && runner.IsServer)
                NetMagnetismWorld.ForRunner(runner)?.ReportQaSnapshot("salida_jugador=" + player);
            _pendingPlayers.Remove(player);
            _existingMembers.Remove(player);
            if (runner.IsServer && NetMissionWorld.Instance != null && NetMissionWorld.Instance.IsHostReady)
                NetMissionWorld.Instance.Director.UnregisterPlayer(new PlayerId(checked((ulong)player.PlayerId)));
            if (!runner.IsServer || !_avatars.TryGetValue(player, out NetworkObject avatar)) return;
            if (avatar != null) runner.Despawn(avatar);
            _avatars.Remove(player);
        }

        public void OnInput(NetworkRunner runner, NetworkInput input)
        {
            if (_disposed) return;
            RefreshLocalInput();
            PrepareAutoMag(runner);
            var step = NetInputMapper.ScriptedStep(_input != null ? _input.ScriptedInput : null,
                (ulong)runner.Tick.Raw, (ulong)runner.InputTick.Raw, runner.DeltaTime);
            PlayerInputFrame frame = _input != null ? _input.ConsumeFrame(step) : default;
            if (_input && _input.IsAbilityAvailable(frame.SelectedAbility)) _inputMapper.RegisterAbility(frame.SelectedAbility);
            NetLife life = _local != null ? _local.GetComponent<NetLife>() : null;
            var data = _input != null && _input.ScriptedInput != null
                ? _inputMapper.MapScriptedHeld(frame, _input.IsCapturing, step.Tick,
                    life != null ? life.LifeGeneration : 0,
                    _input.ScriptedInput is IScriptedAbilityHold hold && hold.AbilityHeld)
                : _inputMapper.Map(frame, _input != null && _input.IsCapturing);
            data.LifeGeneration = life != null ? life.LifeGeneration : 0;
            var features = NetMissionState.Current;
            if (features && features.Runner == runner)
            {
                // Eco de la foto ya validada/presentada. Un snapshot nuevo aún sin Render no puede
                // convertir flancos encolados bajo la época anterior en órdenes de la nueva.
                data.FeatureSignature = _featurePorts?.Profile.Signature ?? 0;
                data.RunId = _featurePorts?.RunId ?? 0; data.WorldEpoch = _featurePorts?.WorldEpoch ?? 0;
                if (_usesD058 && !features.ProfileCompatible) data.Capturing = false;
            }
            data.DeviceEpoch = _device ? _device.Snapshot.Epoch : 0;
            data.GrenadeInventoryRevision = NetMissionState.Current?.Equipment?.Snapshot?.EquipmentRevision ?? 0;
            data.DevicePieceId = _local ? _local.GetComponent<NetAbilities>()?.FocusDevicePiece ?? 0 : 0;
            data.ActionTargetId = _local ? _local.GetComponent<NetAbilities>()?.FocusActionTarget ?? 0 : 0;
            data.ActionTargetGeneration = _local ? _local.GetComponent<NetAbilities>()?.FocusActionGeneration ?? 0 : 0;
            Campaign?.StampInput(ref data, _local);
            _gravitySelected = frame.SelectedAbility == AbilityKind.Gravity;
            if (_autoWalk) data.Move = new Vector2(0f, 1f);
            if (_autoFire)
            {
                // pulsa 0,5 s y suelta 0,5 s; cada flanco de subida es un uso (la recarga la decide el host)
                data.Buttons.Set(NetPlayerInput.ButtonFire, (int)(Time.unscaledTime * 2f) % 2 == 0);
                _gravitySelected = _autoFireGravity;
                data.Pitch = 25f; // mira hacia las cajas del suelo; el host acota y valida el rayo
            }
            if (_autoInteract) data.Buttons.Set(NetPlayerInput.ButtonInteract, true);
            if (_autoRetry) data.Buttons.Set(NetPlayerInput.ButtonRetry, true);
            if (_forcedYaw.HasValue) data.Yaw = _forcedYaw.Value;
            if (_forcedPitch.HasValue) data.Pitch = _forcedPitch.Value;
            LocalSelectedAbility = !_autoFire
                ? (_input ? _input.SelectedAbility : frame.SelectedAbility) : _gravitySelected ? AbilityKind.Gravity : AbilityKind.Push;
            if (_autoFire) data.Buttons.Set(NetPlayerInput.ButtonMagnetism, false);
            data.Buttons.Set(NetPlayerInput.ButtonGravity, _gravitySelected);
            input.Set(data);
        }

        private void PrepareAutoMag(NetworkRunner runner)
        {
            if (_autoMag == null || !_local || !NetMagnetismWorld.ForRunner(runner)) return;
            int count = 0;
            foreach (var player in NetPlayer.All)
                if (player && player.Runner == runner && player.Object && player.Object.IsValid) ++count;
            if (_autoMag.Host != runner.IsServer)
            {
                if (_autoMagPlayers != -2) Debug.LogError("[Magnetismo] El rol del guion no coincide con el runner.");
                _autoMagPlayers = -2; return;
            }
            _autoMag.PeerPresent = count >= 2;
            if (count != _autoMagPlayers)
            {
                _autoMagPlayers = count;
                NetMagnetismWorld.ForRunner(runner).ReportQaSnapshot("participantes=" + count + " guion=" + _autoMag.Script);
            }
            if (!_autoMag.CanArm(count)) return;
            if (!_autoMag.Armed)
            {
                if (runner.IsServer && _autoMagPrepare)
                {
                    NetMagnetismBody first = null;
                    foreach (var body in NetMagnetismBody.All)
                        if (body && body.Runner == runner && body.GetComponent<NetManipulableBody>().CatalogId == 1) first = body;
                    if (!first || !first.IsRegistered) return; // conservar primero la pose original para Retroceso
                    if (_autoMag.PendingFixture)
                    {
                        // Ocupantes físicos QA, sin tocar estado replicado, cargas ni resultado del reinicio.
                        AddAutoMagBlocker(first.Body.Body.position, "recuperacion");
                        var config = Fracture.Physics.MagnetismSceneConfig.FindFor(_input.gameObject.scene);
                        AddAutoMagBlocker(config.Mechanism.GetComponentInChildren<Collider>().bounds.center, "cierre");
                    }
                    // Preparación espacial explícita; cargar/capturar/retirar/reiniciar siguen el input normal.
                    var rb = first.GetComponent<Rigidbody>();
                    // Delante del imán: detrás, el colisionador decorativo bloquea la atracción.
                    rb.position = new Vector3(0, .5f, -6.5f); first.transform.position = rb.position;
                    rb.linearVelocity = rb.angularVelocity = Vector3.zero;
                    UnityEngine.Physics.SyncTransforms();
                    Debug.Log("[Magnetismo] QA_PREP catalogo=1 posicion=(0;0.5;-6.5); preparacion_artificial");
                }
                _autoMag.Armed = true;
                Debug.Log("[Magnetismo] automag=" + _autoMag.Script + " inicio tick=" + runner.Tick.Raw + " participantes=" + count);
            }
            if (_autoMag.PendingFixture && _autoMag.SincePeerJoined >= 12) ClearAutoMagBlockers();
            // Solo entrada de movimiento, no teleport de jugador. El tiro usa ángulos constantes.
            var approach = new Vector2((_autoMag.Host ? 3 : 5) - _local.transform.position.x, -10 - _local.transform.position.z);
            _autoMag.Approach = approach.sqrMagnitude > .000025f ? Vector2.ClampMagnitude(approach, 1) : Vector2.zero;
        }

        private void AddAutoMagBlocker(Vector3 position, string purpose)
        {
            var blocker = new GameObject("QA_MAG_ocupante_" + purpose);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(blocker, _input.gameObject.scene);
            blocker.transform.position = position;
            blocker.AddComponent<BoxCollider>().size = Vector3.one * .2f;
            _autoMagBlockers.Add(blocker);
            Debug.Log("[Magnetismo] QA_PREP ocupante=" + purpose + " posicion=" + position + " preparacion_artificial");
        }
        private void ClearAutoMagBlockers()
        {
            if (_autoMagBlockers.Count == 0) return;
            foreach (var blocker in _autoMagBlockers)
                if (blocker) { blocker.SetActive(false); UnityEngine.Object.Destroy(blocker); }
            _autoMagBlockers.Clear();
            Debug.Log("[Magnetismo] QA_PREP ocupantes_liberados");
        }
        // El gateway ejecuta el cierre fuera de OnInput y aguarda el Shutdown normal.
        public bool TakeAutoMagSessionAction(out bool newSession)
        {
            newSession = false;
            return _autoMag != null && _autoMag.TakeSessionAction(_autoMagOptions, out newSession);
        }

        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
            => Dispose();

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            ClearAutoMagBlockers();
            if (_hostRunner != null && NetMissionWorld.Instance != null && NetMissionWorld.Instance.IsHostReady)
                foreach (PlayerRef player in _avatars.Keys)
                    NetMissionWorld.Instance.Director.UnregisterPlayer(new PlayerId(checked((ulong)player.PlayerId)));
            _avatars.Clear();
            _pendingPlayers.Clear();
            _existingMembers.Clear();
            _worldObjects.Clear();
            _qaMessages?.Clear();
            NetMissionWorld.WorldRestartRequested -= RestartWorld;
            _hostRunner = null;
            _input?.SetGameplayEnabled(false, releaseCursor: true);
            _input?.SetMagnetismAvailable(false);
            if (_input) { _input.InventoryToggled -= ToggleInventory; _input.ConfigureEquipment(false); _input.ConfigureGrenades(false); }
            if (_device) _device.SnapshotChanged -= OnDevice;
            if (_featurePorts != null) _featurePorts.PermissionsChanged -= OnPermissions;
            if (_featurePorts != null) _featurePorts.WorldInvalidated -= OnWorldInvalidated;
            _featurePorts = null;
            _input?.SetDevicePermissions(DeviceAssemblySnapshot.Unrestricted);
            if (_autoMag != null && _input && ReferenceEquals(_input.ScriptedInput, _autoMag)) _input.ScriptedInput = null;
            LocalSelectedAbility = AbilityKind.Push;
        }
        public void OnConnectedToServer(NetworkRunner runner) { }
        private void OnDevice(DeviceAssemblySnapshot state)
        { if (_input && !_usesD058) _input.SetDevicePermissions(state); }
        private void OnPermissions(AbilityPermissionSnapshot state)
        {
            if (_input)
            { _input.SetCampaignPermissions(state); _input.SetBaseShotAvailable(_featurePorts != null && _featurePorts.Profile.Uses(CampaignSystems.BossPermissions)); }
        }
        private void OnWorldInvalidated(ulong epoch)
        { _input?.DiscardPendingActions(); _inputMapper.DiscardPendingActions(); }
        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
        {
            // Relevo A4 (D-029): misma guarda para solicitudes que aún no completaron la conexión.
            NetMissionWorld mission = NetMissionWorld.Instance;
            if (_boxesSpawned && runner.IsServer && mission != null && mission.IsHostReady && !mission.CanAcceptPlayers) request.Refuse();
        }
        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data)
        {
            // En Host Mode el callback cliente llega por la conexión del servidor. El PlayerRef del
            // callback lo resuelve Connection2Player; no tiene por contrato que ser None (servidor dedicado).
            if (_disposed || !_qaRelay || !runner.IsClient || runner.IsServer
                || !QaObservationMessage.TryDecode(data, out var message)
                || !key.Equals(ReliableKey.FromInts(QaObservationMessage.Magic, QaObservationMessage.Version,
                    message.Sequence, message.SourceTick))) return;
            // El host puede emitir antes del primer Bind del observador cliente. No perder seq=1
            // en esa ventana: conservarla también durante la reconexión local tras un reinicio.
            _qaMessages.Enqueue((message, runner.Tick.Raw, player.ToString()));
            FlushQaObservations();
        }
        private void FlushQaObservations()
        {
            var observer = SimulationInstrumentation.Observer;
            if (observer == null || _qaMessages == null) return;
            while (_qaMessages.Count > 0)
            {
                var received = _qaMessages.Dequeue(); var message = received.Message;
                observer.AuthorityEvent(message.Name, message.Actor, message.Target, message.Value, message.Position,
                    message.Detail + ";transport_arrival_tick=" + received.Tick + ";transport_source_player=" + received.Source,
                    message.SourceTick, message.Sequence);
            }
        }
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
