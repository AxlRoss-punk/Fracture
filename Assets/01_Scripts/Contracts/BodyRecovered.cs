namespace Fracture.Contracts
{
    public enum RecoveryReason { OutsideSides, BelowVolume }

    /// <summary>Confirmación de la autoridad después de restaurar el cuerpo, nunca una solicitud.</summary>
    public readonly struct BodyRecovered
    {
        public EntityId EntityId { get; }
        public RecoveryReason Reason { get; }
        public ulong Tick { get; }
        public BodyRecovered(EntityId entityId, RecoveryReason reason, ulong tick)
        {
            EntityId = entityId;
            Reason = reason;
            Tick = tick;
        }
    }
}
