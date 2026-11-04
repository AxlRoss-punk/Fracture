namespace Fracture.Contracts
{
    /// <summary>Transición visible real; la revisión es la del snapshot resultante.</summary>
    public readonly struct ObjectiveStateChanged
    {
        public ObjectiveSnapshot Previous { get; }
        public ObjectiveSnapshot Current { get; }
        public ulong Tick { get; }
        public ulong Revision { get; }
        public ObjectiveStateChanged(ObjectiveSnapshot previous, ObjectiveSnapshot current,
            ulong tick, ulong revision)
        {
            Previous = previous;
            Current = current;
            Tick = tick;
            Revision = revision;
        }
    }
}
