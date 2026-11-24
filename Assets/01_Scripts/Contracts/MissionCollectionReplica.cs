namespace Fracture.Contracts
{
    /// <summary>Réplicas A8: catálogo común + hasta ocho IDs y un byte de estado. No reproduce eventos de juego.</summary>
    public sealed class MissionCollectionReplica
    {
        public bool HasSnapshot { get; private set; }
        public MissionSnapshot Snapshot { get; private set; }

        public bool TryApply(MissionMilestone[] definitions, ObjectiveId[] ids, byte activeMask,
            ulong epoch, ulong revision, bool completed = false, double time = 0d)
        {
            if (!MissionMilestone.IsValid(definitions) || ids == null || ids.Length != definitions.Length || epoch == 0
                || (activeMask >> definitions.Length) != 0 || double.IsNaN(time) || double.IsInfinity(time) || time < 0d)
                return false;
            if (HasSnapshot && (epoch < Snapshot.Epoch || (epoch == Snapshot.Epoch && revision < Snapshot.Revision))) return false;
            if (HasSnapshot && epoch == Snapshot.Epoch && ((Snapshot.IsCompleted && !completed)
                || (revision == Snapshot.Revision && Snapshot.IsCompleted != completed))) return false;
            var states = new ObjectiveSnapshot[definitions.Length];
            for (int i = 0; i < states.Length; ++i)
            {
                if (ids[i] != definitions[i].Id) return false;
                bool active = (activeMask & (1 << i)) != 0;
                if (HasSnapshot && epoch == Snapshot.Epoch)
                {
                    if (Snapshot.Count != states.Length || Snapshot[i].Id != ids[i] || (Snapshot[i].IsActivated && !active)
                        || (revision == Snapshot.Revision && Snapshot[i].IsActivated != active)) return false;
                }
                if (active && definitions[i].Dependency.IsValid)
                    for (int j = 0; j < definitions.Length; ++j)
                        if (definitions[j].Id == definitions[i].Dependency && (activeMask & (1 << j)) == 0) return false;
                states[i] = new ObjectiveSnapshot(definitions[i], active);
            }
            var snapshot = new MissionSnapshot(states, revision, epoch, completed, time);
            if (completed && !snapshot.ExitOpen) return false;
            Snapshot = snapshot; HasSnapshot = true;
            return true;
        }
    }
}
