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
    /// host (D-011/D-016/D-026); los clientes reciben el estado derribado. Reiniciar la misión (R 4 s) queda
    /// pendiente de la entrada tardía y el reinicio comunes (P-012/P-013).
    /// </summary>
    [RequireComponent(typeof(NetPlayer))]
    public sealed class NetLife : NetworkBehaviour
    {
        [SerializeField] private PlayerLifeData _lifeData;

        private NetPlayer _player;
        private NetAbilities _abilities;
        private PlayerLife _life;
        private RetryHold _retry;
        private PlayerId _id;
        private bool _targetAvailable = true;
        private bool _retryLocked; // tras un reinicio común, R debe soltarse antes de volver a contar
        private bool _report;
        private readonly PoseWorld _poseWorld = new PoseWorld();

        /// <summary>Avatares con vida en esta instancia (el host reinicia a todos a la vez).</summary>
        public static readonly System.Collections.Generic.List<NetLife> All = new System.Collections.Generic.List<NetLife>();

        [Networked] public NetworkBool Downed { get; set; }
        /// <summary>Segundos que lleva mantenida R (el compañero ve el aviso mientras se mantiene, D-028).</summary>
        [Networked] public float RetryHeldSeconds { get; set; }
        public bool IsDowned => Downed;
        public PlayerLifeState State => Downed ? PlayerLifeState.Downed : PlayerLifeState.Active;

        private sealed class PoseWorld : IPlayerPoseWorld
        {
            public bool IsPoseFree(PlayerId player, in Pose pose)
                => !UnityEngine.Physics.CheckCapsule(pose.position + Vector3.up * 0.5f, pose.position + Vector3.up * 1.5f, 0.45f,
                ~0, QueryTriggerInteraction.Ignore); // los volúmenes de checkpoint y salida son triggers: no bloquean
        }

        public override void Spawned()
        {
            All.Add(this);
            _player = GetComponent<NetPlayer>();
            _abilities = GetComponent<NetAbilities>();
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
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || _life == null) return;
            NetMissionWorld mission = NetMissionWorld.Instance;
            if (mission == null || !mission.IsHostReady) return;
            var step = new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime, (double)Runner.Tick.Raw * Runner.DeltaTime);
            bool completed = mission.Director.Snapshot.IsCompleted;
            bool retryHeld = GetInput(out NetPlayerInput input) && input.Buttons.IsSet(NetPlayerInput.ButtonRetry);
            if (_retryLocked)
            {
                if (!retryHeld) _retryLocked = false;
                retryHeld = false;
            }

            RefreshTargetAvailability(step.Time, completed);
            if (!completed)
            {
                ResolveDowning(step);
                TryRespawn(step, mission);
            }
            RetryAction action = _retry.Advance(retryHeld, step, completed);
            RetryHeldSeconds = (float)_retry.Snapshot.HeldSeconds;
            if (action == RetryAction.Checkpoint && !completed)
            {
                _life.RequestCheckpoint(step);
                TryRespawn(step, mission);
            }
            else if (action == RetryAction.RestartMission)
            {
                if (_report) Debug.Log("[Vida] jugador " + Object.InputAuthority + " reinicia la misión (D-028)");
                mission.RestartMission(step);
            }
        }

        /// <summary>Reinicio común: vuelve al checkpoint inicial de la misión nueva, con gracia como una reaparición.</summary>
        public void ResetForRestart(in SimulationStep step)
        {
            if (!HasStateAuthority || _life == null) return;
            _retryLocked = true;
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
            bool fallen = world != null && PlayerFallRules.HasFallen(center, world.PlayableBounds,
                System.Array.Empty<Bounds>(), _lifeData.MinimumHeight);
            if (fallen || caught) _life.TryDown(fallen ? PlayerDownedCause.Fall : PlayerDownedCause.Sentinel, step);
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
            // El origen del avatar está en el centro de la cápsula (1 m sobre los pies).
            var controller = GetComponent<NetworkCharacterController>();
            controller.Teleport(pose.position + Vector3.up * 1.1f, pose.rotation);
            controller.Velocity = Vector3.zero; // la reaparición no hereda el movimiento anterior
            foreach (SentinelController sentinel in NetSentinel.All)
                if (sentinel != null) sentinel.ForgetTarget(transform, step);
            _life.TryRespawn(checkpoint, generation, step);
        }

        private void OnLifeChanged(PlayerLifeSnapshot snapshot)
        {
            Downed = snapshot.State == PlayerLifeState.Downed;
            if (_abilities != null) _abilities.SetLifeActive(snapshot.State == PlayerLifeState.Active);
        }

        private void RefreshTargetAvailability(double now, bool completed)
        {
            bool available = _life.State == PlayerLifeState.Active && !_life.HasGrace(now) && !completed;
            if (available == _targetAvailable) return;
            _targetAvailable = available;
            foreach (SentinelController sentinel in NetSentinel.All)
                if (sentinel != null) sentinel.SetTargetAvailable(transform, available);
        }

        private bool _lastDowned;
        private bool _lastDownedKnown;

        public override void Despawned(NetworkRunner runner, bool hasState) => All.Remove(this);

        public override void Render()
        {
            if (_report && (!_lastDownedKnown || _lastDowned != Downed))
            {
                _lastDownedKnown = true;
                _lastDowned = Downed;
                Debug.Log("[Vida] " + (HasStateAuthority ? "host" : "cliente") + " jugador " + Object.InputAuthority + (Downed ? " DERRIBADO" : " activo") + " en " + transform.position.ToString("F1"));
            }
            // Derribado: avatar atenuado en todas las instancias.
            Renderer body = _player != null ? _player.GetComponentInChildren<Renderer>() : null;
            if (body == null) return;
            Color baseColor = Object.StateAuthority == Object.InputAuthority ? NetPlayer.HostColor : NetPlayer.ClientColor;
            body.material.color = Downed ? Color.Lerp(baseColor, Color.gray, 0.8f) : baseColor;
        }
    }
}
