using System;
using Fracture.Contracts;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Fracture.UI
{
    /// <summary>Presentación personal por eventos; Update solo anima el vencimiento con el reloj del conductor.</summary>
    [DisallowMultipleComponent]
    public sealed class EnergyHudView : MonoBehaviour
    {
        [Serializable] public sealed class Slot { public AbilityKind Ability; public AbilitySlotView View; }
        [SerializeField] private Image _bar;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private MagnetismHudView _magnetism;
        [SerializeField] private WindHudView _wind;
        [SerializeField] private Slot[] _slots = Array.Empty<Slot>();
        private IPlayerResourceSource _source;
        private IAbilityPermissionSource _permissions;
        private IEnergyActivitySource _activity;
        private bool _active;
        private EnergySettings _settings;
        private PlayerResourceSnapshot _state;
        private Func<double> _clock;
        private Func<AbilityKind, float?> _cost;
        public void Bind(IPlayerResourceSource source, EnergySettings settings, Func<double> clock,
            IAbilityPermissionSource permissions, Func<AbilityKind, float?> cost = null)
        {
            Unbind(); _source = source; _settings = settings; _clock = clock; _permissions = permissions; _cost = cost;
            if (_source == null) return;
            _activity = source as IEnergyActivitySource; _active = _activity?.IsEnergyActive ?? true;
            if (_activity != null) _activity.EnergyActivityChanged += OnActivity;
            _source.ResourcesChanged += OnResources;
            if (_permissions != null) _permissions.PermissionsChanged += OnPermissions;
            OnResources(source.Resources);
        }
        private void OnPermissions(AbilityPermissionSnapshot state) => Render();
        private void OnActivity(bool active) { _active = active; Render(); }
        private void OnResources(PlayerResourceSnapshot state)
        {
            if (IsPickup(_state, state, _settings)) ProvisionalSounds.Play(SoundCue.Pickup); // D-069c
            _state = state; Render();
        }
        /// <summary>D-069c: subida brusca de energía del mismo jugador vivo (cápsula o neutralización), no regeneración.</summary>
        public static bool IsPickup(in PlayerResourceSnapshot previous, in PlayerResourceSnapshot next, in EnergySettings settings)
            => previous.Player.IsValid && next.Player == previous.Player && next.Generation == previous.Generation
               && previous.Health > 0 && next.Health > 0
               && next.Energy - previous.Energy >= System.Math.Max(5.0, settings.Rate * .5);
        private float Cost(AbilityKind ability) => _cost?.Invoke(ability) ?? (_settings.TryCost(ability, out var cost) ? cost : 0);
        private void Update() => Render();
        private void Render()
        {
            if (_source == null || !_state.Player.IsValid) return;
            float cost = Cost(_state.Ability);
            bool granted = _state.Ability == AbilityKind.BaseShot || (_permissions?.Permissions.Allows(_state.Ability) ?? true);
            string status = !granted ? BossProgressionPresentation.Locked
                : _state.Energy + 1e-6f < cost ? "Energía insuficiente" : string.Empty;
            bool regenerating = _active && _state.Energy < _settings.Ceiling && (_clock?.Invoke() ?? 0) >= _state.RegenerationAt;
            if (_bar) _bar.fillAmount = _state.Energy / _settings.Capacity;
            if (_text) _text.text = "Energía " + _state.Energy.ToString("0") + "/" + _settings.Capacity.ToString("0")
                + " · Coste " + cost.ToString("0") + (regenerating ? " · Regenerando" : string.Empty)
                + (status.Length > 0 ? "\n" + status : string.Empty);
            foreach (var slot in _slots) if (slot != null && slot.View) slot.View.SetEnergy(_state.Energy, Cost(slot.Ability));
            if (_magnetism) _magnetism.SetEnergy(_state.Energy, Cost(AbilityKind.Magnetism));
            if (_wind) _wind.SetEnergy(_state.Energy, Cost(AbilityKind.Wind));
        }
        public void Unbind()
        {
            if (_source != null) _source.ResourcesChanged -= OnResources;
            if (_permissions != null) _permissions.PermissionsChanged -= OnPermissions;
            if (_activity != null) _activity.EnergyActivityChanged -= OnActivity;
            _activity = null; _active = false; _state = default; // D-069c: al reenlazar, la primera foto es la base (sin sonido).
            _source = null; _permissions = null; _clock = null; _cost = null;
            foreach (var slot in _slots) if (slot != null && slot.View) slot.View.ClearEnergy();
            if (_magnetism) _magnetism.ClearEnergy();
            if (_wind) _wind.ClearEnergy();
            if (_bar) _bar.fillAmount = 0;
            if (_text) _text.text = string.Empty;
        }
        private void OnDestroy() => Unbind();
    }
}
