namespace Fracture.Contracts
{
    public enum ActionReason
    {
        Invalid = 0, Accepted, NoTarget, Blocked, OutOfRange, MissingCapability,
        Cooldown, DuplicateOrObsolete, ExcessiveMass, Downed, UnavailableBody, AbilityLocked, InsufficientResource
    }

    /// <summary>Confirmación autoritativa; los rechazos no consumen recarga.</summary>
    public readonly struct ActionResult
    {
        public CommandId Command { get; }
        public ActionReason Reason { get; }
        public EntityId Target { get; }
        public ulong Tick { get; }
        public bool Accepted => Reason == ActionReason.Accepted;
        public ActionResult(CommandId command, ActionReason reason, EntityId target, ulong tick)
        {
            Command = command;
            Reason = reason;
            Target = target;
            Tick = tick;
        }
    }
}
