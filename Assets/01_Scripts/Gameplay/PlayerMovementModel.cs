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
        private PlayerStaminaState _stamina;
        /// <summary>D-064: resistencia de carrera (HUD).</summary>
        public PlayerStaminaState Stamina => _stamina;
        /// <summary>D-064: si el último paso corrió de verdad (camuflaje y HUD).</summary>
        public bool SprintingEffective { get; private set; }

        public PlayerMovementModel(PlayerMovementData data)
        {
            if (data == null || !data.IsValid)
                throw new ArgumentException("Datos de movimiento ausentes o inválidos.", nameof(data));
            _data = data;
            _stamina = PlayerStaminaState.Full(data);
        }

        public Vector3 Simulate(in PlayerInputFrame input, in SimulationStep step, bool grounded)
        {
            if (step.DeltaTime <= 0f)
                throw new ArgumentException("El paso debe tener duración positiva.", nameof(step));

            IsGrounded = grounded && VerticalVelocity <= 0f;
            bool newJump = input.JumpPressed && input.JumpSequence > _lastJumpSequence;
            if (newJump)
                _lastJumpSequence = input.JumpSequence;

            Vector3 velocity = HorizontalVelocity + Vector3.up * VerticalVelocity;
            SprintingEffective = PlayerStaminaRules.Step(_data, ref _stamina, input.SprintHeld, input.Move, IsGrounded, step.DeltaTime);
            Vector3 displacement = Integrate(_data, input.Move, input.Yaw, SprintingEffective,
                newJump, step.DeltaTime, IsGrounded, ref velocity);
            HorizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);
            VerticalVelocity = velocity.y;
            if (IsGrounded && newJump) IsGrounded = false;
            return displacement;
        }

        /// <summary>Cálculo común; Fusion conserva velocity/grounded en su estado rebobinable.</summary>
        public static Vector3 Integrate(PlayerMovementData data, Vector2 movement, float yaw, bool sprint,
            bool jump, float deltaTime, bool grounded, ref Vector3 velocity)
        {
            grounded &= velocity.y <= 0f;
            var move = Vector2.ClampMagnitude(movement, 1f);
            float speed = sprint ? data.SprintSpeed : data.WalkSpeed;
            Vector3 target = Quaternion.Euler(0f, yaw, 0f)
                * new Vector3(move.x, 0f, move.y) * speed;
            Vector3 horizontal = Vector3.MoveTowards(new Vector3(velocity.x, 0f, velocity.z), target,
                data.Acceleration * deltaTime);

            float verticalDisplacement;
            if (grounded && !jump)
            {
                velocity.y = data.GroundStickSpeed;
                verticalDisplacement = velocity.y * deltaTime;
            }
            else
            {
                if (grounded && jump)
                    velocity.y = Mathf.Sqrt(-2f * data.Gravity * data.JumpHeight);
                // Integra la aceleración para que la altura no dependa del paso elegido.
                verticalDisplacement = velocity.y * deltaTime + 0.5f * data.Gravity * deltaTime * deltaTime;
                velocity.y += data.Gravity * deltaTime;
            }
            velocity.x = horizontal.x;
            velocity.z = horizontal.z;
            return horizontal * deltaTime + Vector3.up * verticalDisplacement;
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
            _stamina = PlayerStaminaState.Full(_data); // D-064: reaparecer devuelve la resistencia llena.
            SprintingEffective = false;
            // Las secuencias siguen creciendo; no se reutilizan flancos de la vida anterior.
        }

        public static Vector2 ApplyLook(Vector2 orientation, Vector2 delta, PlayerMovementData data)
        {
            return new Vector2(Mathf.Repeat(orientation.x + delta.x * data.LookSensitivity, 360f),
                Mathf.Clamp(orientation.y - delta.y * data.LookSensitivity, data.MinPitch, data.MaxPitch));
        }
    }
}
