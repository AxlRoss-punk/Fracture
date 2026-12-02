using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using Fracture.UI;
using UnityEngine;

namespace Fracture.Offline
{
    /// <summary>Adaptador del arma local Offline. Solo lee velocidad y escucha resultados del dominio.</summary>
    [DefaultExecutionOrder(250), DisallowMultipleComponent]
    public sealed class OfflineDeviceView : MonoBehaviour
    {
        [SerializeField] private OfflineSimulationDriver _driver;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private DeviceMotionView _view;
        [SerializeField] private DeviceEmitterView _emitter;
        private AbilityService _abilities;
        private OfflineMagnetismComposition _magnetism;
        private OfflineWindComposition _wind;
        private CharacterController _controller;
        private readonly DeviceConfirmationCursor _actions = new DeviceConfirmationCursor(false);
        private readonly DeviceConfirmationCursor _magnetic = new DeviceConfirmationCursor(false);
        private readonly DeviceConfirmationCursor _windActions = new DeviceConfirmationCursor(false);

        private bool Active => _driver && _driver.isActiveAndEnabled && _abilities != null
            && _abilities.IsActive && (_driver.Life == null || _driver.Life.State == PlayerLifeState.Active);

        private void OnEnable()
        {
            if (_input) { _input.SelectedAbilityChanged += OnSelected; _controller = _input.GetComponent<CharacterController>(); }
            if (_driver)
            {
                _driver.DeviceChanged += OnDevice;
                _magnetism = _driver.GetComponent<OfflineMagnetismComposition>();
                _wind = _driver.GetComponent<OfflineWindComposition>();
                if (_magnetism) _magnetism.Resolved += OnMagnetism;
                if (_wind) _wind.Resolved += OnWind;
            }
            Bind(); RefreshEmitter();
        }
        private void Bind()
        {
            var next = _driver && _driver.isActiveAndEnabled ? _driver.Abilities : null;
            if (ReferenceEquals(next, _abilities)) return;
            if (_abilities != null) _abilities.AbilityResolved -= OnAction;
            _abilities = next;
            _actions.Reset(); _magnetic.Reset(); _windActions.Reset();
            if (_view) _view.ResetPresentation();
            if (_abilities != null) _abilities.AbilityResolved += OnAction;
        }
        private void OnAction(ActionResult result)
        {
            if (_abilities == null || result.Command.Player != _abilities.State.Player
                || result.Command.Generation != _abilities.Generation) return;
            if (_actions.Observe(result.Command.Generation, result.Command.Sequence, result.Accepted, Active) && _view)
                _view.Confirm();
        }
        private void OnMagnetism(MagneticResolution result)
        {
            if (_abilities == null || result.Command.Player != (int)_abilities.State.Player.Value) return;
            if (_magnetic.Observe(_abilities.Generation, result.Command.Sequence,
                result.Reason == MagneticReason.Accepted, Active) && _view) _view.Confirm();
        }
        private void OnWind(WindResolution result)
        {
            if (_abilities == null || result.Command.Player != (int)_abilities.State.Player.Value
                || result.Command.PlayerGeneration != _abilities.Generation) return;
            if (_windActions.Observe(result.Command.Epoch, result.Command.Sequence,
                result.Reason == WindReason.Accepted, Active) && _view) _view.Confirm();
        }
        private void OnSelected(AbilityKind kind) => RefreshEmitter();
        private void OnDevice(DeviceAssemblySnapshot state) => RefreshEmitter();
        private void RefreshEmitter()
        {
            if (_emitter) _emitter.Present(_input && _abilities != null ? _input.SelectedAbility : AbilityKind.None,
                _driver ? _driver.DeviceSnapshot : default, _view ? _view.Settings.EmissionIntensity : 0f);
        }
        private void LateUpdate()
        {
            Bind();
            if (_view)
            {
                Vector3 velocity = Active && _controller && _controller.enabled ? _controller.velocity : Vector3.zero;
                if (_input) velocity = _input.transform.InverseTransformDirection(velocity);
                _view.SetMotion(velocity, _driver && _driver.Life != null && _driver.Life.State == PlayerLifeState.Downed);
            }
            RefreshEmitter(); // también permite ajustar el dato en Play
        }
        private void OnDisable()
        {
            if (_abilities != null) _abilities.AbilityResolved -= OnAction;
            if (_input) _input.SelectedAbilityChanged -= OnSelected;
            if (_driver) _driver.DeviceChanged -= OnDevice;
            if (_magnetism) _magnetism.Resolved -= OnMagnetism;
            if (_wind) _wind.Resolved -= OnWind;
            _abilities = null; _magnetism = null; _wind = null; _controller = null;
            _actions.Reset(); _magnetic.Reset(); _windActions.Reset();
            if (_view) _view.ResetPresentation();
            if (_emitter) _emitter.Present(AbilityKind.None, default, 0f);
        }
    }
}
