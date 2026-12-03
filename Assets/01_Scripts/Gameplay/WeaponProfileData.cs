using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    /// <summary>Solo modifica consumo. No contiene alcance, fuerza, duración, velocidad ni cupos físicos.</summary>
    public readonly struct WeaponProfile
    {
        public float ConsumptionMultiplier { get; }
        public ulong Signature { get; }
        public WeaponProfile(float consumptionMultiplier)
        {
            if (!float.IsFinite(consumptionMultiplier) || consumptionMultiplier <= 0 || consumptionMultiplier > 1)
                throw new ArgumentException("Multiplicador de consumo inválido.");
            ConsumptionMultiplier = consumptionMultiplier;
            ulong hash = unchecked((14695981039346656037UL ^ (uint)BitConverter.SingleToInt32Bits(consumptionMultiplier))
                * 1099511628211UL);
            Signature = hash == 0 ? 1 : hash;
        }
        /// <summary>El coste base procede de B2; una selección especializada ilegítima se rechaza antes de reservar.</summary>
        public bool TryCost(float baseCost, WeaponSelectionSnapshot selection, WeaponInventorySnapshot inventory,
            AbilityPermissionSnapshot permissions, out float cost)
        {
            cost = 0;
            if (Signature == 0 || !float.IsFinite(baseCost) || baseCost < 0
                || !WeaponSelectionRules.IsUsable(selection, inventory, permissions)) return false;
            cost = baseCost * (selection.Weapon == WeaponKind.Base ? 1 : ConsumptionMultiplier); return true;
        }
    }

    [CreateAssetMenu(menuName = "Fracture/D058/Weapon Profile")]
    public sealed class WeaponProfileData : ScriptableObject
    {
        [SerializeField, Range(0.01f, 1f)] private float _consumptionMultiplier = 0.8f;
        public WeaponProfile CreateProfile() => new WeaponProfile(_consumptionMultiplier);
        /// <summary>Componer sobre la firma B1+B2 completa, no sobre el balance energético aislado.</summary>
        public ulong CombineSignature(ulong otherSharedRules, WeaponRecipeData recipes)
        {
            if (otherSharedRules == 0 || !recipes) throw new ArgumentException("Falta firma previa o recetas.");
            ulong hash = 14695981039346656037UL;
            foreach (ulong value in new[] { 5832UL, otherSharedRules, recipes.CreateCatalog().Signature, CreateProfile().Signature })
                for (int i = 0; i < 8; ++i) hash = unchecked((hash ^ (byte)(value >> (i * 8))) * 1099511628211UL);
            return hash == 0 ? 1 : hash;
        }
    }
}
