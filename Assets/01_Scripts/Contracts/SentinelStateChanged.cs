namespace Fracture.Contracts
{
    /// <summary>Confirmación de una transición; no contiene referencias a objetos de escena.</summary>
    public readonly struct SentinelStateChanged
    {
        public EntityId Sentinel { get; }
        public SentinelState Previous { get; }
        public SentinelState Current { get; }
        public ulong Tick { get; }

        public SentinelStateChanged(EntityId sentinel, SentinelState previous, SentinelState current, ulong tick)
        {
            Sentinel = sentinel;
            Previous = previous;
            Current = current;
            Tick = tick;
        }
    }
}
