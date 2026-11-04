using System;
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
        private MissionObjectives _objectives;
        public bool IsInitialized => _objectives != null;
        public MissionSnapshot Snapshot => _objectives?.Snapshot ?? default;
        public event Action<ObjectiveStateChanged> ObjectiveStateChanged;
        public event Action<MissionSnapshot> SnapshotChanged;
        public bool IsConfigured => _data && _data.IsValid && _exit && _exit.IsConfigured
            && _stabilizers != null && _stabilizers.Length == 2
            && _stabilizers[0] && _stabilizers[1]
            && _stabilizers[0].IsConfigured && _stabilizers[1].IsConfigured
            && _stabilizers[0].Id != _stabilizers[1].Id
            && Contains(_data.FirstObjective) && Contains(_data.SecondObjective);

        private bool Contains(ObjectiveId id) => _stabilizers[0].Id == id || _stabilizers[1].Id == id;

        /// <summary>Inicialización explícita por el conductor; no depende del orden de Awake.</summary>
        public void Initialize()
        {
            if (IsInitialized) return;
            if (!IsConfigured || _stabilizers[0].IsBound || _stabilizers[1].IsBound)
                throw new InvalidOperationException("MissionDirector requiere datos, dos estabilizadores únicos y salida válidos.");
            _objectives = new MissionObjectives(_data.FirstObjective, _data.SecondObjective, _data.HoldDuration);
            _objectives.ObjectiveStateChanged += OnObjectiveChanged;
            _objectives.SnapshotChanged += OnSnapshotChanged;
            foreach (Stabilizer stabilizer in _stabilizers) stabilizer.Bind(_objectives);
            OnSnapshotChanged(Snapshot);
        }

        public void EndStep(in SimulationStep step) => _objectives?.EndStep(step);
        private void OnObjectiveChanged(ObjectiveStateChanged change) => ObjectiveStateChanged?.Invoke(change);
        private void OnSnapshotChanged(MissionSnapshot snapshot)
        {
            foreach (Stabilizer stabilizer in _stabilizers)
                if (stabilizer) stabilizer.Present(stabilizer.Id == snapshot.First.Id ? snapshot.First : snapshot.Second);
            if (_exit) _exit.SetOpen(snapshot.ExitOpen);
            SnapshotChanged?.Invoke(snapshot);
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
            if (_objectives == null) return;
            _objectives.ObjectiveStateChanged -= OnObjectiveChanged;
            _objectives.SnapshotChanged -= OnSnapshotChanged;
            foreach (Stabilizer stabilizer in _stabilizers)
                if (stabilizer) stabilizer.Bind(null);
        }
    }
}
