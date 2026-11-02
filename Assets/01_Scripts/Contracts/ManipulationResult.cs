namespace Fracture.Contracts
{
    /// <summary>Resultado de la escritura física; no modifica recarga ni emite activaciones.</summary>
    public readonly struct ManipulationResult
    {
        public ActionReason Reason { get; }
        public bool Accepted => Reason == ActionReason.Accepted;
        public ManipulationResult(ActionReason reason) => Reason = reason;

        public static ActionReason FromQuery(TargetQueryReason reason)
        {
            switch (reason)
            {
                case TargetQueryReason.BlockedByGeometry: return ActionReason.Blocked;
                case TargetQueryReason.OutOfRange: return ActionReason.OutOfRange;
                case TargetQueryReason.MissingCapability: return ActionReason.MissingCapability;
                case TargetQueryReason.NoTarget: return ActionReason.NoTarget;
                default: return ActionReason.Invalid;
            }
        }
    }
}
