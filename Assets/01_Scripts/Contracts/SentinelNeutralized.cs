namespace Fracture.Contracts
{
    /// <summary>Evidencia ambiental confirmada una sola vez por la autoridad de la misión.</summary>
    public readonly struct SentinelNeutralized
    {
        public EntityId Sentinel { get; }
        public NeutralizationCause Cause { get; }
        public ulong Tick { get; }
        public EntityId Impactor { get; }

        public SentinelNeutralized(EntityId sentinel, NeutralizationCause cause, ulong tick, EntityId impactor = default)
        {
            Sentinel = sentinel;
            Cause = cause;
            Tick = tick;
            Impactor = impactor;
        }
    }
}
