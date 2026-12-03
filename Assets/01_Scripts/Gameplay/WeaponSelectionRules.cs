using System;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    /// <summary>Una instancia por jugador/generación. La autoridad valida el contexto antes de seleccionar o gastar.</summary>
    public sealed class WeaponSelectionRules : IWeaponSelectionSource
    {
        public WeaponSelectionSnapshot Selection { get; private set; }
        public event Action<WeaponSelectionSnapshot> SelectionChanged;
        public WeaponSelectionRules(PlayerId player, ulong generation)
        { Selection = new WeaponSelectionSnapshot(player, generation, 0, WeaponKind.Base, AbilityKind.None); }
        public bool TrySelect(AbilityKind ability, WeaponInventorySnapshot inventory, AbilityPermissionSnapshot permissions,
            MagneticPolarity polarity = MagneticPolarity.None)
        {
            if (!Enum.IsDefined(typeof(AbilityKind), ability) || (ability != AbilityKind.None && !permissions.Allows(ability))) return false;
            var specialized = WeaponRecipeDefinition.ForAbility(ability);
            bool owned = inventory != null && (inventory.Weapons & WeaponRecipeDefinition.Flag(specialized)) != 0;
            return TryEquip(owned ? specialized : WeaponKind.Base, ability, inventory, permissions, polarity);
        }
        public bool TryToggle(WeaponInventorySnapshot inventory, AbilityPermissionSnapshot permissions)
            => Selection.Ability != AbilityKind.None && TryEquip(Selection.Weapon == WeaponKind.Base
                ? WeaponRecipeDefinition.ForAbility(Selection.Ability) : WeaponKind.Base,
                Selection.Ability, inventory, permissions, Selection.Polarity);
        public bool TryEquip(WeaponKind weapon, AbilityKind ability, WeaponInventorySnapshot inventory,
            AbilityPermissionSnapshot permissions, MagneticPolarity polarity = MagneticPolarity.None)
        {
            WeaponSelectionSnapshot next;
            if (Selection.Revision == ulong.MaxValue) return false;
            try { next = new WeaponSelectionSnapshot(Selection.Player, Selection.Generation, Selection.Revision + 1, weapon, ability, polarity); }
            catch (ArgumentException) { return false; }
            if (!IsUsable(next, inventory, permissions)) return false;
            if (Selection.Weapon == weapon && Selection.Ability == ability && Selection.Polarity == polarity) return true;
            Selection = next; SelectionChanged?.Invoke(next); return true;
        }
        public static bool IsUsable(WeaponSelectionSnapshot selection, WeaponInventorySnapshot inventory,
            AbilityPermissionSnapshot permissions)
        {
            if (!selection.Player.IsValid || selection.Generation == 0) return false;
            if (selection.Ability == AbilityKind.None) return selection.Weapon == WeaponKind.Base;
            if (!permissions.Allows(selection.Ability)) return false;
            return selection.Weapon == WeaponKind.Base || (inventory != null
                && selection.Weapon == WeaponRecipeDefinition.ForAbility(selection.Ability)
                && (inventory.Weapons & WeaponRecipeDefinition.Flag(selection.Weapon)) != 0);
        }
    }
}
