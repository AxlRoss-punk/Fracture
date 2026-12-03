using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Missions
{
    [DisallowMultipleComponent]
    public sealed class MissionDirector : MonoBehaviour
    {
        [SerializeField] private MissionData _data;
        [SerializeField] private Stabilizer[] _stabilizers = new Stabilizer[0];
        [SerializeField] private ExitGate _exit;
        [SerializeField] private Checkpoint[] _checkpoints = new Checkpoint[0];
        [SerializeField] private BoxCollider _exitVolume;
        [Tooltip("A8: un único componente autoritativo por SourceId. Solo se enlazan en Offline/host.")]
        [SerializeField] private MonoBehaviour[] _milestoneSources = new MonoBehaviour[0];
        private ulong _epoch = 1;
        public bool UsesCollection => _data && _data.UsesCollection;
        public MissionMilestone[] Milestones => _data ? _data.Milestones : Array.Empty<MissionMilestone>();
        private MissionObjectives _objectives;
        private MissionSession _session;
        private readonly HashSet<PlayerId> _registeredPlayers = new HashSet<PlayerId>();
        public bool IsInitialized => _objectives != null;
        public MissionSnapshot Snapshot
        {
            get
            {
                MissionSnapshot objectives = _objectives?.Snapshot ?? default;
                return objectives.WithSession(
                    checked(objectives.Revision + (_session != null && _session.IsCompleted ? 1UL : 0UL)),
                    _session != null && _session.IsCompleted, _session?.MissionTime ?? 0d);
            }
        }
        public event Action<ObjectiveStateChanged> ObjectiveStateChanged;
        public event Action<MissionSnapshot> SnapshotChanged;
        public event Action<CheckpointReached> CheckpointReached;
        public event Action<MissionCompleted> MissionCompleted;
        public bool IsConfigured => _data && _data.IsValid && _exit && _exit.IsConfigured
            && _exit.enabled && _exit.gameObject.activeInHierarchy
            && _exitVolume && _exitVolume.enabled && _exitVolume.isTrigger && _exitVolume.gameObject.activeInHierarchy
            && ValidCheckpoints()
            && (UsesCollection ? ValidSources() : ValidStabilizers());

        private bool ValidStabilizers() => _stabilizers != null && _stabilizers.Length == 2
            && _stabilizers[0] && _stabilizers[1]
            && _stabilizers[0].IsConfigured && _stabilizers[1].IsConfigured
            && _stabilizers[0].enabled && _stabilizers[0].gameObject.activeInHierarchy
            && _stabilizers[1].enabled && _stabilizers[1].gameObject.activeInHierarchy
            && _stabilizers[0].Id != _stabilizers[1].Id
            && Contains(_data.FirstObjective) && Contains(_data.SecondObjective);

        private bool ValidSources()
        {
            if (_milestoneSources == null) return false;
            var ids = new HashSet<ObjectiveSourceId>();
            foreach (var component in _milestoneSources)
            {
                if (!component || !component.enabled || !component.gameObject.activeInHierarchy
                    || component.gameObject.scene != gameObject.scene || !(component is IMissionMilestoneSource source)
                    || !source.SourceId.IsValid || !ids.Add(source.SourceId)) return false;
            }
            foreach (var milestone in Milestones) if (!ids.Contains(milestone.Source)) return false;
            return true;
        }

        private bool Contains(ObjectiveId id) => _stabilizers[0].Id == id || _stabilizers[1].Id == id;

        private bool ValidCheckpoints()
        {
            if (_checkpoints == null || _checkpoints.Length == 0) return false;
            int initial = 0;
            for (int i = 0; i < _checkpoints.Length; ++i)
            {
                Checkpoint checkpoint = _checkpoints[i];
                if (!checkpoint || !checkpoint.IsConfigured) return false;
                if (checkpoint.IsInitial) ++initial;
                for (int j = 0; j < i; ++j) if (_checkpoints[j].Id == checkpoint.Id) return false;
            }
            return initial == 1;
        }

        /// <summary>Inicialización explícita por el conductor; no depende del orden de Awake.</summary>
        public void Initialize(double startedAt = 0d)
        {
            if (IsInitialized) return;
            if (!IsConfigured || (!UsesCollection && (_stabilizers[0].IsBound || _stabilizers[1].IsBound)))
                throw new InvalidOperationException("MissionDirector requiere datos, salida y checkpoints válidos; dos estabilizadores únicos o fuentes únicas de colección.");
            var spawns = new CheckpointSpawnSet[_checkpoints.Length];
            CheckpointId initial = default;
            for (int i = 0; i < spawns.Length; ++i)
            {
                spawns[i] = _checkpoints[i].CapturePoses();
                if (_checkpoints[i].IsInitial) initial = _checkpoints[i].Id;
            }
            _session = new MissionSession(initial, spawns, startedAt);
            _session.CheckpointReached += OnCheckpointReached;
            _session.MissionCompleted += OnCompleted;
            _objectives = UsesCollection ? new MissionObjectives(Milestones, _epoch)
                : new MissionObjectives(_data.FirstObjective, _data.SecondObjective, _data.HoldDuration, _epoch);
            _objectives.ObjectiveStateChanged += OnObjectiveChanged;
            _objectives.SnapshotChanged += OnSnapshotChanged;
            if (UsesCollection)
            {
                foreach (IMissionMilestoneSource source in _milestoneSources)
                { source.BeginMissionEpoch(_epoch); source.MilestoneValidated += OnMilestone; }
            }
            else foreach (Stabilizer stabilizer in _stabilizers) stabilizer.Bind(_objectives);
            OnSnapshotChanged(Snapshot);
        }

        public void RegisterPlayer(PlayerId player)
        {
            _session.RegisterPlayer(player);
            _registeredPlayers.Add(player);
        }

        public void UnregisterPlayer(PlayerId player)
        {
            _session?.UnregisterPlayer(player);
            _registeredPlayers.Remove(player);
            _objectives?.UnregisterPlayer(player);
        }

        /// <summary>
        /// Reinicio de misión (D-028): objetivos a cero, salida cerrada, sesión y checkpoints nuevos (todos en el
        /// inicial). Conserva a los jugadores registrados. El conductor restaura el mundo (cuerpos, enemigos, poses).
        /// </summary>
        public void RestartMission(double startedAt = 0d)
        {
            if (!IsInitialized) throw new InvalidOperationException("Inicializar antes de reiniciar.");
            // Relevo A5: la sesión nueva descuenta su propia época, no el tiempo del runner anterior al reinicio.
            if (double.IsNaN(startedAt) || double.IsInfinity(startedAt) || startedAt < 0d)
                throw new ArgumentOutOfRangeException(nameof(startedAt));
            _session.CheckpointReached -= OnCheckpointReached;
            _session.MissionCompleted -= OnCompleted;
            _objectives.ObjectiveStateChanged -= OnObjectiveChanged;
            _objectives.SnapshotChanged -= OnSnapshotChanged;
            UnbindSources();
            if (!UsesCollection) foreach (Stabilizer stabilizer in _stabilizers) stabilizer.Bind(null);
            _epoch = checked(_epoch + 1);
            _session = null;
            _objectives = null;
            Initialize(startedAt);
            foreach (PlayerId player in _registeredPlayers) _session.RegisterPlayer(player);
        }
        public CheckpointId GetCheckpoint(PlayerId player) => _session?.GetCheckpoint(player) ?? default;
        public bool CanRestoreObjectives(ulong[] activated) => _objectives != null && _objectives.CanRestore(activated);
        public void RestoreObjectives(ulong[] activated)
        {
            if (_objectives == null) throw new InvalidOperationException("Misión no inicializada.");
            _objectives.Restore(activated);
        }
        public bool TryGetRespawnPose(PlayerId player, IPlayerPoseWorld world, out Pose pose, out CheckpointId checkpoint)
            => _session.TryGetRespawnPose(player, world, out pose, out checkpoint);
        public void EndStep(in SimulationStep step, bool commitMilestones = true)
        {
            if (commitMilestones) CommitMilestones(step);
            _objectives?.EndStep(step);
            _session?.Advance(step);
        }
        public void CommitMilestones(in SimulationStep step, bool restarting = false)
            => _objectives?.FlushValidated(step, restarting);
        public void EvaluatePlayer(PlayerId player, PlayerLifeState state, Vector3 center, in SimulationStep step)
        {
            if (_session == null || _session.IsCompleted) return;
            bool active = state == PlayerLifeState.Active;
            foreach (Checkpoint checkpoint in _checkpoints)
                _session.ObserveCheckpoint(player, checkpoint.Id, checkpoint.Contains(center), active, step);
            _session.TryComplete(player, active, _exitVolume.enabled && _exitVolume.gameObject.activeInHierarchy
                && Checkpoint.Contains(_exitVolume, center), Snapshot.ExitOpen && _exit.IsOpen, step);
        }
        private void OnCheckpointReached(CheckpointReached change) => CheckpointReached?.Invoke(change);
        private void OnCompleted(MissionCompleted change)
        {
            _objectives.Complete();
            OnSnapshotChanged(Snapshot);
            MissionCompleted?.Invoke(change);
        }
        private void OnObjectiveChanged(ObjectiveStateChanged change) => ObjectiveStateChanged?.Invoke(change);
        private void OnMilestone(ValidatedMilestone signal) => _objectives?.QueueValidated(signal);
        private void UnbindSources()
        {
            if (_milestoneSources == null) return;
            foreach (var component in _milestoneSources)
                if (component is IMissionMilestoneSource source) source.MilestoneValidated -= OnMilestone;
        }
        private void OnSnapshotChanged(MissionSnapshot snapshot)
        {
            if (!UsesCollection) foreach (Stabilizer stabilizer in _stabilizers)
                if (stabilizer) stabilizer.Present(stabilizer.Id == snapshot.First.Id ? snapshot.First : snapshot.Second);
            if (_exit) _exit.SetOpen(snapshot.ExitOpen);
            SnapshotChanged?.Invoke(Snapshot);
        }

        /// <summary>Suscribir y entregar el estado actual sin reproducir transiciones históricas.</summary>
        public void Subscribe(Action<MissionSnapshot> listener)
        {
            if (listener == null) throw new ArgumentNullException(nameof(listener));
            if (!IsInitialized) throw new InvalidOperationException("Inicializar antes de enlazar el HUD.");
            SnapshotChanged += listener;
            listener(Snapshot);
        }
        public void Unsubscribe(Action<MissionSnapshot> listener) => SnapshotChanged -= listener;

        private void OnDestroy()
        {
            if (_session != null)
            {
                _session.CheckpointReached -= OnCheckpointReached;
                _session.MissionCompleted -= OnCompleted;
            }
            if (_objectives == null) return;
            UnbindSources();
            _objectives.ObjectiveStateChanged -= OnObjectiveChanged;
            _objectives.SnapshotChanged -= OnSnapshotChanged;
            foreach (Stabilizer stabilizer in _stabilizers)
                if (stabilizer) stabilizer.Bind(null);
        }
    }
}
