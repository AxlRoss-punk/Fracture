using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    // Estado por jugador; no consulta escena, entrada, reloj ni modifica el asset.
    public sealed class PlayerMovementModel
    {
        private readonly PlayerMovementData _data;
        private ulong _lastJumpSequence;
        public Vector3 HorizontalVelocity { get; private set; }
        public float VerticalVelocity { get; private set; }
        public bool IsGrounded { get; private set; }

        public PlayerMovementModel(PlayerMovementData data)
        {
            if (data == null || !data.IsValid)
                throw new ArgumentException("Datos de movimiento ausentes o inválidos.", nameof(data));
            _data = data;
        }

        public Vector3 Simulate(in PlayerInputFrame input, in SimulationStep step, bool grounded)
        {
            if (step.DeltaTime <= 0f)
                throw new ArgumentException("El paso debe tener duración positiva.", nameof(step));

            IsGrounded = grounded && VerticalVelocity <= 0f;
            bool newJump = input.JumpPressed && input.JumpSequence > _lastJumpSequence;
            if (newJump)
                _lastJumpSequence = input.JumpSequence;

            var move = Vector2.ClampMagnitude(input.Move, 1f);
            float speed = input.SprintHeld ? _data.SprintSpeed : _data.WalkSpeed;
            Vector3 target = Quaternion.Euler(0f, input.Yaw, 0f)
                * new Vector3(move.x, 0f, move.y) * speed;
            HorizontalVelocity = Vector3.MoveTowards(HorizontalVelocity, target,
                _data.Acceleration * step.DeltaTime);

            float verticalDisplacement;
            if (IsGrounded && !newJump)
            {
                VerticalVelocity = _data.GroundStickSpeed;
                verticalDisplacement = VerticalVelocity * step.DeltaTime;
            }
            else
            {
                if (IsGrounded && newJump)
                {
                    VerticalVelocity = Mathf.Sqrt(-2f * _data.Gravity * _data.JumpHeight);
                    IsGrounded = false;
                }
                // Integra la aceleración para que la altura no dependa del paso elegido.
                verticalDisplacement = VerticalVelocity * step.DeltaTime
                    + 0.5f * _data.Gravity * step.DeltaTime * step.DeltaTime;
                VerticalVelocity += _data.Gravity * step.DeltaTime;
            }
            return HorizontalVelocity * step.DeltaTime + Vector3.up * verticalDisplacement;
        }

        public void ResolveCollisions(bool below, bool above)
        {
            if (above && VerticalVelocity > 0f)
                VerticalVelocity = 0f;
            IsGrounded = below && VerticalVelocity <= 0f;
            if (IsGrounded)
                VerticalVelocity = _data.GroundStickSpeed;
        }

        public void ResetMotion()
        {
            HorizontalVelocity = Vector3.zero;
            VerticalVelocity = 0f;
            IsGrounded = false;
            // Las secuencias siguen creciendo; no se reutilizan flancos de la vida anterior.
        }

        public static Vector2 ApplyLook(Vector2 orientation, Vector2 delta, PlayerMovementData data)
        {
            return new Vector2(Mathf.Repeat(orientation.x + delta.x * data.LookSensitivity, 360f),
                Mathf.Clamp(orientation.y - delta.y * data.LookSensitivity, data.MinPitch, data.MaxPitch));
        }
    }
}
