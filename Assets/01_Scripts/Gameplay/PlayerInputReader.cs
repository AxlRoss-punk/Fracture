using System;
using Fracture.Contracts;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fracture.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private PlayerMovementData _movementData;
        public PlayerMovementData MovementData => _movementData;
        [SerializeField] private InputActionReference _move;
        [SerializeField] private InputActionReference _look;
        [SerializeField] private InputActionReference _jump;
        [SerializeField] private InputActionReference _sprint;
        [SerializeField] private InputActionReference _attack;
        [SerializeField] private InputActionReference _interact;
        [SerializeField] private InputActionReference _retry;
        [SerializeField] private InputActionReference _previous;
        [SerializeField] private InputActionReference _next;
        private InputAction _previousAction, _nextAction;
        private InputAction _windSelectionAction;
        private string _windBinding;
        private readonly AbilitySelection _selection = new AbilitySelection();
        public AbilityKind SelectedAbility => _selection.Selected;
        private bool _equipmentEnabled, _toggleWeapon;
        private bool _grenadesEnabled, _grenadePrepare, _grenadeThrow, _grenadeGravity;
        public void ConfigureGrenades(bool enabled) { _grenadesEnabled = enabled; _grenadePrepare = _grenadeThrow = false; }
        private ulong _equipmentSequence;
        public event Action InventoryToggled;
        public void ConfigureEquipment(bool enabled) { _equipmentEnabled = enabled; _toggleWeapon = false; }
        private void EquipmentIntent(bool toggle = false)
        { if (_equipmentEnabled) { _equipmentSequence = checked(_equipmentSequence + 1); _toggleWeapon = toggle; } }
        public event Action<AbilityKind> SelectedAbilityChanged
        {
            add => _selection.SelectedAbilityChanged += value;
            remove => _selection.SelectedAbilityChanged -= value;
        }
        private InputAction _moveAction, _lookAction, _jumpAction, _sprintAction;
        private ulong _producedJumps, _consumedJumps;
        private InputAction _attackAction;
        private InputAction _interactAction;
        private InputAction _retryAction;
        private bool _gameplayEnabled = true;
        public bool HasRetryBinding => Valid(_retry, "Retry", "Button");
        public bool RetryHeld => enabled && gameObject.activeInHierarchy && (_scriptedInput != null
            ? _scriptedRetry : _focused && _retryAction != null && _retryAction.IsPressed());
        private ulong _producedAbilities, _consumedAbilities;
        private bool _focused;
        private bool _discardLook;
        private ulong _producedRemovals, _consumedRemovals, _producedMagneticResets, _consumedMagneticResets;
        public MagneticPolarity SelectedPolarity { get; private set; } = MagneticPolarity.Positive;
        public bool MagnetismAvailable => _selection.MagnetismAvailable;
        public bool WindAvailable => _selection.WindAvailable;
        public void SetDevicePermissions(DeviceAssemblySnapshot state)
        { _selection.SetBaseShotAvailable(false); _selection.SetPermissions(state); DiscardPendingActions(); }
        public void SetCampaignPermissions(AbilityPermissionSnapshot state)
        { _selection.SetPermissionPolicy(new AbilityPermissionPolicy(state)); DiscardPendingActions(); }
        public void SetBaseShotAvailable(bool available) { _selection.SetBaseShotAvailable(available); DiscardPendingActions(); }
        public bool IsAbilityAvailable(AbilityKind kind) => _selection.IsAvailable(kind);
        public void SetAbilityAvailable(AbilityKind kind, bool available) => _selection.SetAvailable(kind, available);
        public void SelectAbility(AbilityKind kind) => _selection.Select(kind);
        public string WindSelectionLabel => _windSelectionAction?.GetBindingDisplayString() ?? string.Empty;
        public bool SetWindAvailable(bool available, string binding = null)
        {
            _windSelectionAction?.Dispose(); _windSelectionAction = null;
            _windBinding = available ? binding : null;
            bool configured = available && ConfigureWindBinding();
            _selection.SetWindAvailable(configured);
            DiscardPendingActions();
            return configured;
        }
        private bool ConfigureWindBinding()
        {
            if (string.IsNullOrWhiteSpace(_windBinding)) return false;
            try
            {
                _windSelectionAction = new InputAction("SelectWind", InputActionType.Button, _windBinding);
                _windSelectionAction.performed += OnWindSelected;
                _windSelectionAction.Enable();
                return true;
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException)
            {
                _windSelectionAction?.Dispose(); _windSelectionAction = null;
                return false;
            }
        }
        private void OnWindSelected(InputAction.CallbackContext context)
        { if (Capturing) { _selection.SelectWind(); EquipmentIntent(); } }
        public event Action<MagneticPolarity> MagneticPolarityChanged;
        public void SetMagnetismAvailable(bool available)
        {
            _selection.SetMagnetismAvailable(available);
            _consumedRemovals = _producedRemovals;
            _consumedMagneticResets = _producedMagneticResets;
        }
        public Vector2 Orientation { get; private set; }
        private IScriptedPlayerInput _scriptedInput;
        private bool _scriptedRetry;

        /// <summary>QA explícito. No serializado; null conserva la ruta de dispositivos íntegra.</summary>
        public IScriptedPlayerInput ScriptedInput
        {
            get => _scriptedInput;
            set
            {
                DiscardPendingActions();
                _scriptedRetry = false;
                _scriptedInput = value;
            }
        }

        private void Awake()
        {
            Orientation = new Vector2(transform.eulerAngles.y, 0f);
            _scriptedInput = SimulationInstrumentation.BootInput;
        }

        private void OnEnable()
        {
            if (_movementData == null || !_movementData.IsValid
                || !Valid(_move, "Move", "Vector2") || !Valid(_look, "Look", "Vector2")
                || !Valid(_jump, "Jump", "Button") || !Valid(_sprint, "Sprint", "Button")
                || !Valid(_attack, "Attack", "Button")
                || !Valid(_interact, "Interact", "Button")
                || (_retry != null && !HasRetryBinding)
                || !Valid(_previous, "Previous", "Button") || !Valid(_next, "Next", "Button"))
            {
                Debug.LogError("PlayerInputReader requiere datos válidos y Move/Look/Jump/Sprint/Attack/Interact/Previous/Next del mapa Player.", this);
                enabled = false;
                return;
            }
            // Copias privadas: habilitar/deshabilitar este lector no altera otros consumidores.
            _moveAction = Clone(_move);
            _lookAction = Clone(_look);
            _jumpAction = Clone(_jump);
            _sprintAction = Clone(_sprint);
            _jumpAction.performed += OnJump;
            _attackAction = Clone(_attack);
            // IsPressed lee el botón desde el primer paso, aunque el asset tenga Hold.
            _interactAction = Clone(_interact);
            // Opcional en sandbox; el conductor con misión exige esta referencia.
            if (_retry != null) { _retryAction = Clone(_retry); _retryAction.Enable(); }
            _attackAction.performed += OnAttack;
            _previousAction = Clone(_previous);
            _nextAction = Clone(_next);
            _previousAction.performed += OnPrevious;
            _nextAction.performed += OnNext;
            _previousAction.Enable();
            _nextAction.Enable();
            _attackAction.Enable();
            _interactAction.Enable();
            _moveAction.Enable();
            _lookAction.Enable();
            _jumpAction.Enable();
            _sprintAction.Enable();
            if (_windBinding != null && _windSelectionAction == null)
                _selection.SetWindAvailable(ConfigureWindBinding());
            _focused = Application.isFocused;
            SetCursorCaptured(_focused && _gameplayEnabled);
        }

        private static bool Valid(InputActionReference reference, string name, string controlType)
        {
            return reference != null && reference.action != null
                && reference.action.name == name && reference.action.actionMap?.name == "Player"
                && reference.action.expectedControlType == controlType
                && (controlType != "Button" || reference.action.type == InputActionType.Button);
        }

        private static InputAction Clone(InputActionReference reference)
        {
            var action = reference.action.Clone();
            action.bindingMask = InputBinding.MaskByGroup("Keyboard&Mouse");
            return action;
        }

        private bool Capturing => _scriptedInput == null && isActiveAndEnabled && _focused && _gameplayEnabled
            && Cursor.lockState == CursorLockMode.Locked && _moveAction != null;
        public bool IsCapturing => _scriptedInput != null
            ? isActiveAndEnabled && _gameplayEnabled : Capturing;

        private void OnJump(InputAction.CallbackContext context)
        {
            if (Capturing)
                ++_producedJumps;
        }

        private void OnAttack(InputAction.CallbackContext context)
        {
            if (Capturing)
                ++_producedAbilities;
        }

        private void OnPrevious(InputAction.CallbackContext context)
        {
            if (Capturing)
            { _selection.SelectPrevious(); EquipmentIntent(); }
        }

        private void OnNext(InputAction.CallbackContext context)
        {
            if (Capturing)
            { _selection.SelectNext(); EquipmentIntent(); }
        }

        /// <summary>Descarta entrada pendiente sin reutilizar identidades al derribar/reaparecer.</summary>
        public void DiscardPendingActions()
        {
            _toggleWeapon = false;
            _grenadePrepare = _grenadeThrow = false;
            _consumedJumps = _producedJumps;
            _consumedAbilities = _producedAbilities;
            _consumedRemovals = _producedRemovals;
            _consumedMagneticResets = _producedMagneticResets;
        }

        private void Update()
        {
            if (_scriptedInput != null) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                SetCursorCaptured(false);
            else if (_gameplayEnabled && _focused && Cursor.lockState != CursorLockMode.Locked
                && Mouse.current?.leftButton.wasPressedThisFrame == true)
                SetCursorCaptured(true);

            if (!Capturing)
            {
                DiscardPendingActions();
                return;
            }
            if (Keyboard.current?.digit0Key.wasPressedThisFrame == true) { _selection.Select(AbilityKind.BaseShot); EquipmentIntent(); }
            if (_equipmentEnabled && Keyboard.current?.vKey.wasPressedThisFrame == true) EquipmentIntent(true);
            if (_equipmentEnabled && Keyboard.current?.tabKey.wasPressedThisFrame == true) InventoryToggled?.Invoke();
            if (_grenadesEnabled)
            {
                if (Keyboard.current?.digit1Key.wasPressedThisFrame == true) _grenadeGravity = false;
                if (Keyboard.current?.digit2Key.wasPressedThisFrame == true) _grenadeGravity = true;
                if (Keyboard.current?.fKey.wasPressedThisFrame == true) _grenadePrepare = true;
                if (Keyboard.current?.gKey.wasPressedThisFrame == true) _grenadeThrow = true;
            }
            if (_selection.MagnetismAvailable)
            {
                if (Keyboard.current?.digit3Key.wasPressedThisFrame == true) SelectMagnetism(MagneticPolarity.Positive);
                if (Keyboard.current?.digit4Key.wasPressedThisFrame == true) SelectMagnetism(MagneticPolarity.Negative);
                if (SelectedAbility == AbilityKind.Magnetism)
                {
                    if (Mouse.current?.rightButton.wasPressedThisFrame == true) ++_producedRemovals;
                    if (Keyboard.current?.backspaceKey.wasPressedThisFrame == true) ++_producedMagneticResets;
                }
            }
            if (_discardLook)
            {
                _discardLook = false;
                return;
            }
            // El delta del ratón ya representa desplazamiento: no multiplicar por deltaTime.
            Orientation = PlayerMovementModel.ApplyLook(Orientation,
                _lookAction.ReadValue<Vector2>(), _movementData);
        }

        /// <summary>Consume como máximo un flanco de cada acción; no repite salto ni habilidad.</summary>
        public PlayerInputFrame ConsumeFrame()
        {
            if (!Capturing)
            {
                DiscardPendingActions();
                return new PlayerInputFrame(Vector2.zero, Orientation.x, Orientation.y, false, false,
                    _consumedJumps, selectedAbility: SelectedAbility, retryHeld: RetryHeld);
            }
            bool jump = _consumedJumps < _producedJumps;
            if (jump)
                ++_consumedJumps;
            bool ability = _consumedAbilities < _producedAbilities;
            if (ability)
                ++_consumedAbilities;
            bool remove = _consumedRemovals < _producedRemovals;
            bool reset = _consumedMagneticResets < _producedMagneticResets;
            if (remove) ++_consumedRemovals;
            if (reset) ++_consumedMagneticResets;
            bool prepare = _grenadePrepare, launch = _grenadeThrow; _grenadePrepare = _grenadeThrow = false;
            return new PlayerInputFrame(_moveAction.ReadValue<Vector2>(), Orientation.x, Orientation.y,
                _sprintAction.IsPressed(), jump, _consumedJumps, ability, _consumedAbilities, SelectedAbility,
                _interactAction.IsPressed(), RetryHeld, SelectedPolarity, remove, reset, _equipmentSequence, _toggleWeapon,
                prepare, launch, _grenadeGravity, Keyboard.current?.qKey.isPressed == true);
        }

        private void SelectMagnetism(MagneticPolarity sign)
        {
            if (SelectedPolarity != sign) { SelectedPolarity = sign; MagneticPolarityChanged?.Invoke(sign); }
            _selection.SelectMagnetism();
            EquipmentIntent();
        }

        /// <summary>Ambos conductores suministran su paso. Sin guion no cambia ni el frame ni los flancos.</summary>
        public PlayerInputFrame ConsumeFrame(in SimulationStep step)
        {
            if (_scriptedInput == null) return ConsumeFrame();
            if (!isActiveAndEnabled) return default;
            PlayerInputFrame frame = _scriptedInput.Sample(step);
            Orientation = new Vector2(frame.Yaw, frame.Pitch);
            bool selected = true;
            switch (frame.SelectedAbility)
            {
                case AbilityKind.Push:
                case AbilityKind.Gravity:
                    selected = _selection.IsAvailable(frame.SelectedAbility);
                    if (selected) _selection.Select(frame.SelectedAbility);
                    break;
                case AbilityKind.Magnetism:
                    selected = _selection.MagnetismAvailable;
                    if (selected) SelectMagnetism(frame.MagneticPolarity);
                    break;
                case AbilityKind.Wind:
                    selected = _selection.WindAvailable;
                    if (selected) _selection.SelectWind();
                    break;
                default:
                    selected = _selection.IsAvailable(frame.SelectedAbility);
                    if (selected) _selection.Select(frame.SelectedAbility);
                    break;
            }
            _scriptedRetry = frame.RetryHeld;
            // R sigue operativa en derribo/victoria. Los demás controles respetan el bloqueo del juego.
            if (_gameplayEnabled)
                return selected ? frame : new PlayerInputFrame(frame.Move, frame.Yaw, frame.Pitch,
                    frame.SprintHeld, frame.JumpPressed, frame.JumpSequence, abilitySequence: frame.AbilitySequence,
                    selectedAbility: frame.SelectedAbility, interactHeld: frame.InteractHeld, retryHeld: frame.RetryHeld,
                    magneticPolarity: frame.MagneticPolarity, shieldHeld: frame.ShieldHeld);
            return new PlayerInputFrame(Vector2.zero, frame.Yaw, frame.Pitch,
                false, false, frame.JumpSequence, abilitySequence: frame.AbilitySequence,
                selectedAbility: frame.SelectedAbility, retryHeld: frame.RetryHeld);
        }

        public void SetGameplayEnabled(bool active, bool releaseCursor = false, bool captureCursor = false)
        {
            _gameplayEnabled = active;
            DiscardPendingActions();
            if (releaseCursor) SetCursorCaptured(false);
            else if (active && captureCursor) SetCursorCaptured(_focused);
        }

        /// <summary>Fija la orientación absoluta y descarta el delta previo del ratón.</summary>
        public void ResetOrientation(float yaw, float pitch = 0f)
        {
            Orientation = new Vector2(Mathf.Repeat(yaw, 360f), pitch);
            DiscardPendingActions();
            _discardLook = true;
        }

        private void SetCursorCaptured(bool captured)
        {
            Cursor.lockState = captured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !captured;
            DiscardPendingActions();
            _discardLook = true;
        }

        private void OnApplicationFocus(bool focused)
        {
            _focused = focused;
            if (!focused)
                SetCursorCaptured(false);
        }

        private void OnDisable()
        {
            _windSelectionAction?.Dispose(); _windSelectionAction = null;
            if (_previousAction != null)
                _previousAction.performed -= OnPrevious;
            if (_nextAction != null)
                _nextAction.performed -= OnNext;
            _previousAction?.Dispose();
            _nextAction?.Dispose();
            _previousAction = _nextAction = null;
            if (_jumpAction != null)
                _jumpAction.performed -= OnJump;
            if (_attackAction != null)
                _attackAction.performed -= OnAttack;
            _attackAction?.Dispose();
            _interactAction?.Dispose();
            _retryAction?.Dispose();
            _retryAction = null;
            _interactAction = null;
            _attackAction = null;
            _moveAction?.Dispose();
            _lookAction?.Dispose();
            _jumpAction?.Dispose();
            _sprintAction?.Dispose();
            _moveAction = _lookAction = _jumpAction = _sprintAction = null;
            SetCursorCaptured(false);
        }
    }
}
