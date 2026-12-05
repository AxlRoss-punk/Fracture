using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Habilidades de un jugador en el host (F3-05). El cliente solo envía "usar" y cuál está seleccionada;
    /// el host fija origen y dirección desde la pose replicada y valida con AbilityService (recarga,
    /// secuencia, alcance) del MVP antes de que NetPhysicsWorld aplique empuje o gravedad una sola vez.
    /// </summary>
    [RequireComponent(typeof(NetPlayer))]
    public sealed class NetAbilities : NetworkBehaviour, IBaseShotFeedbackSource
    {
        [SerializeField] private AbilityData _push;
        [SerializeField] private AbilityData _gravity;
        [SerializeField] private float _eyeHeight = 0.6f;

        private NetPlayer _player;
        private AbilityService _service;
        private BaseShotService _baseShot;
        [Networked] public uint BaseShotVersion { get; set; }
        [Networked] public ulong BaseShotEpoch { get; set; }
        [Networked] public Vector3 BaseShotOrigin { get; set; }
        [Networked] public Vector3 BaseShotPoint { get; set; }
        [Networked] public NetworkBool BaseShotStunned { get; set; }
        private uint _shownBaseShot;
        public event System.Action<BaseShotResult, Vector3> BaseShotResolved;
        private InteractionService _interaction;
        private DeviceAssemblySceneConfig _device;
        private bool _requiresFeatures;
        private bool _configurationValid = true;
        public CampaignRuntimePorts Features => NetMissionState.Current && NetMissionState.Current.Runner == Runner
            ? NetMissionState.Current.Features : null;
        public bool IsAbilityGranted(AbilityKind kind) => _configurationValid && (Features != null
            ? Features.AdmissionOpen && (kind == AbilityKind.BaseShot ? Features.Profile.Uses(CampaignSystems.BossPermissions) : Features.Permissions.Allows(kind))
            : !_requiresFeatures && kind != AbilityKind.BaseShot && DeviceSnapshot.Allows(kind));
        public DeviceAssemblySnapshot DeviceSnapshot => _device ? _device.Snapshot : DeviceAssemblySnapshot.Unrestricted;
        private ulong _sequence;
        private AbilityKind _resourceSelection = AbilityKind.BaseShot;
        internal ulong ActionGeneration => _service?.Generation ?? 1;
        internal ulong InteractionGeneration => _interaction?.Generation ?? 1;
        internal AbilityKind ResourceSelection => _resourceSelection;
        internal bool ResourceActive => _service != null && _service.IsActive && _player && _player.CampaignReady
            && !(GetComponent<NetLife>()?.IsDowned ?? false);
        // No se reinicia con AbilityService: las identidades magnéticas sobreviven al reinicio común.
        private ulong _magneticSequence;
        private readonly List<NetworkObject> _pushTargetCandidates = new List<NetworkObject>();
        private static bool _reportChecked, _report;

        [Networked] private NetworkButtons PreviousButtons { get; set; }
        [Networked] private NetworkBool AwaitingActionRelease { get; set; }
        /// <summary>Tick en que vuelve a estar lista cada habilidad (el HUD del jugador local calcula la recarga).</summary>
        [Networked] public int PushReadyTick { get; set; }
        /// <summary>R-04: validez del objetivo apuntado con la habilidad elegida (TargetQueryReason).</summary>
        [Networked] public byte TargetReason { get; set; }
        /// <summary>Objetivo del resaltado; con magnetismo TargetReason conserva NoTarget para el HUD.</summary>
        [Networked] public NetworkObject TargetObject { get; set; }
        /// <summary>R-04: último resultado de habilidad (ActionReason) y su tick, para el mensaje del HUD.</summary>
        [Networked] public byte LastResultReason { get; set; }
        [Networked] public int LastResultTick { get; set; }
        /// <summary>R-04: estabilizador enfocado y progreso individual de E (D-024); 0 = sin foco.</summary>
        [Networked] public int FocusObjective { get; set; }
        [Networked] public ulong FocusDevicePiece { get; set; }
        [Networked] public ulong FocusActionTarget { get; set; }
        [Networked] public ulong FocusActionGeneration { get; set; }
        [Networked] public byte FocusTrapAction { get; set; }
        [Networked] public float FocusEnergyValue { get; set; }
        [Networked] public ulong FocusWeaponPart { get; set; }
        [Networked] public ulong FocusSaveStation { get; set; }
        [Networked] public float FocusProgress { get; set; }
        [Networked] public NetworkBool FocusActivated { get; set; }
        public float PushCooldown => _push != null ? _push.Cooldown : 0.6f;
        public float GravityCooldown => _gravity != null ? _gravity.Cooldown : 1.5f;
        [Networked] public int GravityReadyTick { get; set; }
        [Networked] public byte MagneticResultReason { get; set; }
        [Networked] public uint MagneticResultVersion { get; set; }
        private uint _shownMagneticResult;
        internal bool IsHostInitialized => _service != null && _interaction != null;
        public event System.Action<MagneticReason> MagnetismResolved;
        [Networked] public byte WindResultReason { get; set; }
        [Networked] public uint WindResultVersion { get; set; }
        [Networked] public ulong WindResultEpoch { get; set; }
        /// <summary>F5-10.e: objeto de la última aceptación de Empuje; se publica junto a PushReadyTick.</summary>
        [Networked] public NetworkObject LastPushTarget { get; set; }
        private readonly NetWindResultCursor _windResults = new NetWindResultCursor();
        public event System.Action<WindReason> WindResolved;
        public event System.Action<AbilityKind, ulong, SimulationStep, Vector3, Vector3> AdditionalAbilityRequested;
        public bool CanResolveAbility(in NetPlayerInput input, AbilityKind kind) => CanResolveInput(input)
            && IsAbilityGranted(kind) && input.TrySelection(out var selection) && selection == kind;
        internal bool CanResolveInput(in NetPlayerInput input)
        {
            var life = GetComponent<NetLife>();
            return HasStateAuthority && Runner.IsForward && _player && !(life && life.ShieldActive) && InputCanAct(input, life);
        }
        internal bool CanResolveWind(in NetPlayerInput input) => CanResolveAbility(input, AbilityKind.Wind);
        private bool InputCanAct(in NetPlayerInput input, NetLife life)
            => _configurationValid && (!_requiresFeatures || Features != null)
                && (NetMissionState.Current == null || NetMissionState.Current.Runner != Runner
                    || NetMissionState.Current.AcceptsFeatures(input))
                && input.DeviceEpoch == DeviceSnapshot.Epoch
                && NetWindInputPolicy.CanAct(input, _service != null && _service.IsActive && (life == null || !life.IsDowned),
                _player.CampaignReady,
                (NetMissionState.Current != null && NetMissionState.Current.Completed)
                    || (NetMissionWorld.Instance != null && NetMissionWorld.Instance.IsHostReady
                        && NetMissionWorld.Instance.Director.Snapshot.IsCompleted),
                NetMissionWorld.Instance != null && NetMissionWorld.Instance.IsRestarting,
                life ? life.LifeGeneration : 0, _player.CampaignEpoch);
        internal void GetWindAim(out Vector3 origin, out Vector3 forward) => GetMagnetismAim(out origin, out forward);
        internal void CompleteWind(WindReason reason, ulong epoch)
        { WindResultReason = (byte)reason; WindResultEpoch = epoch; ++WindResultVersion; }
        internal bool CanUseMagnetism => _service != null && _service.IsActive
            && IsAbilityGranted(AbilityKind.Magnetism)
            && (NetMissionState.Current == null || !NetMissionState.Current.Completed);
        internal void GetMagnetismAim(out Vector3 origin, out Vector3 forward)
        {
            origin = transform.position + Vector3.up * _eyeHeight;
            forward = Quaternion.Euler(_player.Pitch, _player.Yaw, 0f) * Vector3.forward;
        }
        internal void CompleteMagnetism(MagneticReason reason)
        {
            MagneticResultReason = (byte)reason; ++MagneticResultVersion;
            if (_report) Debug.Log("[Magnetismo] host resultado jugador=" + Object.InputAuthority
                + " version=" + MagneticResultVersion + " motivo=" + reason);
        }
        public override void Render()
        {
            if (_shownBaseShot != BaseShotVersion)
            {
                _shownBaseShot = BaseShotVersion;
                var mission = NetMissionState.Current;
                if (HasInputAuthority && mission && mission.Runner == Runner && mission.WorldEpoch == BaseShotEpoch
                    && Features != null && Features.AdmissionOpen)
                    BaseShotResolved?.Invoke(new BaseShotResult(BaseShotReason.Accepted, BaseShotPoint, BaseShotStunned), BaseShotOrigin);
            }
            // El primer snapshot (incluida una entrada tardía) establece base, nunca reproduce un inicio.
            ulong windEpoch = NetWindWorld.ForRunner(Runner)?.Epoch ?? WindResultEpoch;
            if (_windResults.Observe(windEpoch, WindResultEpoch, WindResultVersion) && HasInputAuthority)
                WindResolved?.Invoke((WindReason)WindResultReason);
            if ((!HasInputAuthority && !_report) || _shownMagneticResult == MagneticResultVersion) return;
            _shownMagneticResult = MagneticResultVersion;
            if (_report && !HasStateAuthority) Debug.Log("[Magnetismo] cliente resultado jugador=" + Object.InputAuthority
                + " version=" + MagneticResultVersion + " motivo=" + (MagneticReason)MagneticResultReason);
            if (HasInputAuthority) MagnetismResolved?.Invoke((MagneticReason)MagneticResultReason);
        }

        /// <summary>Derribado: invalida solicitudes pendientes y bloquea habilidades e interacción (generación nueva).</summary>
        public void SetLifeActive(bool active)
        {
            _service?.SetActive(active);
            _interaction?.SetActive(active);
            ObserveDevicePlayer();
            // Relevo 2 R2-04: el dominio ya borró el foco; publicar el bloqueo incluso sin otro input.
            if (!active) { AwaitingActionRelease = true; ClearPresentation(); }
        }

        private void ClearPresentation()
        {
            TargetReason = (byte)TargetQueryReason.NoTarget;
            TargetObject = null;
            FocusObjective = 0;
            FocusDevicePiece = 0;
            FocusActionTarget = FocusActionGeneration = 0;
            FocusTrapAction = 0;
            FocusEnergyValue = 0;
            FocusWeaponPart = 0;
            FocusSaveStation = 0;
            FocusProgress = 0f;
            FocusActivated = false;
        }

        public override void Spawned()
        {
            _shownBaseShot = BaseShotVersion; // La entrada tardía establece base sin reproducir balas antiguas.
            _player = GetComponent<NetPlayer>();
            var scene = NetMissionWorld.Instance ? NetMissionWorld.Instance.gameObject.scene : gameObject.scene;
            _configurationValid = CampaignFeatureSceneConfig.TryResolve(scene, out _, out var profile, out string diagnostic);
            if (!_configurationValid) { Debug.LogError("[Campaña] " + diagnostic, this); return; }
            _requiresFeatures = profile.Ruleset == CampaignRuleset.D058;
            _device = NetMissionWorld.Instance && !profile.Uses(CampaignSystems.Equipment)
                ? DeviceAssemblySceneConfig.FindFor(NetMissionWorld.Instance.gameObject.scene) : null;
            if (!_reportChecked)
            {
                _reportChecked = true;
                foreach (string argument in System.Environment.GetCommandLineArgs())
                    if (argument == "-fracture-report") _report = true;
            }
            if (!HasStateAuthority) return;
            AwaitingActionRelease = true; // aparición/reentrada: no aceptar un botón mantenido desde la vida anterior
            NetPhysicsWorld world = NetPhysicsWorld.Instance;
            if (world == null || _push == null || _gravity == null)
            {
                Debug.LogError("[Red] NetAbilities requiere NetPhysicsWorld y los datos de empuje y gravedad.", this);
                return;
            }
            var player = new PlayerId(checked((ulong)Object.InputAuthority.PlayerId));
            CreateServices(player, world);
        }

        private void CreateServices(PlayerId player, NetPhysicsWorld world)
        {
            _baseShot = null;
            _service?.BindCampaign(null);
            _service = new AbilityService(player, world.World, _push, _gravity);
            _service.BindCampaign(Features);
            _service.SetDevicePermissions(DeviceSnapshot);
            _interaction = NetMissionWorld.Instance != null ? NetMissionWorld.Instance.CreateService(player) : null;
            _interaction?.BindCampaign(Features);
            _service.AbilityResolved += result =>
            {
                if (_report) Debug.Log("[Habilidad] jugador " + Object.InputAuthority + " → " + result.Reason + " objetivo " + result.Target);
            };
        }
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Features != null && Features.Profile.Uses(CampaignSystems.BossPermissions)) _interaction?.SetActive(false);
            _service?.BindCampaign(null);
        }

        internal void ResetForRestart()
        {
            if (!HasStateAuthority || _service == null) return;
            SetLifeActive(false);
            if (NetMissionState.Current) NetMissionState.Current.RemoveDevicePlayer(_service.State.Player);
            CreateServices(_service.State.Player, NetPhysicsWorld.Instance);
            SetLifeActive(false); // una pose inicial ocupada mantiene bloqueada también la generación nueva
            _sequence = 0;
            PreviousButtons = GetInput(out NetPlayerInput input) ? input.Buttons : default;
            PushReadyTick = GravityReadyTick = LastResultTick = 0;
            LastPushTarget = null;
            LastResultReason = 0;
            ClearPresentation();
        }

        private void SimulateMission(in NetPlayerInput input)
        {
            if (_interaction == null) return;
            ObserveDevicePlayer();
            Vector3 origin = transform.position + Vector3.up * _eyeHeight;
            Vector3 forward = Quaternion.Euler(_player.Pitch, _player.Yaw, 0f) * Vector3.forward;
            var step = new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime, SimulationSeconds());
            // E mantenida; el host mide el tiempo y el progreso (D-024). Sin E se cancela el progreso.
            var frame = new PlayerInputFrame(Vector2.zero, _player.Yaw, _player.Pitch, false, false, 0,
                interactHeld: input.Buttons.IsSet(NetPlayerInput.ButtonInteract));
            if (Features != null)
            {
                var command = new CommandId(_interaction.Player, checked(step.Tick + 1), _interaction.Generation);
                var context = new CampaignActionContext(input.RunId, input.WorldEpoch, command,
                    new Fracture.Contracts.EntityId(input.ActionTargetId), input.ActionTargetGeneration);
                _interaction.SimulateCampaign(frame, _interaction.Generation, origin, forward, step, context, input.DevicePickup);
            }
            else _interaction.Simulate(frame, _interaction.Generation, origin, forward, step, input.DevicePickup);
            IInteractable focus = _interaction.CurrentFocus;
            var actionTarget = focus as ICampaignActionTarget;
            FocusActionTarget = actionTarget?.ActionTargetId.Value ?? 0;
            FocusActionGeneration = actionTarget?.ActionTargetGeneration ?? 0;
            FocusEnergyValue = focus is EnergyPickup capsule && Features != null && Features.Profile.Uses(CampaignSystems.Energy)
                ? capsule.Amount : 0;
            FocusWeaponPart = focus is WeaponPartPickup part && Features != null && Features.Profile.Uses(CampaignSystems.Equipment)
                ? part.ActionTargetId.Value : 0;
            FocusSaveStation = focus is Fracture.Missions.SaveStation station && Features != null
                && Features.Profile.Uses(CampaignSystems.ManualSaves) ? station.ActionTargetId.Value : 0;
            FocusTrapAction = Features != null && Features.Profile.Uses(CampaignSystems.BossPermissions)
                && focus is Fracture.Physics.EnvironmentalTrap trap ? (byte)(trap.Armed ? 1 : 2) : (byte)0;
            FocusDevicePiece = focus is IDevicePieceInteractable piece ? piece.PieceId : 0;
            if (focus == null) { FocusObjective = 0; FocusProgress = 0f; FocusActivated = false; }
            else
            {
                ObjectiveSnapshot state = focus.GetState(_interaction.Player);
                FocusObjective = FocusDevicePiece != 0 ? 0 : (int)focus.Id.Value;
                FocusProgress = state.Progress;
                FocusActivated = state.IsActivated;
            }
            // Relevo A1 (D-017): NetMissionState evalúa la salida tras resolver todas las vidas en AfterTick.
        }
        private void ObserveDevicePlayer()
        {
            if (_interaction != null && NetMissionState.Current && NetMissionState.Current.Runner == Runner)
                NetMissionState.Current.ObserveDevicePlayer(_interaction.Player, _interaction.Generation, _interaction.IsActive);
        }

        // R-04: el host consulta lo mismo que validaría un disparo (habilidad elegida, alcance y capacidad).
        private void UpdateTarget(in NetPlayerInput input)
        {
            NetPhysicsWorld world = NetPhysicsWorld.Instance;
            // Relevo 2 R2-04: un jugador inactivo no puede volver a publicar una retícula válida.
            if (!_service.IsActive || world == null || !world.IsReady)
            { TargetReason = (byte)TargetQueryReason.NoTarget; TargetObject = null; return; }
            if (!input.TrySelection(out var selection) || !IsAbilityGranted(selection)
                || (selection != AbilityKind.Push && selection != AbilityKind.Gravity && selection != AbilityKind.Magnetism))
            { TargetReason = (byte)TargetQueryReason.NoTarget; TargetObject = null; return; }
            if (selection == AbilityKind.Magnetism)
            {
                GetMagnetismAim(out var magneticOrigin, out var magneticForward);
                var magneticTarget = NetMagnetismWorld.ForRunner(Runner)?.QueryHighlightTarget(magneticOrigin, magneticForward);
                TargetReason = (byte)TargetQueryReason.NoTarget;
                TargetObject = magneticTarget ? magneticTarget.GetComponent<NetworkObject>() : null;
                return;
            }
            AbilityData data = input.Buttons.IsSet(NetPlayerInput.ButtonGravity) ? _gravity : _push;
            Vector3 origin = transform.position + Vector3.up * _eyeHeight;
            Vector3 forward = Quaternion.Euler(_player.Pitch, _player.Yaw, 0f) * Vector3.forward;
            TargetQueryResult target = world.World.Query(new TargetQuery(origin, forward, data.Range, data.Capability));
            TargetReason = (byte)target.Reason;
            TargetObject = target.Reason == TargetQueryReason.Valid && target.Target is Component component
                ? component.GetComponent<NetworkObject>() : null;
        }

        // Tiempo en doble precisión a partir del tick (el float de SimulationTime pierde precisión). El tick
        // de Fusion (int) no se desborda en una partida de MVP; F3-02 pide un tick extendido por época.
        private double SimulationSeconds() => (double)Runner.Tick.Raw * Runner.DeltaTime;

        // El resultado conserva el EntityId aplicado. Resolverlo en este Runner, sin reutilizar la retícula
        // ni consultar otra vez la geometría. La lista se reutiliza y solo se recorre al aceptar Empuje.
        private NetworkObject ResolvePushTarget(Fracture.Contracts.EntityId target)
        {
            _pushTargetCandidates.Clear();
            Runner.GetAllNetworkObjects(_pushTargetCandidates);
            NetworkObject resolved = null;
            foreach (var candidate in _pushTargetCandidates)
            {
                if (!candidate || !candidate.IsValid) continue;
                var body = candidate.GetComponent<Fracture.Physics.ManipulableBody>();
                if (!body || body.Id != target) continue;
                resolved = candidate;
                break;
            }
            _pushTargetCandidates.Clear();
            return resolved;
        }

        public override void FixedUpdateNetwork()
        {
            if (Features != null && Features.Profile.Uses(CampaignSystems.Energy)) return;
            SimulateAuthority();
        }
        internal void ResolveResourceStep() => SimulateAuthority();
        private void SimulateAuthority()
        {
            if (!HasStateAuthority || _service == null || !Runner.IsForward) return;
            _service.BindCampaign(Features);
            var scope = Features;
            if (scope != null && scope.Profile.Uses(CampaignSystems.BossPermissions))
            {
                NetMissionState.Current.Progression?.SyncWorld();
                if (_baseShot == null)
                {
                    var scene = NetMissionWorld.Instance.gameObject.scene;
                    var shot = BaseShotSceneConfig.FindFor(scene);
                    if (!shot) return;
                    _baseShot = new BaseShotService(scope, _service.State.Player, shot.World, shot.Settings);
                }
            }
            _interaction?.BindCampaign(Features);
            _service.SetDevicePermissions(DeviceSnapshot);
            if (!NetNexusWorld.ForRunner(Runner))
                NetPhysicsWorld.Instance.StepOnce((ulong)Runner.Tick.Raw, Runner.DeltaTime, SimulationSeconds());
            bool hasInput = GetInput(out NetPlayerInput input);
            // Consumir también entradas bloqueadas: ningún botón en vuelo reaparece al volver a jugar.
            var previous = PreviousButtons;
            if (hasInput) PreviousButtons = input.Buttons;
            // Tras la victoria se bloquean habilidades e interacción; el mundo sigue simulándose (F3-02).
            if (NetMissionWorld.Instance != null && NetMissionWorld.Instance.IsHostReady
                && NetMissionWorld.Instance.Director.Snapshot.IsCompleted)
            {
                // Relevo 2 R2-04: no conservar la invitación de E ni el objetivo de la misión terminada.
                ClearPresentation();
                AwaitingActionRelease = true;
                return;
            }
            // Un tick sin entrada no es una frontera de juego: conserva bloqueo y botones previos; rearmar aquí
            // perdía el pulso Fire del tick siguiente (revisión de Codex de dd06e4e/fe8f1fd).
            if (!hasInput) { AwaitingActionRelease = NetWindInputPolicy.WaitingAfterMissingInput(AwaitingActionRelease); return; }
            NetLife life = GetComponent<NetLife>();
            if (!InputCanAct(input, life))
            { AwaitingActionRelease = true; ClearPresentation(); return; }
            if (scope != null && scope.Profile.Uses(CampaignSystems.Grenades))
            {
                bool blocked = NetWindInputPolicy.SkipActions(input, AwaitingActionRelease, out bool stillWaiting);
                AwaitingActionRelease = stillWaiting;
                if (!blocked && !(life && life.ShieldActive)) NetMissionState.Current.Grenades?.Submit(this, input, previous);
            }
            if (scope != null && scope.Profile.Uses(CampaignSystems.Equipment)
                && (!NetMissionState.Current.Equipment || !NetMissionState.Current.Equipment.Select(this, input)))
            { ClearPresentation(); return; }
            SimulateMission(input);
            _service.SetDevicePermissions(DeviceSnapshot);
            UpdateTarget(input);
            if (life && life.ShieldActive) { ClearPresentation(); return; }
            bool skip = NetWindInputPolicy.SkipActions(input, AwaitingActionRelease, out bool waiting);
            AwaitingActionRelease = waiting;
            if (skip) return;
            bool fire = input.Buttons.WasPressed(previous, NetPlayerInput.ButtonFire);
            bool remove = input.Buttons.WasPressed(previous, NetPlayerInput.ButtonMagneticRemove);
            bool reset = input.Buttons.WasPressed(previous, NetPlayerInput.ButtonMagneticReset);
            if (!input.TrySelection(out var selection))
            {
                if (fire || remove || reset) CompleteWind(WindReason.Invalid, NetWindWorld.ForRunner(Runner)?.Epoch ?? 0);
                return;
            }
            _resourceSelection = selection;
            if (selection == AbilityKind.Wind)
            {
                if (!fire) return;
                var wind = NetWindWorld.ForRunner(Runner);
                if (wind == null || !CanResolveWind(input)) { CompleteWind(WindReason.Unavailable, wind ? wind.Epoch : 0); return; }
                var windCommand = new CommandId(_service.State.Player, ++_sequence, _service.Generation);
                wind.Queue(this, input, scope?.Context(windCommand) ?? default);
                return;
            }
            if (selection == AbilityKind.Magnetism)
            {
                if (!(fire || remove || reset)) return;
                var magnetism = NetMagnetismWorld.ForRunner(Runner);
                if (!CanResolveAbility(input, AbilityKind.Magnetism) || magnetism == null) { CompleteMagnetism(MagneticReason.Unavailable); return; }
                var magneticCommand = new CommandId(_service.State.Player, ++_sequence, _service.Generation);
                magnetism.Queue(this, ++_magneticSequence, reset ? MagneticAction.Reset : remove ? MagneticAction.Remove : MagneticAction.Charge,
                    input.Buttons.IsSet(NetPlayerInput.ButtonMagneticNegative) ? MagneticPolarity.Negative : MagneticPolarity.Positive,
                    scope?.Context(magneticCommand) ?? default);
                if (reset) NetWindWorld.ForRunner(Runner)?.PrepareMagneticReset(this, input);
                return;
            }
            if (!fire) return;

            AbilityKind kind = selection;
            // El host fija origen y dirección con su pose replicada; el cliente no aporta posición.
            Vector3 origin = transform.position + Vector3.up * _eyeHeight;
            Vector3 forward = Quaternion.Euler(_player.Pitch, _player.Yaw, 0f) * Vector3.forward;
            var command = new CommandId(new PlayerId(checked((ulong)Object.InputAuthority.PlayerId)), ++_sequence, _service.Generation);
            var request = new AbilityRequest(command, kind, forward, context: Features?.Context(command) ?? default);
            var step = new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime, SimulationSeconds());
            if (kind == AbilityKind.BaseShot)
            {
                if (_baseShot == null) return;
                var shotResult = _baseShot.Fire(request.Context, _service.Generation, _service.IsActive, origin, forward, step);
                if (shotResult.Accepted)
                { BaseShotOrigin = origin; BaseShotPoint = shotResult.Point; BaseShotStunned = shotResult.Stunned; BaseShotEpoch = scope.WorldEpoch; ++BaseShotVersion; }
                return;
            }
            if (kind != AbilityKind.Push && kind != AbilityKind.Gravity)
            {
                if (CanResolveAbility(input, kind)) AdditionalAbilityRequested?.Invoke(kind, command.Sequence, step, origin, forward);
                return;
            }
            ActionResult result = _service.Simulate(request, origin, forward, step);
            LastResultReason = (byte)result.Reason;
            LastResultTick = Runner.Tick.Raw;
            if (kind == AbilityKind.Push && result.Accepted)
                LastPushTarget = ResolvePushTarget(result.Target);
            PushReadyTick = Mathf.RoundToInt((float)(_service.GetState(AbilityKind.Push).ReadyAt / Runner.DeltaTime));
            GravityReadyTick = Mathf.RoundToInt((float)(_service.GetState(AbilityKind.Gravity).ReadyAt / Runner.DeltaTime));
        }
    }
}
