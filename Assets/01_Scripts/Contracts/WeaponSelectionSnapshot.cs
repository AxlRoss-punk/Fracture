using System;

namespace Fracture.Contracts
{
    /// <summary>Foto personal; no pertenece al inventario común. None/Base representa el disparo inicial.</summary>
    public readonly struct WeaponSelectionSnapshot
    {
        public PlayerId Player { get; }
        public ulong Generation { get; }
        public ulong Revision { get; }
        public WeaponKind Weapon { get; }
        public AbilityKind Ability { get; }
        public MagneticPolarity Polarity { get; }
        public WeaponSelectionSnapshot(PlayerId player, ulong generation, ulong revision, WeaponKind weapon,
            AbilityKind ability, MagneticPolarity polarity = MagneticPolarity.None)
        {
            if (!player.IsValid || generation == 0 || !Enum.IsDefined(typeof(WeaponKind), weapon)
                || !Enum.IsDefined(typeof(AbilityKind), ability)
                || (weapon != WeaponKind.Base && weapon != WeaponRecipeDefinition.ForAbility(ability))
                || (ability == AbilityKind.Magnetism
                    ? polarity != MagneticPolarity.Positive && polarity != MagneticPolarity.Negative
                    : polarity != MagneticPolarity.None)) throw new ArgumentException("Selección personal inválida.");
            Player = player; Generation = generation; Revision = revision;
            Weapon = weapon; Ability = ability; Polarity = polarity;
        }
    }
    public interface IWeaponSelectionSource
    {
        WeaponSelectionSnapshot Selection { get; }
        event Action<WeaponSelectionSnapshot> SelectionChanged;
    }
}
