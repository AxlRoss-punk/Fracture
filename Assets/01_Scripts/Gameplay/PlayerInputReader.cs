using Fracture.Contracts;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fracture.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private PlayerMovementData _movementData;
        [SerializeField] private InputActionReference _move;
        [SerializeField] private InputActionReference _look;
        [SerializeField] private InputActionReference _jump;
        [SerializeField] private InputActionReference _sprint;
        private InputAction _moveAction, _lookAction, _jumpAction, _sprintAction;
        private ulong _producedJumps, _consumedJumps;
        private bool _focused;
        private bool _discardLook;
        public Vector2 Orientation { get; private set; }

        private void Awake()
        {
            Orientation = new Vector2(transform.eulerAngles.y, 0f);
        }

        private void OnEnable()
        {
            if (_movementData == null || !_movementData.IsValid
                || !Valid(_move, "Move", "Vector2") || !Valid(_look, "Look", "Vector2")
                || !Valid(_jump, "Jump", "Button") || !Valid(_sprint, "Sprint", "Button"))
            {
                Debug.LogError("PlayerInputReader requiere datos válidos y Move/Look/Jump/Sprint del mapa Player.", this);
                enabled = false;
                return;
            }
            // Copias privadas: habilitar/deshabilitar este lector no altera otros consumidores.
            _moveAction = Clone(_move);
            _lookAction = Clone(_look);
            _jumpAction = Clone(_jump);
            _sprintAction = Clone(_sprint);
            _jumpAction.performed += OnJump;
            _moveAction.Enable();
            _lookAction.Enable();
            _jumpAction.Enable();
            _sprintAction.Enable();
            _focused = Application.isFocused;
            SetCursorCaptured(_focused);
        }

        private static bool Valid(InputActionReference reference, string name, string controlType)
        {
            return reference != null && reference.action != null
                && reference.action.name == name && reference.action.actionMap?.name == "Player"
                && reference.action.expectedControlType == controlType;
        }

        private static InputAction Clone(InputActionReference reference)
        {
            var action = reference.action.Clone();
            action.bindingMask = InputBinding.MaskByGroup("Keyboard&Mouse");
            return action;
        }

        private bool Capturing => isActiveAndEnabled && _focused
            && Cursor.lockState == CursorLockMode.Locked && _moveAction != null;

        private void OnJump(InputAction.CallbackContext context)
        {
            if (Capturing)
                ++_producedJumps;
        }

        private void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                SetCursorCaptured(false);
            else if (_focused && Cursor.lockState != CursorLockMode.Locked
                && Mouse.current?.leftButton.wasPressedThisFrame == true)
                SetCursorCaptured(true);

            if (!Capturing)
            {
                _consumedJumps = _producedJumps;
                return;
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

        /// <summary>Consume como máximo un flanco pendiente; varias llamadas no repiten el mismo salto.</summary>
        public PlayerInputFrame ConsumeFrame()
        {
            if (!Capturing)
            {
                _consumedJumps = _producedJumps;
                return new PlayerInputFrame(Vector2.zero, Orientation.x, Orientation.y, false, false, _consumedJumps);
            }
            bool jump = _consumedJumps < _producedJumps;
            if (jump)
                ++_consumedJumps;
            return new PlayerInputFrame(_moveAction.ReadValue<Vector2>(), Orientation.x, Orientation.y,
                _sprintAction.IsPressed(), jump, _consumedJumps);
        }

        private void SetCursorCaptured(bool captured)
        {
            Cursor.lockState = captured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !captured;
            _consumedJumps = _producedJumps;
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
            if (_jumpAction != null)
                _jumpAction.performed -= OnJump;
            _moveAction?.Dispose();
            _lookAction?.Dispose();
            _jumpAction?.Dispose();
            _sprintAction?.Dispose();
            _moveAction = _lookAction = _jumpAction = _sprintAction = null;
            SetCursorCaptured(false);
        }
    }
}
