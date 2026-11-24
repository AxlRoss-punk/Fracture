using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Missions
{
    [DisallowMultipleComponent]
    public sealed class NexusEncounter : MonoBehaviour, IMissionMilestoneSource, INexusStateSource
    {
        [SerializeField] private NexusData _data;
        private object _writer;
        private ulong _epoch;
        private NexusRules _rules;
        private NexusSnapshot _presented;
        private NexusReplica _replica = new NexusReplica();
        public NexusData Data => _data;
        public bool IsConfigured => isActiveAndEnabled && _data && _data.IsValid;
        public ObjectiveSourceId SourceId => _data ? _data.Source : default;
        public bool HasSnapshot { get; private set; }
        public NexusSnapshot Snapshot => _rules != null ? _rules.Snapshot : _presented;
        public event Action<ValidatedMilestone> MilestoneValidated;
        public event Action<NexusSnapshot> SnapshotChanged;
        public bool Acquire(object writer, float delta)
        {
            if (writer == null || !IsConfigured || (_writer != null && !ReferenceEquals(_writer, writer))) return false;
            if (_writer != null) return true;
            NexusRules rules;
            try { rules = new NexusRules(_data.Settings, delta, _epoch == 0 ? 1 : _epoch); }
            catch (ArgumentException) { return false; }
            catch (OverflowException) { return false; }
            _writer = writer; _rules = rules;
            HasSnapshot = true; SnapshotChanged?.Invoke(Snapshot); return true;
        }
        public void Release(object writer)
        { if (!ReferenceEquals(_writer, writer)) return; _writer = null; _rules = null; HasSnapshot = false; }
        public void BeginMissionEpoch(ulong epoch)
        {
            if (epoch == 0 || epoch < _epoch) throw new ArgumentOutOfRangeException(nameof(epoch));
            _epoch = epoch;
            if (_rules == null) return;
            _rules.Reset(epoch); HasSnapshot = true; SnapshotChanged?.Invoke(Snapshot);
        }
        public bool Step(object writer, ulong tick, in NexusSafety safety, IReadOnlyList<NexusGrateSample> grates,
            IReadOnlyList<NexusImpactSample> impacts, Vector3 counterweight, bool restarting = false)
        {
            if (!ReferenceEquals(writer, _writer) || _rules == null || !_rules.Step(tick, safety, grates, impacts, counterweight, restarting)) return false;
            if (_rules.CoolingReached) MilestoneValidated?.Invoke(new ValidatedMilestone(_data.Cooling, SourceId, Snapshot.Epoch, tick));
            if (_rules.StoppedReached) MilestoneValidated?.Invoke(new ValidatedMilestone(_data.Stopped, SourceId, Snapshot.Epoch, tick));
            SnapshotChanged?.Invoke(Snapshot); return true;
        }
        public bool Present(NexusSnapshot snapshot)
        {
            if (_writer != null || !_replica.TryApply(snapshot)) return false;
            _presented = snapshot; HasSnapshot = true; SnapshotChanged?.Invoke(snapshot); return true;
        }
        public void ClearPresentation()
        { if (_writer == null) { _replica = new NexusReplica(); _presented = default; HasSnapshot = false; } }
        public bool AccessEnabled(MissionSnapshot mission)
        {
            if (!_data || !mission.UsesCollection) return false;
            for (int i = 0; i < mission.Count; ++i) if (mission[i].Id == _data.Access) return mission[i].IsActivated;
            return false;
        }
    }
}
