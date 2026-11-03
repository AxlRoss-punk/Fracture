using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.UI;
using UnityEngine;

namespace Fracture.Offline
{
    // El orden permite enlazar después de la inicialización del conductor y los objetivos.
    [DefaultExecutionOrder(200), DisallowMultipleComponent]
    public sealed class OfflineHudComposition : MonoBehaviour
    {
        [SerializeField] private OfflineSimulationDriver _driver;
        [SerializeField] private OfflineTargetComposition _targets;
        [SerializeField] private LocalTargetSelector _selector;
        [SerializeField] private HudPresenter _hud;
        private AbilityService _abilities;
        private PlayerInputReader _input;

        private void OnEnable()
        {
            if (!_driver || _driver.Abilities == null || !_targets || !_selector || !_hud
                || !_targets.Input || !_targets.Ability || !_targets.GravityAbility)
            {
                Debug.LogError("OfflineHudComposition requiere conductor, composición, selector y HUD configurados.", this);
                enabled = false;
                return;
            }
            _abilities = _driver.Abilities;
            _input = _targets.Input;
            _hud.Bind(() => _driver ? _driver.SimulationTime : 0d,
                _targets.Ability.Cooldown, _targets.GravityAbility.Cooldown);
            _abilities.AbilityResolved += OnResolved;
            _abilities.AbilityStateChanged += OnState;
            _input.SelectedAbilityChanged += OnSelected;
            _selector.TargetSelectionChanged += OnTarget;
            // Snapshot único tras suscribir; Update solo lee el reloj de simulación.
            OnState(_abilities.GetState(AbilityKind.Push));
            OnState(_abilities.GetState(AbilityKind.Gravity));
            OnSelected(_input.SelectedAbility);
            _hud.SetTarget(_selector.Current);
        }

        private void OnResolved(ActionResult result) { if (_hud) _hud.ShowResult(result); }
        private void OnState(AbilityState state) { if (_hud) _hud.SetState(state); }
        private void OnSelected(AbilityKind kind) { if (_hud) _hud.SetSelected(kind); }
        private void OnTarget(TargetSelectionChanged change) { if (_hud) _hud.SetTarget(change.Current); }

        private void OnDisable()
        {
            if (_abilities != null)
            {
                _abilities.AbilityResolved -= OnResolved;
                _abilities.AbilityStateChanged -= OnState;
            }
            if (_input) _input.SelectedAbilityChanged -= OnSelected;
            if (_selector) _selector.TargetSelectionChanged -= OnTarget;
            _abilities = null;
            _input = null;
            if (_hud) _hud.Unbind();
        }
    }
}
