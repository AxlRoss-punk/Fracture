using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fracture.Contracts
{
    [Serializable]
    public struct ObjectiveSourceId : IEquatable<ObjectiveSourceId>
    {
        [SerializeField] private ulong _value;
        public ulong Value => _value;
        public bool IsValid => _value != 0;
        public ObjectiveSourceId(ulong value) => _value = value;
        public bool Equals(ObjectiveSourceId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is ObjectiveSourceId other && Equals(other);
        public override int GetHashCode() => Value.GetHashCode();
        public static bool operator ==(ObjectiveSourceId a, ObjectiveSourceId b) => a.Equals(b);
        public static bool operator !=(ObjectiveSourceId a, ObjectiveSourceId b) => !a.Equals(b);
    }

    /// <summary>Contenido común a las dos composiciones; dependencia cero significa ninguna.</summary>
    [Serializable]
    public struct MissionMilestone
    {
        public const int Capacity = 8;
        [SerializeField] private ObjectiveId _id;
        [SerializeField] private string _label;
        [SerializeField] private ObjectiveSourceId _source;
        [SerializeField] private ObjectiveId _dependency;
        public ObjectiveId Id => _id;
        public string Label => _label;
        public ObjectiveSourceId Source => _source;
        public ObjectiveId Dependency => _dependency;
        public MissionMilestone(ObjectiveId id, string label, ObjectiveSourceId source, ObjectiveId dependency = default)
        { _id = id; _label = label; _source = source; _dependency = dependency; }

        public static bool IsValid(IReadOnlyList<MissionMilestone> definitions)
        {
            if (definitions == null || definitions.Count < 1 || definitions.Count > Capacity) return false;
            for (int i = 0; i < definitions.Count; ++i)
            {
                var item = definitions[i];
                if (!item.Id.IsValid || !item.Source.IsValid || string.IsNullOrWhiteSpace(item.Label)) return false;
                for (int j = 0; j < i; ++j) if (definitions[j].Id == item.Id) return false;
                ObjectiveId dependency = item.Dependency;
                int depth = 0;
                while (dependency.IsValid)
                {
                    if (++depth >= definitions.Count) return false; // Ciclo, incluido depender de sí mismo.
                    int found = -1;
                    for (int j = 0; j < definitions.Count; ++j)
                        if (definitions[j].Id == dependency) { found = j; break; }
                    if (found < 0) return false;
                    dependency = definitions[found].Dependency;
                }
            }
            return true;
        }
    }

    public readonly struct ValidatedMilestone
    {
        public readonly ObjectiveId Id;
        public readonly ObjectiveSourceId Source;
        public readonly ulong Epoch, Tick;
        public ValidatedMilestone(ObjectiveId id, ObjectiveSourceId source, ulong epoch, ulong tick)
        { Id = id; Source = source; Epoch = epoch; Tick = tick; }
    }

    /// <summary>Solo la autoridad enlaza una fuente y le entrega la época. Los proxies presentan snapshots.</summary>
    public interface IMissionMilestoneSource
    {
        ObjectiveSourceId SourceId { get; }
        event Action<ValidatedMilestone> MilestoneValidated;
        void BeginMissionEpoch(ulong epoch);
    }
}
