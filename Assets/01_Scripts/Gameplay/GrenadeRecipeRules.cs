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
            // D-067 (B): la granada exige el arma del nivel montada con sus 3 partes. Preparar la desmonta:
            // dos partes quedan reservadas y la tercera vuelve a libre; desmontar la granada la reinstala.
            var flag = WeaponRecipeDefinition.Flag(recipe.Weapon);
            if ((state.Weapons & flag) == 0) return state;
            var parts = state.Parts; int seen = 0;
            for (int i = 0; i < parts.Length; ++i)
                if (recipe.Contains(parts[i].Id) && parts[i].State == WeaponPartState.Installed)
                    parts[i] = new WeaponPartSnapshot(parts[i].Id, parts[i].Generation,
                        seen++ < 2 ? WeaponPartState.ReservedForGrenade : WeaponPartState.Collected, parts[i].LocationId);
            if (seen != 3) return state;
            return new WeaponInventorySnapshot(state.EquipmentRevision + 1, state.Weapons & ~flag, parts, true, ability, state.GrenadeGeneration + 1);
        }
        /// <summary>D-067: partes de la receta del nivel que faltan para preparar granada (0 = disponible).</summary>
        public static int MissingParts(WeaponRecipeCatalog catalog, LevelId level, WeaponInventorySnapshot state)
        {
            var recipe = catalog?.Find((WeaponKind)(int)level);
            if (recipe == null || state == null) return 3;
            if (state.GrenadePrepared || (state.Weapons & WeaponRecipeDefinition.Flag(recipe.Weapon)) != 0) return 0;
            int obtained = 0;
            foreach (var p in state.Parts) if (recipe.Contains(p.Id) && p.State != WeaponPartState.Available) ++obtained;
            return Math.Max(1, 3 - obtained);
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
