using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Vida de un jugador en red (F3-06c): derribo por Centinela o caída, reaparición en el checkpoint y R
    /// (mantener 1,5 s = volver al checkpoint). Reutiliza PlayerLife y RetryHold del MVP, que solo ejecuta el
    /// host (D-011/D-016/D-026); los clientes reciben el estado derribado. R 4 s reinicia la misión común (D-028).
    /// </summary>
    [RequireComponent(typeof(NetPlayer))]
    public sealed class NetLife : NetworkBehaviour
    {
        [SerializeField] private PlayerLifeData _lifeData;

        private NetPlayer _player;
        private NetAbilities _abilities;
        private PlayerLife _life;
        private PlayerHealthRules _health;
        private PlayerHealthSceneConfig _healthConfig;
        public PlayerShieldRules ShieldRules { get; private set; }
        [Networked] public NetworkBool ShieldAvailable { get; set; }
        [Networked] public NetworkBool ShieldActive { get; set; }
        [Networked] public int ShieldCharges { get; set; }
        [Networked] public int ShieldMaximum { get; set; }
        [Networked] public ulong ShieldRevision { get; set; }
        public PlayerShieldSnapshot ShieldSnapshot => new PlayerShieldSnapshot(ShieldAvailable, ShieldActive, ShieldCharges, ShieldMaximum, ShieldRevision);
        private Fracture.UI.PlayerShieldView _shieldView;
        public event System.Action ShieldChanged;
        private void PublishShield(PlayerShieldSnapshot snapshot)
        {
            ShieldAvailable = snapshot.Available; ShieldActive = snapshot.Active;
            ShieldCharges = snapshot.Charges; ShieldMaximum = snapshot.Maximum; ShieldRevision = snapshot.Revision;
        }
        internal void StepShield(in SimulationStep step)
        {
            if (!HasStateAuthority || !Runner.IsForward || ShieldRules == null) return;
            var owner = NetMissionState.Current;
            bool context = _player.CampaignReady && _life.State == PlayerLifeState.Active
                && owner && owner.Runner == Runner && !owner.Completed
                && owner.Features.AdmissionOpen && (!owner.Saves || !owner.Saves.BlocksGameplay);
            // Un tick sin entrada del cliente no es una frontera de juego (como NetAbilities): conserva el
            // escudo alzado; un cambio de vida/misión/guardado lo baja igualmente. QBeam-06 2P cliente.
            if (!GetInput(out NetPlayerInput input)) { if (!context) ShieldRules.Lower(); return; }
            bool valid = context && input.Capturing && input.MatchesContext(LifeGeneration, _player.CampaignEpoch)
                && owner.AcceptsFeatures(input);
            ShieldRules.ObserveInput(input.Buttons.IsSet(NetPlayerInput.ButtonShield), valid, input.ShieldSample);
        }
        internal void ResolveBeam(SentinelController source, GuardianBeamSnapshot pulse, in SimulationStep step)
        {
            var owner = NetMissionState.Current;
            if (!HasStateAuthority || !Runner.IsForward || _health == null || !_player.CampaignReady
                || _life.State != PlayerLifeState.Active || !owner || owner.Runner != Runner || owner.Completed
                || !owner.Features.AdmissionOpen || (owner.Saves && owner.Saves.BlocksGameplay)) return;
            // El primer impacto consume el pulso incluso si la zona lo bloquea; no llega al escudo/salud.
            var capsule = GetComponent<CharacterController>();
            if (source.BeamSafeZones.Contains(capsule ? capsule.bounds.center : transform.position)) return;
            var settings = source.Data.BeamSettings;
            var forward = Quaternion.Euler(_player.Pitch, _player.Yaw, 0) * Vector3.forward;
            _health.Beam(source.Id.Value, settings.Damage, settings.PulseInterval, step.Time, _life.HasGrace(step.Time),
                ShieldRules, forward, -pulse.Direction);
        }
        public PlayerHealthRules HealthRules => _health;
        [Networked] public NetworkBool HealthEnabled { get; set; }
        [Networked] public float Health { get; set; }
        [Networked] public float MaximumHealth { get; set; }
        [Networked] public ulong HealthRevision { get; set; }
        [Networked] public PlayerDamageCause DamageCause { get; set; }
        [Networked] public float InvulnerableUntil { get; set; }
        public event System.Action HealthChanged;
        public PlayerHealthSnapshot HealthSnapshot => new PlayerHealthSnapshot(
            new PlayerId(checked((ulong)Object.InputAuthority.PlayerId)), Health, MaximumHealth, HealthRevision, DamageCause, InvulnerableUntil);
        internal void InitializeHealth(PlayerHealthSceneConfig config)
        {
            if (!HasStateAuthority || _health != null) return;
            config.Data.ValidateLife(_lifeData); _healthConfig = config;
            if (_life == null || _retry == null || !_player || !_abilities || !_abilities.IsHostInitialized)
                throw new System.ArgumentException("Avatar Health sin vida, entrada o habilidades de autoridad inicializadas.");
            var carry = FusionCampaignAdapter.ForRunner(Runner)?.Health;
            var role = Object.InputAuthority == Runner.LocalPlayer ? CampaignPlayerRole.Host : CampaignPlayerRole.Companion;
            var owner = NetMissionState.Current;
            if (carry != null) carry.Enter(owner.Features.RunId);
            if (carry != null)
            {
                _life.InvalidateGeneration(carry.Generation(role));
                carry.ObserveGeneration(role, _life.Generation);
                _life.SnapshotChanged += snapshot => carry.ObserveGeneration(role, snapshot.Generation);
            }
            _health = new PlayerHealthRules(_id, config.Settings, carry?.Get(role, config.Settings.Maximum));
            _health.Changed += snapshot => carry?.Observe(role, snapshot.Health);
            _health.Changed += PublishHealth; HealthEnabled = true;
            ShieldRules = PlayerShieldSceneConfig.Resolve(config.gameObject.scene);
            if (ShieldRules != null) { ShieldRules.Changed += PublishShield; PublishShield(ShieldRules.Snapshot); }
            if (_health.Snapshot.Health <= 0)
                _life.TryDown(PlayerDownedCause.Fall, new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime, (double)Runner.Tick.Raw * Runner.DeltaTime));
            PublishHealth(_health.Snapshot);
            OnLifeChanged(_life.Snapshot);
        }
        private void PublishHealth(PlayerHealthSnapshot snapshot)
        {
            Health = snapshot.Health; MaximumHealth = snapshot.Maximum; HealthRevision = snapshot.Revision;
            DamageCause = snapshot.Cause; InvulnerableUntil = (float)snapshot.InvulnerableUntil;
        }
        internal void ResolveHealthDamage(in SimulationStep step)
        {
            if (!HasStateAuthority || !Runner.IsForward || _health == null || !_player.CampaignReady
                || _life.State != PlayerLifeState.Active || NetMissionWorld.Instance.Director.Snapshot.IsCompleted) return;
            bool grace = _life.HasGrace(step.Time);
            foreach (var sentinel in NetSentinel.All)
                if (sentinel && sentinel.GetComponent<NetSentinel>().Runner == Runner && sentinel.CanCatchTarget(transform, transform.position))
                    _health.Capture(sentinel.Id.Value, step.Time, grace);
            var world = NetPhysicsWorld.Instance;
            if (world && world.HasFallen(transform.position, _lifeData.MinimumHeight))
                _health.Damage(1, PlayerDamageCause.Void, _health.Snapshot.Maximum, 1, step.Time, grace);
            _healthConfig.Sample(_health, transform.position, step.Time, grace);
            if (_health.Snapshot.Health <= 0) _life.TryDown(_health.Snapshot.Cause == PlayerDamageCause.Sentinel
                ? PlayerDownedCause.Sentinel : PlayerDownedCause.Fall, step);
        }
        internal void ResolveHealthRespawn(in SimulationStep step)
        {
            if (!HasStateAuthority || !Runner.IsForward || _health == null || !_player.CampaignReady) return;
            var mission = NetMissionWorld.Instance;
            bool completed = mission.Director.Snapshot.IsCompleted;
            bool prepared = _hasNexusRetry && _nexusRetryTick == step.Tick;
            var action = prepared ? _nexusRetry : AdvanceRetryInput(step, completed);
            if (!completed && action == RetryAction.Checkpoint && _life.State == PlayerLifeState.Active && _health.Snapshot.Health > 0)
                _life.RequestActiveCheckpoint(step);
            if (!completed) TryRespawn(step, mission);
        }
        private RetryHold _retry;
        private PlayerId _id;
        private bool _retryLocked; // tras un reinicio común, R debe soltarse antes de volver a contar
        private bool _report;
        private bool _hasNexusRetry;
        private ulong _nexusRetryTick;
        private RetryAction _nexusRetry;
        private readonly PoseWorld _poseWorld = new PoseWorld();

        /// <summary>Avatares con vida en esta instancia (el host reinicia a todos a la vez).</summary>
        public static readonly System.Collections.Generic.List<NetLife> All = new System.Collections.Generic.List<NetLife>();

        [Networked] public NetworkBool Downed { get; set; }
        /// <summary>R-03: instantes de la vida del host (segundos de simulación = tick × delta) para el HUD.</summary>
        [Networked] public float RespawnAt { get; set; }
        [Networked] public float GraceUntil { get; set; }
        [Networked] public NetworkBool RespawnBlocked { get; set; }
        [Networked] public int LifeGeneration { get; set; }
        public float CheckpointHold => _lifeData != null ? _lifeData.CheckpointHold : 1.5f;
        public float RestartHold => _lifeData != null ? _lifeData.RestartHold : 4f;
        /// <summary>Segundos que lleva mantenida R (el compañero ve el aviso mientras se mantiene, D-028).</summary>
        [Networked] public float RetryHeldSeconds { get; set; }
        public bool IsDowned => Downed;
        public PlayerLifeState State => Downed ? PlayerLifeState.Downed : PlayerLifeState.Active;
        internal bool IsHostInitialized => _life != null && _retry != null;

        private sealed class PoseWorld : IPlayerPoseWorld
        {
            public Transform Player;
            public bool IsPoseFree(PlayerId player, in Pose pose)
                // Relevo A2 (D-016): Avatar_Red tiene altura 2, radio 0,5 y se coloca a 1,1 m de los pies.
                => NetSpawnSelection.IsFreeForPlayer(pose, Player); // la cápsula propia no bloquea su pose actual
        }

        public override void Spawned()
        {
            All.Add(this);
            _player = GetComponent<NetPlayer>();
            _retryLocked = _player.CampaignEpoch > 0;
            _abilities = GetComponent<NetAbilities>();
            _poseWorld.Player = transform;
            _report = Application.isEditor;
            foreach (string argument in System.Environment.GetCommandLineArgs())
                if (argument == "-fracture-report") _report = true;
            if (!HasStateAuthority) return;
            if (_lifeData == null || !_lifeData.IsValid)
            {
                Debug.LogError("[Red] NetLife requiere PlayerLifeData válido.", this);
                return;
            }
            _id = new PlayerId(checked((ulong)Object.InputAuthority.PlayerId));
            _life = new PlayerLife(_id, _lifeData.DownedDuration, _lifeData.GraceDuration);
            _retry = new RetryHold(_lifeData.CheckpointHold, _lifeData.RestartHold);
            _life.SnapshotChanged += OnLifeChanged;
            _life.PlayerDowned += change => { if (_report) Debug.Log("[Vida] jugador " + Object.InputAuthority + " derribado por " + change.Cause); };
            _life.PlayerRespawned += change => { if (_report) Debug.Log("[Vida] jugador " + Object.InputAuthority + " reaparece en el checkpoint " + change.Checkpoint); };
            var mission = NetMissionState.Current;
            if (mission && mission.Runner == Runner && mission.Saves && mission.Saves.HasRestoredAnchor)
                _life.RestoreSafe((double)Runner.Tick.Raw * Runner.DeltaTime);
        }

        // Relevo A1 (D-017): el coordinador llama después de todos los movimientos y del Centinela.
        internal void ResolveAfterTick(in SimulationStep step)
        {
            if (!HasStateAuthority || _life == null) return;
            NetMissionWorld mission = NetMissionWorld.Instance;
            if (mission == null || !mission.IsHostReady) return;
            var saveMission = NetMissionState.Current;
            if (saveMission && saveMission.Runner == Runner && saveMission.Saves && saveMission.Saves.BlocksGameplay) return;
            if (mission.IsRestarting) return; // F3-08d: el otro avatar no procesa R ni derribos en el tick restaurado.
            bool completed = mission.Director.Snapshot.IsCompleted;
            if (!_player.CampaignReady) return;
            bool prepared = _hasNexusRetry && _nexusRetryTick == step.Tick;
            // Conservar la validación de la entrada contra la generación ANTERIOR a una reaparición.
            bool held = !prepared && ReadRetryHeld();
            if (!completed)
            {
                ResolveDowning(step);
                TryRespawn(step, mission);
            }
            RetryAction action = prepared ? _nexusRetry : AdvanceRetryHeld(held, step, completed);
            if (action == RetryAction.Checkpoint && !completed)
            {
                _life.RequestCheckpoint(step);
                TryRespawn(step, mission);
            }
            else if (action == RetryAction.RestartMission)
                RequestFullRestart(step, mission);
        }

        // Solo el conductor N3 llama antes de sus acciones; ResolveAfterTick conserva el orden de vida/checkpoint.
        internal void PrepareNexusRetry(in SimulationStep step)
        {
            var mission = NetMissionWorld.Instance;
            if (!HasStateAuthority || _life == null || !_player.CampaignReady || !mission || !mission.IsHostReady
                || mission.IsRestarting || (_hasNexusRetry && _nexusRetryTick == step.Tick)) return;
            _hasNexusRetry = true; _nexusRetryTick = step.Tick;
            _nexusRetry = AdvanceRetryInput(step, mission.Director.Snapshot.IsCompleted);
            if (_nexusRetry != RetryAction.RestartMission) return;
            _nexusRetry = RetryAction.None; RequestFullRestart(step, mission);
        }
        private RetryAction AdvanceRetryInput(in SimulationStep step, bool completed)
            => AdvanceRetryHeld(ReadRetryHeld(), step, completed);
        private bool ReadRetryHeld()
        {
            bool current = GetInput(out NetPlayerInput input) && input.MatchesContext(LifeGeneration, _player.CampaignEpoch)
                && (NetMissionState.Current == null || NetMissionState.Current.Runner != Runner
                    || NetMissionState.Current.AcceptsFeatures(input));
            bool held = current && input.Buttons.IsSet(NetPlayerInput.ButtonRetry);
            return RetryHold.FilterAfterLoad(ref _retryLocked, held, current);
        }
        private RetryAction AdvanceRetryHeld(bool held, in SimulationStep step, bool completed)
        {
            RetryAction action = _retry.Advance(held, step, completed);
            RetryHeldSeconds = (float)_retry.Snapshot.HeldSeconds; return action;
        }
        private void RequestFullRestart(in SimulationStep step, NetMissionWorld mission)
        {
            if (_report) Debug.Log("[Vida] jugador " + Object.InputAuthority + " reinicia la misión (D-028)");
            var campaign = FusionCampaignAdapter.ForRunner(Runner);
            if (campaign == null || !campaign.RequestRestart(step)) mission.RestartMission(step);
        }

        /// <summary>Reinicio común: vuelve al checkpoint inicial de la misión nueva, con gracia como una reaparición.</summary>
        public void ResetForRestart(in SimulationStep step)
        {
            if (!HasStateAuthority || _life == null) return;
            _retryLocked = true;
            _retry = new RetryHold(_lifeData.CheckpointHold, _lifeData.RestartHold);
            RetryHeldSeconds = 0f;
            _abilities?.ResetForRestart();
            NetMissionWorld mission = NetMissionWorld.Instance;
            _life.RequestCheckpoint(step);
            TryRespawn(step, mission);
        }

        private void ResolveDowning(in SimulationStep step)
        {
            if (_life.State != PlayerLifeState.Active) return;
            Vector3 center = transform.position;
            bool caught = false;
            if (!_life.HasGrace(step.Time))
                foreach (SentinelController sentinel in NetSentinel.All)
                    if (sentinel != null && sentinel.CanCatchTarget(transform, center)) { caught = true; break; }
            NetPhysicsWorld world = NetPhysicsWorld.Instance;
            bool fallen = world != null && world.HasFallen(center, _lifeData.MinimumHeight);
            if (fallen || caught) _life.TryDown(fallen ? PlayerDownedCause.Fall : PlayerDownedCause.Sentinel, step);
        }
        public void RestorePlayer(Pose pose, double now)
        {
            if (!HasStateAuthority || _life == null || !NetSpawnSelection.IsFreeForPlayer(pose, transform))
                throw new System.InvalidOperationException("Avatar o pose de restauración no disponibles.");
            var controller = GetComponent<NetworkCharacterController>();
            controller.Teleport(NetSpawnSelection.AvatarPosition(pose), pose.rotation);
            controller.Velocity = Vector3.zero; controller.Grounded = false;
            _player.ResetOrientation(pose.rotation.eulerAngles.y); _retryLocked = true;
            _player.RefillStamina(); // D-064
            _life.RestoreSafe(now);
            _health?.Restore(false, now);
            ShieldRules?.Restore();
            ResetBeams();
        }

        private void TryRespawn(in SimulationStep step, NetMissionWorld mission)
        {
            if (!_life.CanRespawn(step)) return;
            if (!mission.Director.TryGetRespawnPose(_id, _poseWorld, out Pose pose, out CheckpointId checkpoint))
            {
                _life.SetRespawnBlocked(true);
                return;
            }
            ulong generation = _life.Generation;
            // El origen del avatar está en el centro de la cápsula (1,1 m sobre los pies).
            var controller = GetComponent<NetworkCharacterController>();
            controller.Teleport(NetSpawnSelection.AvatarPosition(pose), pose.rotation);
            controller.Velocity = Vector3.zero; // la reaparición no hereda el movimiento anterior
            controller.Grounded = false; // F5-fix8: ni el apoyo de la pose anterior (como FpsMotor.Relocate)
            _player.ResetOrientation(pose.rotation.eulerAngles.y);
            _player.RefillStamina(); // D-064
            foreach (SentinelController sentinel in NetSentinel.All)
                if (sentinel != null) sentinel.ForgetTarget(transform, step);
            _life.TryRespawn(checkpoint, generation, step);
            ShieldRules?.Restore();
            ResetBeams();
            if (_health != null && _health.Snapshot.Health <= 0) _health.Restore(true, step.Time);
        }

        private void OnLifeChanged(PlayerLifeSnapshot snapshot)
        {
            Downed = snapshot.State == PlayerLifeState.Downed;
            if (Downed) ShieldRules?.Lower();
            RespawnAt = (float)snapshot.RespawnAt;
            GraceUntil = (float)snapshot.GraceUntil;
            RespawnBlocked = snapshot.RespawnBlocked;
            LifeGeneration = (int)snapshot.Generation;
            if (_abilities != null) _abilities.SetLifeActive(snapshot.State == PlayerLifeState.Active);
        }
        private void ResetBeams()
        {
            var step = new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime, Runner.Tick.Raw * (double)Runner.DeltaTime);
            foreach (var sentinel in NetSentinel.All)
                if (sentinel && sentinel.GetComponent<NetSentinel>().Runner == Runner) sentinel.ResetBeam(step);
        }

        // Relevo A3 (D-026): se consulta para cada Centinela, también si acaba de recrearse en un reinicio.
        internal bool IsTargetAvailable(double now, bool completed)
            => _player != null && _player.CampaignReady && _life != null && _life.State == PlayerLifeState.Active
                && !_life.HasGrace(now) && !completed
                && (!NetMissionState.Current || !NetMissionState.Current.Saves || !NetMissionState.Current.Saves.BlocksGameplay);

        private bool _lastDowned;
        private bool _lastDownedKnown;

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            All.Remove(this);
            if (ShieldRules != null) ShieldRules.Changed -= PublishShield;
            if (_shieldView) _shieldView.Present(default);
        }

        public override void Render()
        {
            if (ShieldAvailable)
            {
                if (!_shieldView) _shieldView = GetComponent<Fracture.UI.PlayerShieldView>() ?? gameObject.AddComponent<Fracture.UI.PlayerShieldView>();
                _shieldView.SetDirection(Quaternion.Euler(_player.Pitch, _player.Yaw, 0) * Vector3.forward);
                _shieldView.Present(ShieldSnapshot);
            }
            else if (_shieldView) _shieldView.Present(default);
            if (_shownShieldRevision != ShieldRevision)
            { _shownShieldRevision = ShieldRevision; ShieldChanged?.Invoke(); }
            if (HealthEnabled && (_shownHealthRevision != HealthRevision || _shownHealthDowned != (bool)Downed))
            { _shownHealthRevision = HealthRevision; _shownHealthDowned = Downed; HealthChanged?.Invoke(); }
            if (_report && (!_lastDownedKnown || _lastDowned != Downed))
            {
                _lastDownedKnown = true;
                _lastDowned = Downed;
                Debug.Log("[Vida] " + (HasStateAuthority ? "host" : "cliente") + " jugador " + Object.InputAuthority + (Downed ? " DERRIBADO" : " activo") + " en " + transform.position.ToString("F1"));
            }
            // Derribado: avatar atenuado en todas las instancias.
            if (_player != null && _player.TryGetComponent(out HeroAvatarVisual hero)) hero.SetDowned(Downed);
            Renderer body = _player != null ? _player.GetComponentInChildren<Renderer>() : null;
            if (body == null) return;
            Color baseColor = Object.StateAuthority == Object.InputAuthority ? NetPlayer.HostColor : NetPlayer.ClientColor;
            body.material.color = Downed ? Color.Lerp(baseColor, Color.gray, 0.8f) : baseColor;
        }
        private ulong _shownHealthRevision;
        private ulong _shownShieldRevision;
        private bool _shownHealthDowned;
    }
}
