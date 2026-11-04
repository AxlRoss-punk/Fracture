using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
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
        private InteractionService _interactions;
        private MissionDirector _mission;
        private PlayerLife _life;
        private string _focusedName;
        private ObjectiveSnapshot _focusedState;

        private void OnEnable()
        {
            bool hasMission = _driver && (_driver.Interactions != null || _driver.Mission);
            if (!_driver || _driver.Abilities == null
                || (hasMission && (_driver.Interactions == null || !_driver.Mission || !_driver.Mission.IsInitialized || _driver.Life == null))
                || !_targets || !_selector || !_hud
                || !_targets.Input || !_targets.Ability || !_targets.GravityAbility)
            {
                Debug.LogError("OfflineHudComposition requiere conductor, composición, selector y HUD configurados.", this);
                enabled = false;
                return;
            }
            _abilities = _driver.Abilities;
            _input = _targets.Input;
            _interactions = _driver.Interactions;
            _mission = _driver.Mission;
            _life = _driver.Life;
            _hud.Bind(() => _driver ? _driver.SimulationTime : 0d,
                _targets.Ability.Cooldown, _targets.GravityAbility.Cooldown);
            _abilities.AbilityResolved += OnResolved;
            _abilities.AbilityStateChanged += OnState;
            _input.SelectedAbilityChanged += OnSelected;
            _selector.TargetSelectionChanged += OnTarget;
            if (_interactions != null)
            {
                _interactions.FocusChanged += OnFocus;
                _interactions.InteractionResolved += OnInteraction;
                _mission.Subscribe(OnMission);
                _life.SnapshotChanged += OnLife;
                _driver.RetryChanged += OnRetry;
                OnLife(_life.Snapshot);
                OnRetry(_driver.Retry);
            }
            // Snapshot único tras suscribir; Update solo lee el reloj de simulación.
            OnState(_abilities.GetState(AbilityKind.Push));
            OnState(_abilities.GetState(AbilityKind.Gravity));
            OnSelected(_input.SelectedAbility);
            _hud.SetTarget(_selector.Current);
            if (_interactions != null) OnFocus(_interactions.CurrentFocus);
        }

        private void OnResolved(ActionResult result) { if (_hud) _hud.ShowResult(result); }
        private void OnLife(PlayerLifeSnapshot snapshot) { if (_hud) _hud.SetLife(snapshot); }
        private void OnRetry(RetrySnapshot snapshot) { if (_hud) _hud.SetRetry(snapshot); }
        private void OnState(AbilityState state) { if (_hud) _hud.SetState(state); }
        private void OnSelected(AbilityKind kind) { if (_hud) _hud.SetSelected(kind); }
        private void OnTarget(TargetSelectionChanged change) { if (_hud) _hud.SetTarget(change.Current); }
        private void OnFocus(IInteractable focus)
        {
            _focusedName = focus?.DisplayName;
            // Lectura inicial al cambiar de identidad; los avances llegan en el resultado tipado.
            _focusedState = focus?.GetState(_interactions.Player) ?? default;
            PresentInteraction();
        }
        private void OnInteraction(InteractionResult result)
        {
            if (!_focusedState.Id.IsValid || result.Objective != _focusedState.Id) return;
            bool activated = _focusedState.IsActivated || result.Reason == InteractionReason.Activated
                || result.Reason == InteractionReason.AlreadyActive;
            _focusedState = new ObjectiveSnapshot(result.Objective, activated, result.Progress);
            PresentInteraction();
        }
        private void OnMission(MissionSnapshot snapshot)
        {
            if (_hud) _hud.SetMission(snapshot);
            ObjectiveSnapshot common = snapshot.First.Id == _focusedState.Id ? snapshot.First : snapshot.Second;
            if (_focusedState.Id.IsValid && common.Id == _focusedState.Id && common.IsActivated)
            {
                _focusedState = common;
                PresentInteraction();
            }
        }

        // El porcentaje es el de este jugador; nunca se consulta al servicio por frame.
        private void PresentInteraction() { if (_hud) _hud.SetInteraction(_focusedName, _focusedState); }

        private void OnDisable()
        {
            if (_abilities != null)
            {
                _abilities.AbilityResolved -= OnResolved;
                _abilities.AbilityStateChanged -= OnState;
            }
            if (_input) _input.SelectedAbilityChanged -= OnSelected;
            if (_selector) _selector.TargetSelectionChanged -= OnTarget;
            if (_interactions != null)
            {
                _interactions.FocusChanged -= OnFocus;
                _interactions.InteractionResolved -= OnInteraction;
            }
            if (_mission) _mission.Unsubscribe(OnMission);
            if (_life != null) _life.SnapshotChanged -= OnLife;
            if (_driver) _driver.RetryChanged -= OnRetry;
            _life = null;
            _interactions = null;
            _mission = null;
            _focusedName = null;
            _focusedState = default;
            _abilities = null;
            _input = null;
            if (_hud) _hud.Unbind();
        }
    }
}
