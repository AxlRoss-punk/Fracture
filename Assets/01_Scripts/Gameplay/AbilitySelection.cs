using System;
using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    /// <summary>Selección directa del mapa Player: Previous (1) y Next (2), sin ciclo.</summary>
    public sealed class AbilitySelection
    {
        public AbilityKind Selected { get; private set; } = AbilityKind.Push;
        public event Action<AbilityKind> SelectedAbilityChanged;
        private readonly List<AbilityKind> _configured = new List<AbilityKind> { AbilityKind.Push, AbilityKind.Gravity };
        private AbilityPermissionPolicy _permissions;
        private bool _baseShot;
        public bool MagnetismAvailable => IsAvailable(AbilityKind.Magnetism);
        public bool WindAvailable => IsAvailable(AbilityKind.Wind);
        public bool IsAvailable(AbilityKind kind) => kind == AbilityKind.BaseShot ? _baseShot : _configured.Contains(kind) && _permissions.Allows(kind);
        public void SetBaseShotAvailable(bool available) { _baseShot = available; ValidateSelection(); }

        public void SetPermissions(DeviceAssemblySnapshot permissions)
            => SetPermissionPolicy(new AbilityPermissionPolicy(permissions));
        public void SetPermissionPolicy(AbilityPermissionPolicy permissions)
        { _permissions = permissions; ValidateSelection(); }
        /// <summary>Los adaptadores futuros registran su AbilityKind sin ampliar esta regla.</summary>
        public void SetAvailable(AbilityKind kind, bool available)
        {
            if (kind == AbilityKind.None) return;
            if (available && !_configured.Contains(kind)) _configured.Add(kind);
            else if (!available) _configured.Remove(kind);
            ValidateSelection();
        }
        private void ValidateSelection()
        {
            if (IsAvailable(Selected)) return;
            if (_baseShot) { Change(AbilityKind.BaseShot); return; }
            foreach (var kind in _configured) if (IsAvailable(kind)) { Change(kind); return; }
            Change(AbilityKind.None);
        }

        public void SetWindAvailable(bool available)
        {
            SetAvailable(AbilityKind.Wind, available);
        }
        public void SelectWind() { if (WindAvailable) Select(AbilityKind.Wind); }

        public void SetMagnetismAvailable(bool available)
        {
            SetAvailable(AbilityKind.Magnetism, available);
        }

        public void SelectMagnetism()
        {
            if (MagnetismAvailable) Select(AbilityKind.Magnetism);
        }

        public void SelectPrevious() => Select(AbilityKind.Push);
        public void SelectNext() => Select(AbilityKind.Gravity);

        public void Select(AbilityKind kind)
        {
            if (IsAvailable(kind)) Change(kind);
        }
        private void Change(AbilityKind kind)
        {
            if (Selected == kind)
                return;
            Selected = kind;
            SelectedAbilityChanged?.Invoke(kind);
        }
    }
}
