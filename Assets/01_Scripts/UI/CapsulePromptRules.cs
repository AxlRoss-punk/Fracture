using Fracture.Contracts;

namespace Fracture.UI
{
    /// <summary>Solo presentación: refleja la condición ResourceFull de EnergyPickupRules.Collect.</summary>
    public static class CapsulePromptRules
    {
        public const string FullText = "Energía y escudo llenos";
        public static bool IsFull(float energy, float capacity, PlayerShieldSnapshot shield)
            => capacity > 0f && energy >= capacity && !(shield.Available && shield.Charges < shield.Maximum);
    }
}
