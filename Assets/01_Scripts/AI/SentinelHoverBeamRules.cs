using Fracture.Contracts;

namespace Fracture.AI
{
    /// <summary>La distancia se mide desde la base de la esfera, no desde el pivote de navegación.</summary>
    public static class SentinelHoverBeamRules
    {
        public static bool IsVisible(SentinelKind kind, SentinelState state, bool hasGround,
            float groundDistance, float maximumDistance)
            => kind == SentinelKind.Sentinel && state != SentinelState.Neutralized && hasGround
                && maximumDistance > 0f && !float.IsInfinity(maximumDistance)
                && groundDistance >= 0f && groundDistance <= maximumDistance;
    }
}
