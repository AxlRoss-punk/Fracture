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
        }

        public void Simulate(in PlayerInputFrame input, in SimulationStep step)
        {
            if (!isActiveAndEnabled || _model == null || !_controller.enabled)
                return;
            Vector3 displacement = _model.Simulate(input, step, _controller.isGrounded);
            CollisionFlags flags = _controller.Move(displacement);
            _model.ResolveCollisions((flags & CollisionFlags.Below) != 0,
                (flags & CollisionFlags.Above) != 0);
        }
    }
}
