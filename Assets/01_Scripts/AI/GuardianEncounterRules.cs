namespace Fracture.AI
{
    /// <summary>D-048: encuentro único después de N2-R1. Sin reloj, objetivos nuevos ni dependencia de Unity.</summary>
    public sealed class GuardianEncounterRules
    {
        public bool IsReleased { get; private set; }
        public void Advance(bool receptorActive) => IsReleased |= receptorActive;
    }
}
