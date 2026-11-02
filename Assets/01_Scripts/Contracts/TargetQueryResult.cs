using UnityEngine;

namespace Fracture.Contracts
{
    public enum TargetQueryReason
    {
        NoTarget = 0,
        Valid,
        BlockedByGeometry,
        OutOfRange,
        MissingCapability
    }

    /// <summary>Resultado local. Solo un resultado válido expone un objetivo seleccionable.</summary>
    public readonly struct TargetQueryResult
    {
        public TargetQueryReason Reason { get; }
        public IManipulable Target { get; }
        public EntityId TargetId { get; }
        public Vector3 Point { get; }
        public float Distance { get; }
        public bool IsValid => Reason == TargetQueryReason.Valid && TargetId.IsValid;

        public TargetQueryResult(TargetQueryReason reason, IManipulable target = null,
            Vector3 point = default, float distance = 0f)
        {
            Reason = reason;
            Target = reason == TargetQueryReason.Valid ? target : null;
            TargetId = Target?.Id ?? default;
            Point = point;
            Distance = distance;
        }
    }
}
