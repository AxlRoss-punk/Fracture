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
        [SerializeField] private MissionBriefingView _briefing;
        [SerializeField] private ControlsHintView _controls;
        [SerializeField] private ObjectiveMarkerView[] _markers = new ObjectiveMarkerView[0];
        private AbilityService _abilities;
        private PlayerInputReader _input;
        private InteractionService _interactions;
        private MissionDirector _mission;
        private PlayerLife _life;
        private OfflineCampaignAdapter _campaign;
        private string _focusedName;
        private ObjectiveSnapshot _focusedState;
        private OfflineCampaignStoryAdapter _story;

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
            ClearGuidance();
            if (_mission && Available(_briefing))
                _briefing.Bind(() => _driver ? _driver.SimulationTime : 0d, _mission.Snapshot, _mission.Snapshot.MissionTime);
            if (_mission)
                _story = new OfflineCampaignStoryAdapter(_hud, _briefing, _mission, _driver.Campaign, gameObject.scene);
            _abilities.AbilityResolved += OnResolved;
            _driver.DeviceChanged += OnDevice;
            _driver.Ambushed += OnAmbushed;
            OnDevice(_driver.DeviceSnapshot);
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
            _campaign = _driver.Campaign;
            if (_campaign && _campaign.IsCampaign)
            {
                _campaign.Subscribe(OnCampaign);
                _campaign.ProgressMessageChanged += OnCampaignMessage;
            }
        }

        private void OnCampaign(CampaignSnapshot snapshot) { if (_hud) _hud.SetCampaign(snapshot); }
        private void OnCampaignMessage(string message) { if (_hud) _hud.SetCampaignMessage(message); }
        private void OnResolved(ActionResult result) { if (_hud) _hud.ShowResult(result); }
        private void OnDevice(DeviceAssemblySnapshot state) { if (_hud) _hud.SetDevice(state); }
        private void OnAmbushed() { if (_hud) _hud.ShowNotice(Fracture.AI.AmbushRules.Notice); }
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
            if (Available(_briefing)) _briefing.SetMission(snapshot);
            if (Available(_controls)) _controls.Show(snapshot);
            if (_markers != null)
                foreach (ObjectiveMarkerView marker in _markers)
                    if (Available(marker)) marker.Show(snapshot);
            ObjectiveSnapshot common = snapshot.First.Id == _focusedState.Id ? snapshot.First : snapshot.Second;
            if (_focusedState.Id.IsValid && common.Id == _focusedState.Id && common.IsActivated)
            {
                _focusedState = common;
                PresentInteraction();
            }
        }

        private bool? _capsuleFull;
        private float _energyCapacity = -1f;
        private OfflineResourceAdapter _resources;

        // Con el foco en una cápsula, el aviso sigue el estado lleno/no lleno (gasto o rotura del escudo).
        private void Update()
        {
            if (_interactions?.CurrentFocus is EnergyPickup && CapsuleFull() != _capsuleFull) PresentInteraction();
        }

        private bool CapsuleFull()
        {
            if (!_resources) _resources = _driver ? _driver.GetComponent<OfflineResourceAdapter>() : null;
            if (!_resources || _resources.Energy == null) return false;
            if (_energyCapacity < 0f)
            {
                var config = EnergySceneConfig.FindFor(gameObject.scene);
                _energyCapacity = config ? config.Settings.Capacity : 0f;
            }
            return CapsulePromptRules.IsFull(_resources.Energy.Resources.Energy, _energyCapacity, _driver.Shield?.Snapshot ?? default);
        }

        // El porcentaje es el de este jugador; nunca se consulta al servicio por frame.
        private void PresentInteraction()
        {
            if (!_hud) return;
            if (_interactions?.CurrentFocus is WeaponPartPickup part) _hud.SetInstantInteraction(part.DisplayName);
            else if (_interactions?.CurrentFocus is EnergyPickup capsule)
            { _capsuleFull = CapsuleFull(); _hud.SetCapsuleInteraction(capsule.DisplayName, _capsuleFull.Value); }
            else if (_interactions?.CurrentFocus is Fracture.Physics.EnvironmentalTrap trap && _driver.Features != null
                && _driver.Features.Profile.Uses(CampaignSystems.BossPermissions)) _hud.SetTrapInteraction(trap.Armed);
            else _hud.SetInteraction(_focusedName, _focusedState);
        }

        // No usar isActiveAndEnabled en comprobaciones de carga: OnEnable puede estar pendiente.
        private static bool Available(Behaviour view) => view && view.enabled && view.gameObject.activeInHierarchy;
        private void ClearGuidance()
        {
            if (_briefing) _briefing.Unbind();
            if (_controls) _controls.Clear();
            if (_markers != null)
                foreach (ObjectiveMarkerView marker in _markers)
                    if (marker) marker.Clear();
        }

        private void OnDisable()
        {
            _story?.Dispose(); _story = null;
            if (_driver) { _driver.DeviceChanged -= OnDevice; _driver.Ambushed -= OnAmbushed; }
            if (_campaign)
            {
                _campaign.Unsubscribe(OnCampaign);
                _campaign.ProgressMessageChanged -= OnCampaignMessage;
            }
            _campaign = null;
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
            ClearGuidance();
            if (_hud) _hud.Unbind();
        }
    }
}
