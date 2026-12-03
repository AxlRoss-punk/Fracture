using System;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    public static class WeaponAssemblyRules
    {
        /// <summary>Instala todas las recetas completas libres y permitidas en una única revisión atómica.</summary>
        public static WeaponInventorySnapshot Assemble(WeaponRecipeCatalog catalog, WeaponInventorySnapshot snapshot,
            AbilityPermissionSnapshot permissions)
        {
            WeaponInventoryValidation.Require(catalog, snapshot);
            var parts = snapshot.Parts; var weapons = snapshot.Weapons;
            for (int i = 0; i < catalog.Count; ++i)
            {
                var recipe = catalog[i]; var flag = WeaponRecipeDefinition.Flag(recipe.Weapon);
                if ((weapons & flag) != 0 || !recipe.HasPermission(permissions)) continue;
                int free = 0;
                foreach (var part in parts)
                    if (recipe.Contains(part.Id) && part.State == WeaponPartState.Collected) ++free;
                if (free != 3) continue;
                for (int j = 0; j < parts.Length; ++j)
                    if (recipe.Contains(parts[j].Id))
                        parts[j] = new WeaponPartSnapshot(parts[j].Id, parts[j].Generation,
                            WeaponPartState.Installed, parts[j].LocationId);
                weapons |= flag;
            }
            if (weapons == snapshot.Weapons) return snapshot;
            return new WeaponInventorySnapshot(checked(snapshot.EquipmentRevision + 1), weapons, parts,
                snapshot.GrenadePrepared, snapshot.GrenadeAbility, snapshot.GrenadeGeneration);
        }
    }
}
