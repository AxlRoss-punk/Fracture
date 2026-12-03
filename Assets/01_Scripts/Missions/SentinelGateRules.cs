using Fracture.Contracts;

namespace Fracture.Missions
{
    /// <summary>D-053: condición compartida, sin memoria de una neutralización de otra instancia.</summary>
    public static class SentinelGateRules
    {
        public static bool ShouldOpen(ulong requiredId, bool available, ulong observedId, SentinelState state)
            => requiredId != 0 && available && observedId == requiredId && state == SentinelState.Neutralized;
    }
}
