using System;
using System.Collections.Generic;

namespace Fracture.Contracts
{
    public readonly struct ObjectiveSnapshot
    {
        public ObjectiveId Id { get; }
        public bool IsActivated { get; }
        public float Progress { get; }
        public string Label { get; }
        public ObjectiveSourceId Source { get; }
        public ObjectiveId Dependency { get; }
        public ObjectiveSnapshot(ObjectiveId id, bool isActivated, float progress)
        {
            Id = id;
            IsActivated = isActivated;
            Progress = progress;
            Label = string.Empty; Source = default; Dependency = default;
        }
        public ObjectiveSnapshot(MissionMilestone definition, bool activated)
        {
            Id = definition.Id; Label = definition.Label; Source = definition.Source;
            Dependency = definition.Dependency; IsActivated = activated; Progress = activated ? 1f : 0f;
        }
    }

    /// <summary>Copia por valor. Progreso común = máximo individual, nunca suma de jugadores.</summary>
    public readonly struct MissionSnapshot
    {
        public ObjectiveSnapshot First { get; }
        public ObjectiveSnapshot Second { get; }
        public ulong Revision { get; }
        public bool IsCompleted { get; }
        public double MissionTime { get; }
        public ulong Epoch { get; }
        public bool UsesCollection { get; }
        public int Count { get; }
        private readonly ObjectiveSnapshot _third, _fourth, _fifth, _sixth, _seventh, _eighth;
        public ObjectiveSnapshot this[int index]
        {
            get
            {
                if (index < 0 || index >= Count) throw new ArgumentOutOfRangeException(nameof(index));
                switch (index)
                {
                    case 0: return First; case 1: return Second; case 2: return _third; case 3: return _fourth;
                    case 4: return _fifth; case 5: return _sixth; case 6: return _seventh; default: return _eighth;
                }
            }
        }
        public int ActivatedCount
        {
            get { int count = 0; for (int i = 0; i < Count; ++i) if (this[i].IsActivated) ++count; return count; }
        }
        public bool ExitOpen => Count > 0 && ActivatedCount == Count;
        public MissionSnapshot(ObjectiveSnapshot first, ObjectiveSnapshot second, ulong revision,
            bool isCompleted = false, double missionTime = 0d, ulong epoch = 1)
        {
            First = first;
            Second = second;
            Revision = revision;
            IsCompleted = isCompleted;
            MissionTime = missionTime;
            Epoch = epoch; Count = 2; UsesCollection = false;
            _third = _fourth = _fifth = _sixth = _seventh = _eighth = default;
        }

        /// <summary>Copia acotada por valor; el emisor no puede mutar una foto ya publicada.</summary>
        public MissionSnapshot(IReadOnlyList<ObjectiveSnapshot> objectives, ulong revision, ulong epoch,
            bool isCompleted = false, double missionTime = 0d)
        {
            if (objectives == null || objectives.Count < 1 || objectives.Count > MissionMilestone.Capacity || epoch == 0)
                throw new ArgumentException("Snapshot de colección inválido.");
            Count = objectives.Count; UsesCollection = true; Revision = revision; Epoch = epoch;
            IsCompleted = isCompleted; MissionTime = missionTime;
            First = objectives[0]; Second = Count > 1 ? objectives[1] : default;
            _third = Count > 2 ? objectives[2] : default; _fourth = Count > 3 ? objectives[3] : default;
            _fifth = Count > 4 ? objectives[4] : default; _sixth = Count > 5 ? objectives[5] : default;
            _seventh = Count > 6 ? objectives[6] : default; _eighth = Count > 7 ? objectives[7] : default;
        }

        public MissionSnapshot WithSession(ulong revision, bool completed, double time)
        {
            if (!UsesCollection) return new MissionSnapshot(First, Second, revision, completed, time, Epoch);
            var items = new ObjectiveSnapshot[Count];
            for (int i = 0; i < Count; ++i) items[i] = this[i];
            return new MissionSnapshot(items, revision, Epoch, completed, time);
        }
    }
}
