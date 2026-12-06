using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    [DisallowMultipleComponent, RequireComponent(typeof(CharacterController))]
    public sealed class FpsMotor : MonoBehaviour, IPlayerMotor
    {
        [SerializeField] private PlayerMovementData _movementData;
        private CharacterController _controller;
        private PlayerMovementModel _model;
        private bool _groundingNeedsRefresh;
        /// <summary>D-064: resistencia de carrera del jugador local (HUD).</summary>
        public float StaminaFraction => _model != null ? PlayerStaminaRules.Fraction(_movementData, _model.Stamina) : 1f;
        public bool StaminaExhausted => _model != null && _model.Stamina.Exhausted;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (_movementData == null || !_movementData.IsValid)
            {
                Debug.LogError("FpsMotor requiere PlayerMovementData válido.", this);
                enabled = false;
                return;
            }
            _model = new PlayerMovementModel(_movementData);
            _controller.slopeLimit = _movementData.SlopeLimit;
            _controller.stepOffset = _movementData.StepOffset;
        }

        public void Simulate(in PlayerInputFrame input, in SimulationStep step)
        {
            if (!isActiveAndEnabled || _model == null || !_controller.enabled)
                return;
            // isGrounded describe el último Move, que tras Relocate pertenece a la pose anterior.
            Vector3 displacement = _model.Simulate(input, step,
                !_groundingNeedsRefresh && _controller.isGrounded);
            CollisionFlags flags = _controller.Move(displacement);
            _groundingNeedsRefresh = false;
            _model.ResolveCollisions((flags & CollisionFlags.Below) != 0,
                (flags & CollisionFlags.Above) != 0);
        }

        /// <summary>Pose de raíz previamente comprobada por el puerto físico; no borra recargas.</summary>
        public void Relocate(in Pose pose, PlayerInputReader input, Transform cameraPivot)
        {
            if (!_controller) _controller = GetComponent<CharacterController>();
            _controller.enabled = false;
            try
            {
                float yaw = pose.rotation.eulerAngles.y;
                transform.SetPositionAndRotation(pose.position, Quaternion.Euler(0f, yaw, 0f));
                _model?.ResetMotion();
                _groundingNeedsRefresh = true;
                input.ResetOrientation(yaw);
                cameraPivot.localRotation = Quaternion.identity;
            }
            finally { _controller.enabled = true; }
        }
    }
}
