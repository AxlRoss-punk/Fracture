using System;

namespace Fracture.Contracts
{
    public interface IWeaponInventorySource
    {
        WeaponInventorySnapshot Snapshot { get; }
        event Action<WeaponInventorySnapshot> SnapshotChanged;
    }

    /// <summary>B0 admite fotos parciales; el dominio D-058 exige las nueve identidades y recetas coherentes.</summary>
    public static class WeaponInventoryValidation
    {
        public static bool IsValid(WeaponRecipeCatalog catalog, WeaponInventorySnapshot snapshot)
        {
            if (catalog == null || snapshot == null) return false;
            var parts = snapshot.Parts;
            if (parts.Length != WeaponInventorySnapshot.PartCapacity) return false;
            int reserved = 0; WeaponRecipeDefinition grenadeRecipe = null;
            foreach (var part in parts)
            {
                var recipe = catalog.FindPart(part.Id);
                if (recipe == null || part.Generation == 0 || !Enum.IsDefined(typeof(WeaponPartState), part.State)) return false;
                bool installed = (snapshot.Weapons & WeaponRecipeDefinition.Flag(recipe.Weapon)) != 0;
                if ((part.State == WeaponPartState.Installed) != installed) return false;
                if (part.State != WeaponPartState.ReservedForGrenade) continue;
                if (grenadeRecipe != null && grenadeRecipe != recipe) return false;
                grenadeRecipe = recipe; ++reserved;
            }
            return snapshot.GrenadePrepared
                ? reserved == 2 && snapshot.GrenadeGeneration != 0 && grenadeRecipe.Supports(snapshot.GrenadeAbility)
                : reserved == 0 && snapshot.GrenadeAbility == AbilityKind.None;
        }
        public static void Require(WeaponRecipeCatalog catalog, WeaponInventorySnapshot snapshot)
        {
            if (!IsValid(catalog, snapshot)) throw new ArgumentException("Foto de inventario D-058 incoherente.");
        }
    }
}
