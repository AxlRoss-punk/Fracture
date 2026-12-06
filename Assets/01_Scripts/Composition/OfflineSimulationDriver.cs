using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Physics;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Offline
{
    [DisallowMultipleComponent]
    public sealed class OfflineSimulationDriver : MonoBehaviour, ISimulationClock
    {
        [SerializeField] private MonoBehaviour _motorComponent;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private OfflineTargetComposition _targets;
        [SerializeField] private ulong _playerId = 1;
        [SerializeField] private SentinelController[] _sentinels = new SentinelController[0];
        [SerializeField] private InteractionData _interactionData;
        [SerializeField] private RaycastInteractionWorld _interactionWorld;
        [SerializeField] private MissionDirector _mission;
        private MissionDirector _alertMission;
        [SerializeField] private PlayerLifeData _lifeData;
        [SerializeField] private CapsulePoseWorld _poseWorld;
        [SerializeField] private BoxCollider _playableVolume;
        [SerializeField] private BoxCollider[] _fallZones = new BoxCollider[0];
        public AbilityService Abilities { get; private set; }
        private DeviceAssemblySceneConfig _device;
        private DeviceAssemblyRules _deviceRules;
        private CampaignFeatureSceneConfig _features;
        private bool _featureConfigurationValid = true, _requiresFeatures;
        public CampaignRuntimePorts Features => _features ? _features.Runtime : null;
        public DeviceAssemblySnapshot DeviceSnapshot => _deviceRules?.Snapshot ?? DeviceAssemblySnapshot.Unrestricted;
        public event System.Action<DeviceAssemblySnapshot> DeviceChanged;
        /// <summary>Extensión de autoridad para adaptadores nuevos; conserva pose, secuencia y paso del conductor.</summary>
        public event System.Action<PlayerInputFrame, SimulationStep, Vector3, Vector3> AdditionalAbilityRequested;
        public bool IsAbilityGranted(AbilityKind kind) => _featureConfigurationValid && (Features != null
            ? Features.AdmissionOpen && (kind == AbilityKind.BaseShot ? Features.Profile.Uses(CampaignSystems.BossPermissions) : Features.Permissions.Allows(kind))
            : !_requiresFeatures && kind != AbilityKind.BaseShot && DeviceSnapshot.Allows(kind));
        public bool CanUseAbility(AbilityKind kind) => Abilities != null && Abilities.IsActive && IsAbilityGranted(kind)
            && !(Shield?.BlocksActions ?? false)
            && (Life == null || Life.State == PlayerLifeState.Active) && (!_mission || !_mission.Snapshot.IsCompleted)
            && (!Campaign || !Campaign.BlocksGameplay);
        public InteractionService Interactions { get; private set; }
        public PlayerLife Life { get; private set; }
        public PlayerHealthRules Health { get; private set; }
        public PlayerShieldRules Shield { get; private set; }
        private Fracture.UI.PlayerShieldView _shieldView;
        public PlayerHealthSceneConfig HealthConfig { get; private set; }
        private static PlayerHealthCarry _healthCarry = new PlayerHealthCarry();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetHealthCarry() => _healthCarry = new PlayerHealthCarry();
        public RetrySnapshot Retry => _retry?.Snapshot ?? default;
        public event System.Action<RetrySnapshot> RetryChanged;
        public MissionDirector Mission => _mission;
        public OfflineCampaignAdapter Campaign { get; private set; }
        public bool IsCampaignReady => enabled && gameObject.activeInHierarchy && Abilities != null
            && Life != null && Interactions != null && Available(_mission) && _mission.IsInitialized
            && _targets && _targets.IsReady && Available(_motorComponent) && Available(_input);
        private IPlayerMotor _motor;
        private OfflineMagnetismComposition _magnetism;
        private OfflineWindComposition _wind;
        private OfflineNexusComposition _nexus;
        private OfflineProgressionAdapter _progression;
        private OfflineResourceAdapter _resources;
        private OfflineEquipmentAdapter _equipment;
        public OfflineSaveAdapter Saves { get; private set; }
        public EquipmentRules Equipment => _equipment ? _equipment.Rules : null;
        private OfflineAmbushAdapter _ambush;
        /// <summary>D-062: al menos un robot de emboscada despertó en este paso (aviso del HUD).</summary>
        public event System.Action Ambushed;
        public AmbushRules Ambush => _ambush?.Rules;
        private bool _started;
        private bool _nexusPending;
        private FpsMotor _fpsMotor;
        private CharacterController _capsule;
        private RetryHold _retry;
        private Bounds[] _pitBounds;
        private bool _restartRequested;
        private bool? _targetAvailable;
        private ulong _tick;
        private double _simulationTime;
        public double SimulationTime => _simulationTime;
        public ulong SimulationTick => _tick;
        // El orden serializado es el catálogo Offline; no depende del orden de búsqueda de objetos.
        public SentinelController[] CaptureSentinels() => _sentinels == null
            ? System.Array.Empty<SentinelController>() : (SentinelController[])_sentinels.Clone();

        private void Awake()
        {
            _featureConfigurationValid = CampaignFeatureSceneConfig.TryResolve(gameObject.scene, out _features,
                out var profile, out string diagnostic);
            if (!_featureConfigurationValid)
            {
                Debug.LogError("[Campaña] " + diagnostic, this);
                if (_input) _input.SetGameplayEnabled(false);
                enabled = false; return;
            }
            _requiresFeatures = profile.Ruleset == CampaignRuleset.D058;
            if (_features && _requiresFeatures)
            {
                var arrival = CampaignLaunch.Pending;
                _features.BindAuthority(this, CampaignActionContext.RunKey(arrival.RunId), arrival.Epoch);
                Features.PermissionsChanged += OnCampaignPermissions;
                Features.WorldInvalidated += OnWorldInvalidated;
            }
            DisableSentinelsForQA(System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-fracture-nosentinel") >= 0);
            _motor = _motorComponent as IPlayerMotor;
            // El sandbox puede omitir el bloque completo; una asignación parcial es un error.
            bool hasMission = _interactionData || _interactionWorld || _mission || _lifeData
                || _poseWorld || _playableVolume || (_fallZones != null && _fallZones.Length > 0);
            _fpsMotor = _motorComponent as FpsMotor;
            _capsule = _motorComponent ? _motorComponent.GetComponent<CharacterController>() : null;
            // Referencias externas: OnEnable puede no haberse ejecutado aún en esos objetos.
            if (_motor == null || !Available(_motorComponent) || !Available(_input)
                || !Available(_targets) || _playerId == 0 || _targets.Input != _input
                || !Available(_targets.World) || !_targets.CameraPivot || !_targets.CameraPivot.gameObject.activeInHierarchy
                || !_targets.Ability || !_targets.Ability.IsValid
                || _targets.Ability.Kind != AbilityKind.Push
                || !_targets.GravityAbility || !_targets.GravityAbility.IsValid
                || _targets.GravityAbility.Kind != AbilityKind.Gravity || _input.transform != _motorComponent.transform
                || _targets.CameraPivot.parent != _motorComponent.transform
                || (hasMission && (!_interactionData || !_interactionData.IsValid || !_interactionWorld
                || !_interactionWorld.IsConfigured || !_interactionWorld.enabled
                || !_interactionWorld.gameObject.activeInHierarchy
                || !_mission || !_mission.IsConfigured || !_mission.enabled
                || !_mission.gameObject.activeInHierarchy || !_lifeData || !_lifeData.IsValid
                || !_fpsMotor || !_capsule || !_capsule.enabled || !_input.HasRetryBinding
                || !Available(_poseWorld) || !_poseWorld.IsConfigured || _poseWorld.Player != _capsule
                || _poseWorld.PlayerId.Value != _playerId
                || !ValidVolume(_playableVolume) || !ValidFallZones())))
            {
                Debug.LogError("OfflineSimulationDriver requiere motor, entrada, habilidades y PlayerId válidos; interacción, misión, vida, poses y volúmenes deben configurarse juntos o dejarse vacíos.", this);
                enabled = false;
                return;
            }
            Abilities = new AbilityService(new PlayerId(_playerId), _targets.World,
                _targets.Ability, _targets.GravityAbility);
            Abilities.BindCampaign(Features);
            _device = Features != null && Features.Profile.Uses(CampaignSystems.Equipment)
                ? null : DeviceAssemblySceneConfig.FindFor(gameObject.scene);
            if (_device)
            {
                _deviceRules = _device.CreateRules();
                _deviceRules.SnapshotChanged += OnDeviceChanged;
                _device.Bind(this, _deviceRules.Snapshot, CollectDevice);
            }
            OnDeviceChanged(DeviceSnapshot);
            _magnetism = GetComponent<OfflineMagnetismComposition>();
            if (_magnetism) _magnetism.Initialize(_input, checked((int)_playerId));
            _targets.BindMagnetism(_magnetism); // D-047: silueta magnética en 1P
            _wind = GetComponent<OfflineWindComposition>();
            if (_wind) _wind.Initialize(_input, checked((int)_playerId));
            // NEXUS se adquiere en Start: sus componentes exigen OnEnable ya ejecutado (isActiveAndEnabled).
            _nexus = GetComponent<OfflineNexusComposition>();
            if (!hasMission) return;
            try { _mission.Initialize(); _mission.RegisterPlayer(new PlayerId(_playerId)); }
            catch (System.Exception error) when (error is System.InvalidOperationException || error is System.ArgumentException)
            {
                Debug.LogError(error.Message, this);
                enabled = false;
                return;
            }
            Interactions = new InteractionService(new PlayerId(_playerId), _interactionWorld, _interactionData);
            Interactions.BindCampaign(Features);
            Life = new PlayerLife(new PlayerId(_playerId), _lifeData.DownedDuration, _lifeData.GraceDuration);
            Life.SnapshotChanged += OnLifeChanged;
            _retry = new RetryHold(_lifeData.CheckpointHold, _lifeData.RestartHold);
            _pitBounds = new Bounds[_fallZones.Length];
            _mission.MissionCompleted += OnMissionCompleted;
            Campaign = GetComponent<OfflineCampaignAdapter>();
            if (Campaign) Campaign.Initialize(this, _input);
        }

        // Desactivar el objeto completo retira también colisiones y presentación, no solo el cerebro.
        private void DisableSentinelsForQA(bool disable)
        {
            if (!disable || _sentinels == null) return;
            foreach (SentinelController sentinel in _sentinels)
                if (sentinel) sentinel.gameObject.SetActive(false);
        }

        private static bool Available(Behaviour component) => component && component.enabled && component.gameObject.activeInHierarchy;
        private DevicePickupReason CollectDevice(DevicePickupRequest request)
        {
            if (_deviceRules == null || Interactions == null || request.Player != Interactions.Player
                || request.Generation != Interactions.Generation) return DevicePickupReason.Obsolete;
            _deviceRules.ObservePlayer(Interactions.Player, Interactions.Generation, Interactions.IsActive);
            return _deviceRules.TryCollect(request);
        }
        private void OnDeviceChanged(DeviceAssemblySnapshot state)
        {
            if (Features == null)
            {
                Abilities?.SetDevicePermissions(state);
                if (_input) _input.SetDevicePermissions(state);
            }
            else OnCampaignPermissions(Features.Permissions);
            if (_device) _device.Publish(this, state);
            DeviceChanged?.Invoke(state);
        }
        private void OnCampaignPermissions(AbilityPermissionSnapshot state)
        {
            if (_input)
            { _input.SetCampaignPermissions(state); _input.SetBaseShotAvailable(Features != null && Features.Profile.Uses(CampaignSystems.BossPermissions)); }
        }
        private void OnWorldInvalidated(ulong epoch)
        {
            if (_input) _input.DiscardPendingActions();
            Shield?.Restore(); ResetBeams();
        }
        private void ResetBeams()
        {
            var step = new SimulationStep(_tick, Time.fixedDeltaTime, _simulationTime);
            if (_sentinels != null) foreach (var sentinel in _sentinels) if (sentinel) sentinel.ResetBeam(step);
        }
        private static bool ValidVolume(BoxCollider volume) => volume && volume.enabled && volume.gameObject.activeInHierarchy;
        private bool ValidFallZones()
        {
            if (_fallZones == null) return false;
            foreach (BoxCollider volume in _fallZones) if (!ValidVolume(volume)) return false;
            return true;
        }

        private void FixedUpdate()
        {
            if (Abilities == null || !_targets || !_targets.IsReady)
                return;
            if (!AcquireNexus()) return;
            var step = new SimulationStep(_tick, Time.fixedDeltaTime, _simulationTime);
            // D-059: suscripción autoritativa antes de restauración, acciones y percepción.
            BindSentinelAlerts();
            if (Saves)
            {
                try
                {
                    if (!Saves.PrepareArrival(step)) { ++_tick; _simulationTime += step.DeltaTime; return; }
                    if (Saves.BlocksGameplay)
                    { Saves.EndStep(step, false); ++_tick; _simulationTime += step.DeltaTime; return; }
                }
                catch (System.Exception error)
                { _features.Reject(error.Message); _input.SetGameplayEnabled(false); enabled = false; Debug.LogError(error.Message, this); return; }
            }
            SimulationInstrumentation.Observer?.BeforeStep(step);
            bool completed = _mission && _mission.Snapshot.IsCompleted;
            bool canAct = Available(_motorComponent) && Available(_input) && Abilities.IsActive
                && (!_requiresFeatures || (Features != null && Features.AdmissionOpen))
                && (Life == null || Life.State == PlayerLifeState.Active) && !completed
                && (!Campaign || !Campaign.BlocksGameplay)
                && (!Saves || !Saves.BlocksGameplay)
                && (Interactions == null || Available(_mission));
            Interactions?.SetActive(canAct);
            // R sigue leyéndose derribado y con el cursor libre tras la victoria.
            PlayerInputFrame input = _input ? _input.ConsumeFrame(step) : default;
            Shield?.ObserveInput(input.ShieldHeld, canAct && _input && _input.IsCapturing, checked(step.Tick + 1));
            if (Shield != null && Shield.BlocksActions) input = input.WithoutOffense();
            SimulationInstrumentation.Observer?.InputConsumed(input, step, _playerId);
            PlayerInputFrame camouflageInput = input;
            // D-058 y N3 arbitran R antes del mundo hostil. El orden Legacy se conserva.
            bool prepareRetry = _nexus || (_progression && _progression.Rules != null);
            RetryAction nexusRetry = prepareRetry && _retry != null ? AdvanceRetry(input, step) : RetryAction.None;
            if (nexusRetry == RetryAction.RestartMission && Saves)
            {
                Saves.RequestFullRestart(); _input.DiscardPendingActions();
                if (Health != null) { Saves.ResolveHealthRecovery(step); Saves.EndStep(step, true); }
                ++_tick; _simulationTime += step.DeltaTime; return;
            }
            _equipment?.BeginStep(input, step, canAct && nexusRetry != RetryAction.RestartMission);
            _resources?.BeginStep(step, canAct && nexusRetry != RetryAction.RestartMission,
                canAct && nexusRetry != RetryAction.RestartMission, input.SelectedAbility);
            if (canAct && (nexusRetry != RetryAction.RestartMission || !_progression || _progression.Rules == null))
            {
                _motorComponent.transform.rotation = Quaternion.Euler(0f, input.Yaw, 0f);
                _motor.Simulate(input, step);
                if (_fpsMotor) Fracture.UI.StaminaHudView.Present(_fpsMotor.StaminaFraction, _fpsMotor.StaminaExhausted); // D-064
                _targets.CameraPivot.localRotation = Quaternion.Euler(input.Pitch, 0f, 0f);
                GetComponent<OfflineGrenadeAdapter>()?.Submit(input, step, _targets.CameraPivot.position, _targets.CameraPivot.forward);
                if (Equipment != null) SimulateInteraction(input, step);
                if (_equipment && Equipment != null && Equipment.SelectionFor(Abilities.State.Player) is IWeaponSelectionSource equipmentSelection)
                {
                    var selection = equipmentSelection.Selection;
                    input = new PlayerInputFrame(input.Move, input.Yaw, input.Pitch, input.SprintHeld, input.JumpPressed,
                        input.JumpSequence, input.AbilityPressed, input.AbilitySequence,
                        selection.Ability == AbilityKind.None ? AbilityKind.BaseShot : selection.Ability,
                        input.InteractHeld, input.RetryHeld, selection.Polarity,
                        input.MagnetismRemovePressed, input.MagnetismResetPressed, input.EquipmentSequence, input.ToggleWeapon);
                }
                _wind?.Submit(input, _targets.CameraPivot.position, _targets.CameraPivot.forward);
                if (input.SelectedAbility == AbilityKind.Magnetism)
                    _magnetism?.Submit(input, _targets.CameraPivot.position, _targets.CameraPivot.forward);
                else if (input.AbilityPressed && (input.SelectedAbility == AbilityKind.Push || input.SelectedAbility == AbilityKind.Gravity))
                {
                    var id = new CommandId(new PlayerId(_playerId), input.AbilitySequence, Abilities.Generation);
                    var request = new AbilityRequest(id, input.SelectedAbility, _targets.CameraPivot.forward,
                        context: Features?.Context(id) ?? default);
                    Abilities.Simulate(request, _targets.CameraPivot.position, _targets.CameraPivot.forward, step);
                }
                else if (input.AbilityPressed && input.SelectedAbility == AbilityKind.BaseShot)
                    _progression?.Fire(input, _targets.CameraPivot.position, _targets.CameraPivot.forward, step);
                else if (input.AbilityPressed && input.SelectedAbility != AbilityKind.Wind && CanUseAbility(input.SelectedAbility))
                    AdditionalAbilityRequested?.Invoke(input, step, _targets.CameraPivot.position, _targets.CameraPivot.forward);
                if (Equipment == null) SimulateInteraction(input, step);
            }
            else if (_input) _input.DiscardPendingActions();
            // B7: el camuflaje se muestrea tras el motor y antes de la percepción de los Centinelas.
            GetComponent<OfflineCamouflageAdapter>()?.Sample(camouflageInput, step,
                canAct && (Life == null || Life.State == PlayerLifeState.Active), Features?.Profile,
                _motorComponent.transform, _sentinels);
            // La gracia vence sin emitir SnapshotChanged: revisar antes de la percepción.
            RefreshTargetAvailability(step.Time);
            // Neutralización antes de alcance. El mundo sigue durante derribo y victoria.
            AdvanceWorld(step, nexusRetry == RetryAction.RestartMission);
            if (Life != null && !completed && Available(_mission))
            {
                ResolveDowning(step);
                if (Health != null && Saves.ResolveHealthRecovery(step))
                {
                    _equipment?.EndStep(false); _resources?.EndStep(false); Saves.EndStep(step, false);
                    ++_tick; _simulationTime += step.DeltaTime; return;
                }
                _mission.EndStep(step, commitMilestones: !_mission.UsesCollection);
                if (!_mission.UsesCollection)
                    _mission.EvaluatePlayer(new PlayerId(_playerId), Life.State, PlayerCenter, step);
                if (!_mission.Snapshot.IsCompleted) TryRespawn(step);
            }
            bool restartRequested = false;
            if (_retry != null)
            {
                RetryAction action = prepareRetry ? nexusRetry : AdvanceRetry(input, step);
                if (action == RetryAction.RestartMission) restartRequested = true;
                else if (action == RetryAction.Checkpoint && !_mission.Snapshot.IsCompleted)
                {
                    if (Health == null) { Life.RequestCheckpoint(step); TryRespawn(step); }
                    else if (Life.RequestActiveCheckpoint(step)) TryRespawn(step);
                }
            }
            if (Available(_mission) && _mission.UsesCollection)
            {
                // A8: R completo gana antes de publicar un hito nuevo de este mismo paso.
                _mission.CommitMilestones(step, restartRequested);
                if (!restartRequested && Life != null)
                    _mission.EvaluatePlayer(new PlayerId(_playerId), Life.State, PlayerCenter, step);
            }
            if (_mission && _mission.Snapshot.IsCompleted) GetComponent<OfflineGrenadeAdapter>()?.Runtime?.EndLevel();
            if (Campaign && Campaign.IsCampaign)
                Campaign.EndStep(step, _mission.Snapshot.IsCompleted, restartRequested);
            else if (restartRequested) RestartMission();
            _nexus?.Integrate(step, restartRequested);
            bool finalActive = canAct && !restartRequested && (Life == null || Life.State == PlayerLifeState.Active)
                && (!_mission || !_mission.Snapshot.IsCompleted);
            _equipment?.EndStep(finalActive);
            if (!finalActive) Shield?.Lower();
            _resources?.EndStep(finalActive);
            Saves?.EndStep(step, restartRequested);
            SimulationInstrumentation.Observer?.AfterStep(step);
            ++_tick;
            _simulationTime += step.DeltaTime;
        }

        private void SimulateInteraction(in PlayerInputFrame input, in SimulationStep step)
        {
            if (Interactions != null && Features != null)
            {
                var target = Interactions.CurrentFocus as ICampaignActionTarget;
                var context = Features.Context(new CommandId(Interactions.Player, checked(step.Tick + 1), Interactions.Generation),
                    target?.ActionTargetId ?? default, target?.ActionTargetGeneration ?? 0);
                Interactions.SimulateCampaign(input, Interactions.Generation, _targets.CameraPivot.position,
                    _targets.CameraPivot.forward, step, context);
            }
            else Interactions?.Simulate(input, Interactions.Generation, _targets.CameraPivot.position, _targets.CameraPivot.forward, step);
        }

        private void BindSentinelAlerts()
        {
            if (_alertMission != _mission)
            {
                ReleaseSentinelAlerts();
                _alertMission = _mission;
                if (_alertMission)
                {
                    _alertMission.ObjectiveStateChanged += OnAlertObjective;
                    _alertMission.SnapshotChanged += OnAlertSnapshot;
                }
            }
            if (_alertMission) OnAlertSnapshot(_alertMission.Snapshot);
        }
        private void OnAlertObjective(ObjectiveStateChanged change)
        {
            var step = new SimulationStep(change.Tick, Time.fixedDeltaTime, _simulationTime);
            if (_sentinels != null) foreach (var sentinel in _sentinels)
                if (sentinel && sentinel.isActiveAndEnabled) sentinel.ObserveAlertObjective(change, step);
        }
        private void OnAlertSnapshot(MissionSnapshot snapshot)
        {
            if (_sentinels != null) foreach (var sentinel in _sentinels)
                if (sentinel && sentinel.isActiveAndEnabled) sentinel.ObserveAlertSnapshot(snapshot);
        }
        private void ReleaseSentinelAlerts()
        {
            if (_alertMission)
            {
                _alertMission.ObjectiveStateChanged -= OnAlertObjective;
                _alertMission.SnapshotChanged -= OnAlertSnapshot;
            }
            _alertMission = null;
            if (_sentinels != null) foreach (var sentinel in _sentinels) if (sentinel) sentinel.ClearAlerts();
        }
        private Vector3 PlayerCenter => _capsule.transform.TransformPoint(_capsule.center);

        private void ResolveDowning(in SimulationStep step)
        {
            if (Life.State != PlayerLifeState.Active) return;
            if (Health != null)
            {
                bool grace = Life.HasGrace(step.Time);
                ResolveBeamDamage(step, grace);
                if (_sentinels != null) foreach (var sentinel in _sentinels)
                    if (sentinel && sentinel.CanCatchTarget(_motorComponent.transform, PlayerCenter))
                        Health.Capture(sentinel.Id.Value, step.Time, grace);
                for (int i = 0; i < _fallZones.Length; ++i) _pitBounds[i] = _fallZones[i].bounds;
                if (PlayerFallRules.HasFallen(PlayerCenter, _playableVolume.bounds, _pitBounds, _lifeData.MinimumHeight))
                    Health.Damage(1, PlayerDamageCause.Void, Health.Snapshot.Maximum, 1, step.Time, grace);
                HealthConfig.Sample(Health, PlayerCenter, step.Time, grace);
                if (Health.Snapshot.Health <= 0) Life.TryDown(Health.Snapshot.Cause == PlayerDamageCause.Sentinel
                    ? PlayerDownedCause.Sentinel : PlayerDownedCause.Fall, step);
                return;
            }
            bool caught = false;
            if (!Life.HasGrace(step.Time) && _sentinels != null)
                foreach (SentinelController sentinel in _sentinels)
                    if (sentinel && sentinel.CanCatchTarget(_motorComponent.transform, PlayerCenter)) { caught = true; break; }
            for (int i = 0; i < _fallZones.Length; ++i) _pitBounds[i] = _fallZones[i].bounds;
            bool fallen = PlayerFallRules.HasFallen(PlayerCenter, _playableVolume.bounds, _pitBounds, _lifeData.MinimumHeight);
            if (fallen || caught) Life.TryDown(fallen ? PlayerDownedCause.Fall : PlayerDownedCause.Sentinel, step);
        }

        private void TryRespawn(in SimulationStep step)
        {
            if (_mission.Snapshot.IsCompleted || !Life.CanRespawn(step)) return;
            if (!_mission.TryGetRespawnPose(new PlayerId(_playerId), _poseWorld, out Pose pose, out CheckpointId checkpoint))
            { Life.SetRespawnBlocked(true); return; }
            ulong generation = Life.Generation;
            _fpsMotor.Relocate(pose, _input, _targets.CameraPivot);
            if (_sentinels != null)
                foreach (SentinelController sentinel in _sentinels)
                    if (sentinel) sentinel.ForgetTarget(_motorComponent.transform, step);
            Life.TryRespawn(checkpoint, generation, step);
            Shield?.Restore();
            ResetBeams();
            if (Health != null && Health.Snapshot.Health <= 0) Health.Restore(true, step.Time);
        }

        // Se suscribe antes de exponer Life: los eventos de derribo/reaparición salen con los puertos ya actualizados.
        private void OnLifeChanged(PlayerLifeSnapshot snapshot)
        {
            bool active = snapshot.State == PlayerLifeState.Active && !_mission.Snapshot.IsCompleted;
            SetPlayerActive(active);
            if (!active) Shield?.Lower();
            RefreshTargetAvailability(_simulationTime);
        }

        private void RefreshTargetAvailability(double now)
        {
            bool available = (Life == null || (Life.State == PlayerLifeState.Active && !Life.HasGrace(now)))
                && (!_mission || !_mission.Snapshot.IsCompleted);
            SetTargetAvailable(available);
        }

        private void SetTargetAvailable(bool available)
        {
            if (_targetAvailable == available) return;
            _targetAvailable = available;
            if (_sentinels == null) return;
            foreach (SentinelController sentinel in _sentinels)
                if (sentinel) sentinel.SetTargetAvailable(_motorComponent.transform, available);
        }

        private void OnMissionCompleted(MissionCompleted change)
        {
            SetPlayerActive(false);
            SetTargetAvailable(false);
            _input.SetGameplayEnabled(false, releaseCursor: true);
        }

        private void RestartMission()
        {
            if (_restartRequested) return;
            _restartRequested = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().path);
        }

        private RetryAction AdvanceRetry(in PlayerInputFrame input, in SimulationStep step)
        {
            bool held = Campaign && Campaign.IsCampaign ? Campaign.FilterRetryHeld(input.RetryHeld) : input.RetryHeld;
            RetryAction action = _retry.Advance(held, step, _mission.Snapshot.IsCompleted);
            RetryChanged?.Invoke(Retry); return action;
        }

        private void AdvanceWorld(SimulationStep step, bool restarting = false)
        {
            if (!restarting) GetComponent<OfflineGrenadeAdapter>()?.Step(step);
            if (_targets.World) _targets.World.Simulate(step);
            if (_wind) _wind.Step(step.Tick, step.DeltaTime);
            if (_magnetism) _magnetism.Step(step.Tick, step.DeltaTime);
            if (_nexus) _nexus.Step(step, Life == null || Life.State == PlayerLifeState.Active,
                _capsule ? PlayerCenter : Vector3.zero, restarting);
            // D-062: antes de simular los Centinelas, como S2; R completo solo olvida la foto.
            if (_ambush != null && _ambush.Step(Equipment, step, restarting) > 0) Ambushed?.Invoke();
            if (restarting && _progression && _progression.Rules != null) return;
            if (_sentinels == null) return;
            foreach (SentinelController sentinel in _sentinels)
                if (sentinel && sentinel.isActiveAndEnabled)
                {
                    sentinel.AdvanceGuardianEncounter(_magnetism && _magnetism.IsReady && _magnetism.State.MechanismActive);
                    sentinel.SetBeamMissionActive(!restarting && (!_mission || !_mission.Snapshot.IsCompleted));
                    sentinel.Simulate(step);
                }
        }

        /// <summary>Punto de conexión para derribo/reaparición en F2; no reinicia el reloj ni la recarga.</summary>
        public void SetPlayerActive(bool active)
        {
            if (_mission && _mission.Snapshot.IsCompleted) active = false;
            if (Campaign && Campaign.BlocksGameplay) active = false;
            if (_input) _input.SetGameplayEnabled(active);
            Abilities?.SetActive(active);
            Interactions?.SetActive(active);
        }
        public bool IsRestorePoseFree(Pose pose) => _poseWorld && _poseWorld.IsPoseFree(new PlayerId(_playerId), pose);
        public bool CanRestoreBodies()
        {
            foreach (var body in _targets.CaptureInitialBodies())
                if (body && !body.GetComponent<SentinelController>() && !body.CanRestoreCanonical) return false;
            return true;
        }
        public void RestoreBodies()
        {
            foreach (var body in _targets.CaptureInitialBodies())
                if (body && !body.GetComponent<SentinelController>()) body.RestoreCanonical();
        }
        public void RestorePlayer(Pose pose)
        {
            if (!IsRestorePoseFree(pose)) throw new System.InvalidOperationException("Pose de jugador ocupada.");
            _fpsMotor.Relocate(pose, _input, _targets.CameraPivot); Life.RestoreSafe(_simulationTime);
            if (Health != null) _healthCarry.RestoreRoles(HealthConfig.Settings.Maximum);
            Health?.Restore(false, _simulationTime);
            Shield?.Restore();
            ResetBeams();
            _input.DiscardPendingActions();
        }

        private void OnDisable()
        {
            Shield?.Lower();
            ReleaseSentinelAlerts();
            if (_device) _device.Release(this);
            if (_nexus) _nexus.Shutdown();
            if (_wind) _wind.Shutdown();
            if (_magnetism) _magnetism.Shutdown();
            if (_targets && _targets.World)
                _targets.World.RestoreEffects();
            if (_input)
                _input.DiscardPendingActions();
            Abilities?.SetActive(false);
            Interactions?.SetActive(false);
        }

        private void Start()
        {
            _started = true;
            _nexusPending = _nexus && Abilities != null;
            if (Features != null && Features.Profile.Uses(CampaignSystems.Health))
            {
                try
                {
                    HealthConfig = PlayerHealthSceneConfig.ResolveFor(gameObject.scene, Features.Profile);
                    if (!HealthConfig || Life == null) throw new System.ArgumentException("Falta configuración Health o PlayerLife.");
                    HealthConfig.Validate(Features.Profile); HealthConfig.Data.ValidateLife(_lifeData);
                    _healthCarry.Enter(Features.RunId);
                    Health = new PlayerHealthRules(Interactions.Player, HealthConfig.Settings,
                        _healthCarry.Get(CampaignPlayerRole.Host, HealthConfig.Settings.Maximum));
                    Health.Changed += state => _healthCarry.Observe(CampaignPlayerRole.Host, state.Health);
                    Shield = PlayerShieldSceneConfig.Resolve(gameObject.scene);
                    if (Shield != null)
                    {
                        _shieldView = _motorComponent.GetComponent<Fracture.UI.PlayerShieldView>()
                            ?? _motorComponent.gameObject.AddComponent<Fracture.UI.PlayerShieldView>();
                        _shieldView.SetAimSource(_targets.CameraPivot);
                        Shield.Changed += PresentShield; PresentShield(Shield.Snapshot);
                    }
                }
                catch (System.Exception error) when (error is System.ArgumentException || error is System.InvalidOperationException)
                { _features.Reject(error.Message); _input.SetGameplayEnabled(false); Debug.LogError(error.Message, this); enabled = false; return; }
            }
            if (Features != null && Features.Profile.Uses(CampaignSystems.Energy))
            {
                try
                {
                    _resources = GetComponent<OfflineResourceAdapter>();
                    if (!_resources || !_resources.isActiveAndEnabled) throw new System.ArgumentException("Falta OfflineResourceAdapter activo para D058/Energy.");
                    _resources.Initialize(this);
                }
                catch (System.Exception error) when (error is System.ArgumentException || error is System.InvalidOperationException)
                { _features.Reject(error.Message); _input.SetGameplayEnabled(false); Debug.LogError(error.Message, this); enabled = false; return; }
            }
            if (Features != null && Features.Profile.Uses(CampaignSystems.BossPermissions))
            {
                try
                {
                    _progression = GetComponent<OfflineProgressionAdapter>();
                    if (!_progression || !_progression.isActiveAndEnabled) throw new System.ArgumentException("Falta OfflineProgressionAdapter activo para D-058 B1.");
                    _progression.Initialize(this);
                    _input.SetBaseShotAvailable(true); _input.SelectAbility(AbilityKind.BaseShot);
                }
                catch (System.Exception error) when (error is System.ArgumentException || error is System.InvalidOperationException)
                { _features.Reject(error.Message); _input.SetGameplayEnabled(false); Debug.LogError(error.Message, this); enabled = false; return; }
            }
            if (Features != null && Features.Profile.Uses(CampaignSystems.Equipment))
            {
                try
                {
                    _equipment = GetComponent<OfflineEquipmentAdapter>();
                    if (!_equipment || !_equipment.isActiveAndEnabled) throw new System.ArgumentException("Falta OfflineEquipmentAdapter activo para D058/Equipment.");
                    _equipment.Initialize(this, _input);
                    // D-062: la emboscada deriva del inventario común; sin inventario no hay emboscada.
                    _ambush = OfflineAmbushAdapter.Create(gameObject.scene);
                }
                catch (System.Exception error) when (error is System.ArgumentException || error is System.InvalidOperationException)
                { _features.Reject(error.Message); _input.SetGameplayEnabled(false); Debug.LogError(error.Message, this); enabled = false; return; }
            }
            if (Features != null && Features.Profile.Uses(CampaignSystems.ManualSaves))
            {
                try
                {
                    Saves = GetComponent<OfflineSaveAdapter>();
                    if (!Saves || !Saves.isActiveAndEnabled) throw new System.ArgumentException("Falta OfflineSaveAdapter activo.");
                    Saves.Initialize(this);
                    if (Health != null)
                    {
                        var healthHud = GetComponent<OfflineHealthPresenter>();
                        if (!healthHud || !healthHud.isActiveAndEnabled) throw new System.ArgumentException("Falta OfflineHealthPresenter activo.");
                        healthHud.Initialize(this);
                    }
                }
                catch (System.Exception error) when (error is System.ArgumentException || error is System.InvalidOperationException)
                { _features.Reject(error.Message); _input.SetGameplayEnabled(false); Debug.LogError(error.Message, this); enabled = false; }
            }
        }

        // Adquisición diferida: cuando corre el primer FixedUpdate ya se ejecutaron los OnEnable de la misma activación.
        private bool AcquireNexus()
        {
            if (!_nexusPending) return true;
            _nexusPending = false;
            if (_nexus.Initialize(_mission)) return true;
            Debug.LogError("Composición NEXUS N3 incompleta o con otro escritor.", this);
            enabled = false;
            return false;
        }

        private void OnEnable()
        {
            if (_device && _deviceRules != null)
            { _device.Bind(this, _deviceRules.Snapshot, CollectDevice); OnDeviceChanged(DeviceSnapshot); }
            if (_started && _nexus && Abilities != null) _nexusPending = true;
            if (_wind && Abilities != null) _wind.Initialize(_input, checked((int)_playerId));
            if (_magnetism && Abilities != null) _magnetism.Initialize(_input, checked((int)_playerId));
            SetPlayerActive(Life == null || Life.State == PlayerLifeState.Active);
        }

        private void OnDestroy()
        {
            if (Shield != null) Shield.Changed -= PresentShield;
            if (_equipment) _equipment.Shutdown();
            if (Features != null) Features.PermissionsChanged -= OnCampaignPermissions;
            if (Features != null) Features.WorldInvalidated -= OnWorldInvalidated;
            Abilities?.BindCampaign(null);
            if (_features) _features.Release(this);
            if (_deviceRules != null) _deviceRules.SnapshotChanged -= OnDeviceChanged;
            if (_mission) _mission.MissionCompleted -= OnMissionCompleted;
            if (Life != null) Life.SnapshotChanged -= OnLifeChanged;
        }
        private void PresentShield(PlayerShieldSnapshot snapshot)
        { if (_shieldView) _shieldView.Present(snapshot); }
        private void ResolveBeamDamage(in SimulationStep step, bool grace)
        {
            if (_sentinels == null) return;
            foreach (var sentinel in _sentinels)
            {
                if (!sentinel || !sentinel.TakeBeamPulse(step.Tick, out var pulse)) continue;
                var settings = sentinel.Data.BeamSettings;
                if (Fracture.AI.GuardianBeamPhysics.FirstPlayer(pulse, settings.Range, sentinel.Data.OccluderMask,
                    new Collider[] { _capsule }) < 0) continue;
                // TakeBeamPulse ya lo consumió: una zona segura no gasta escudo ni concede inmunidad.
                if (sentinel.BeamSafeZones.Contains(_capsule.bounds.center)) continue;
                Health.Beam(sentinel.Id.Value, settings.Damage, settings.PulseInterval, step.Time, grace,
                    Shield, _targets.CameraPivot.forward, -pulse.Direction);
            }
        }
    }
}
