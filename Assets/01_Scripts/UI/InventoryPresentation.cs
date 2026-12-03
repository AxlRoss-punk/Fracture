using System.Text;
using Fracture.Contracts;

namespace Fracture.UI
{
    /// <summary>Texto derivado de fotos confirmadas; no anuncia permisos por recoger partes.</summary>
    public static class InventoryPresentation
    {
        public static string WeaponName(WeaponKind weapon)
        {
            switch (weapon)
            {
                case WeaponKind.KineticGravity: return "Proyector cinético-gravitatorio";
                case WeaponKind.Magnetic: return "Proyector magnético";
                case WeaponKind.Wind: return "Proyector de viento";
                default: return "Dispositivo base";
            }
        }
        public static string AbilityName(AbilityKind ability)
        {
            switch (ability)
            {
                case AbilityKind.Push: return "Empuje";
                case AbilityKind.Gravity: return "Gravedad";
                case AbilityKind.Magnetism: return "Magnetismo";
                case AbilityKind.Wind: return "Viento";
                default: return "Disparo inicial";
            }
        }
        public static string Selected(WeaponSelectionSnapshot selection)
        {
            if (!selection.Player.IsValid) return "Arma personal pendiente";
            string sign = selection.Polarity == MagneticPolarity.Positive ? " +"
                : selection.Polarity == MagneticPolarity.Negative ? " −" : "";
            return "Arma personal: " + WeaponName(selection.Weapon) + " · " + AbilityName(selection.Ability) + sign;
        }
        public static string Format(WeaponRecipeCatalog catalog, WeaponInventorySnapshot inventory)
        {
            if (!WeaponInventoryValidation.IsValid(catalog, inventory)) return "Inventario pendiente";
            var text = new StringBuilder("Inventario común"); var parts = inventory.Parts;
            for (int i = 0; i < catalog.Count; ++i)
            {
                var recipe = catalog[i]; int obtained = 0, reserved = 0;
                foreach (var part in parts)
                {
                    if (!recipe.Contains(part.Id)) continue;
                    if (part.State != WeaponPartState.Available) ++obtained;
                    if (part.State == WeaponPartState.ReservedForGrenade) ++reserved;
                }
                text.Append('\n').Append(WeaponName(recipe.Weapon)).Append(": ").Append(obtained).Append("/3");
                if ((inventory.Weapons & WeaponRecipeDefinition.Flag(recipe.Weapon)) != 0) text.Append(" · instalada");
                if (reserved > 0) text.Append(" · ").Append(reserved).Append(" reservadas para granada");
            }
            text.Append("\nGranada común: ").Append(inventory.GrenadePrepared
                ? "1 · " + AbilityName(inventory.GrenadeAbility) : "0");
            return text.ToString();
        }
    }
}
