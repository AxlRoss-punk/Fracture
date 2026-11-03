namespace Fracture.AI
{
    /// <summary>Umbrales inclusivos de un impacto ambiental, sin vida ni acumulación de golpes.</summary>
    public static class SentinelImpactRules
    {
        public static bool IsNeutralizingImpact(float impactorMass, float normalRelativeSpeed, SentinelData data)
            => data && data.IsValid && Finite(impactorMass) && Finite(normalRelativeSpeed)
                && impactorMass >= data.ImpactMinMass && normalRelativeSpeed >= data.ImpactMinSpeed
                && (double)impactorMass * normalRelativeSpeed >= data.ImpactMinMomentum;

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
