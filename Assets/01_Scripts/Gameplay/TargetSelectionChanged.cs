using Fracture.Contracts;

namespace Fracture.Gameplay
{
    /// <summary>Transición local por identidad o motivo, sin confirmar autoridad de red.</summary>
    public readonly struct TargetSelectionChanged
    {
        public EntityId PreviousId { get; }
        public TargetQueryReason PreviousReason { get; }
        public TargetQueryResult Current { get; }
        public TargetSelectionChanged(TargetQueryResult previous, TargetQueryResult current)
        {
            PreviousId = previous.TargetId;
            PreviousReason = previous.Reason;
            Current = current;
        }
    }
}
