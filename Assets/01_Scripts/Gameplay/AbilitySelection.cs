using System;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    /// <summary>Selección directa del mapa Player: Previous (1) y Next (2), sin ciclo.</summary>
    public sealed class AbilitySelection
    {
        public AbilityKind Selected { get; private set; } = AbilityKind.Push;
        public event Action<AbilityKind> SelectedAbilityChanged;
        public bool MagnetismAvailable { get; private set; }
        public bool WindAvailable { get; private set; }

        public void SetWindAvailable(bool available)
        {
            WindAvailable = available;
            if (!available && Selected == AbilityKind.Wind) SelectPrevious();
        }
        public void SelectWind() { if (WindAvailable) Select(AbilityKind.Wind); }

        public void SetMagnetismAvailable(bool available)
        {
            MagnetismAvailable = available;
            if (!available && Selected == AbilityKind.Magnetism) SelectPrevious();
        }

        public void SelectMagnetism()
        {
            if (MagnetismAvailable) Select(AbilityKind.Magnetism);
        }

        public void SelectPrevious() => Select(AbilityKind.Push);
        public void SelectNext() => Select(AbilityKind.Gravity);

        private void Select(AbilityKind kind)
        {
            if (Selected == kind)
                return;
            Selected = kind;
            SelectedAbilityChanged?.Invoke(kind);
        }
    }
}
