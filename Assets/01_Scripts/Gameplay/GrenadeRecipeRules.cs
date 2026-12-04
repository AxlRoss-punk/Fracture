using System;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    public static class GrenadeRecipeRules
    {
        public static WeaponInventorySnapshot Toggle(WeaponRecipeCatalog catalog, LevelId level,
            WeaponInventorySnapshot state, AbilityPermissionSnapshot permissions, AbilityKind ability, ulong expectedRevision)
        {
            WeaponInventoryValidation.Require(catalog, state);
            if (state.EquipmentRevision != expectedRevision || state.EquipmentRevision >= ulong.MaxValue - 2) return state;
            if (state.GrenadePrepared) return Dismantle(catalog, state, permissions);
            var recipe = catalog.Find((WeaponKind)(int)level);
            if (recipe == null || !recipe.Supports(ability) || !recipe.HasPermission(permissions)
                || state.GrenadeGeneration == ulong.MaxValue) return state;
            var parts = state.Parts; int free = 0;
            foreach (var p in parts) if (recipe.Contains(p.Id) && p.State == WeaponPartState.Collected) ++free;
            if (free != 2) return state;
            for (int i = 0; i < parts.Length; ++i)
                if (recipe.Contains(parts[i].Id) && parts[i].State == WeaponPartState.Collected)
                    parts[i] = new WeaponPartSnapshot(parts[i].Id, parts[i].Generation, WeaponPartState.ReservedForGrenade, parts[i].LocationId);
            return new WeaponInventorySnapshot(state.EquipmentRevision + 1, state.Weapons, parts, true, ability, state.GrenadeGeneration + 1);
        }
        public static WeaponInventorySnapshot Dismantle(WeaponRecipeCatalog catalog, WeaponInventorySnapshot state,
            AbilityPermissionSnapshot permissions)
        {
            if (!state.GrenadePrepared) return state;
            var parts = state.Parts;
            for (int i = 0; i < parts.Length; ++i)
                if (parts[i].State == WeaponPartState.ReservedForGrenade)
                    parts[i] = new WeaponPartSnapshot(parts[i].Id, parts[i].Generation, WeaponPartState.Collected, parts[i].LocationId);
            return WeaponAssemblyRules.Assemble(catalog, new WeaponInventorySnapshot(checked(state.EquipmentRevision + 1),
                state.Weapons, parts, grenadeGeneration: state.GrenadeGeneration), permissions);
        }
    }
}
