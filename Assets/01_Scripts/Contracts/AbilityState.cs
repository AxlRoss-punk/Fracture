namespace Fracture.Contracts
{
    /// <summary>Snapshot para UI: vencimiento en segundos del reloj de simulación.</summary>
    public readonly struct AbilityState
    {
        public PlayerId Player { get; }
        public AbilityKind Kind { get; }
        public double ReadyAt { get; }
        public ulong Generation { get; }
        public bool IsActive { get; }
        public bool IsGranted { get; }
        public AbilityState(PlayerId player, AbilityKind kind, double readyAt,
            ulong generation, bool isActive, bool isGranted = true)
        {
            Player = player;
            Kind = kind;
            ReadyAt = readyAt;
            Generation = generation;
            IsActive = isActive;
            IsGranted = isGranted;
        }
    }
}
