using UnityEngine;

namespace Fracture.Gameplay
{
    [CreateAssetMenu(menuName = "Fracture/Player Movement Data")]
    public sealed class PlayerMovementData : ScriptableObject
    {
        [SerializeField, Min(0f)] private float _walkSpeed = 4.5f;
        [SerializeField, Min(0f)] private float _sprintSpeed = 7f;
        [SerializeField, Min(0.01f)] private float _acceleration = 30f;
        [SerializeField, Min(0f)] private float _jumpHeight = 1.2f;
        [SerializeField] private float _gravity = -20f;
        [SerializeField] private float _groundStickSpeed = -2f;
        [SerializeField, Min(0f)] private float _lookSensitivity = 0.1f;
        [SerializeField, Range(-89f, 89f)] private float _minPitch = -85f;
        [SerializeField, Range(-89f, 89f)] private float _maxPitch = 85f;
        [SerializeField, Range(0f, 90f)] private float _slopeLimit = 45f;
        [SerializeField, Min(0f)] private float _stepOffset = 0.3f;
        [Header("D-064 Resistencia de carrera (0 = sin límite)")]
        [SerializeField, Min(0f)] private float _staminaMax = 0f;
        [SerializeField, Min(0f)] private float _sprintDrain = 20f;
        [SerializeField, Min(0f)] private float _walkRegen = 6f;
        [SerializeField, Min(0f)] private float _idleRegen = 25f;
        [SerializeField, Min(0f)] private float _staminaResumeAt = 30f;
        [SerializeField, Min(0f)] private float _staminaRegenDelay = .8f;

        public float WalkSpeed => _walkSpeed;
        public float SprintSpeed => _sprintSpeed;
        public float Acceleration => _acceleration;
        public float JumpHeight => _jumpHeight;
        public float Gravity => _gravity;
        public float GroundStickSpeed => _groundStickSpeed;
        public float LookSensitivity => _lookSensitivity;
        public float MinPitch => _minPitch;
        public float MaxPitch => _maxPitch;
        public float SlopeLimit => _slopeLimit;
        public float StepOffset => _stepOffset;
        public float StaminaMax => _staminaMax;
        public float SprintDrain => _sprintDrain;
        public float WalkRegen => _walkRegen;
        public float IdleRegen => _idleRegen;
        public float StaminaResumeAt => _staminaResumeAt;
        public float StaminaRegenDelay => _staminaRegenDelay;
        /// <summary>D-064: la carrera tiene límite solo si hay resistencia máxima configurada.</summary>
        public bool UsesStamina => _staminaMax > 0f;

        public bool IsValid => Finite(_walkSpeed) && _walkSpeed >= 0f
            && Finite(_sprintSpeed) && _sprintSpeed >= _walkSpeed
            && Finite(_acceleration) && _acceleration > 0f
            && Finite(_jumpHeight) && _jumpHeight >= 0f
            && Finite(_gravity) && _gravity < 0f
            && Finite(_groundStickSpeed) && _groundStickSpeed < 0f
            && Finite(_lookSensitivity) && _lookSensitivity >= 0f
            && Finite(_minPitch) && Finite(_maxPitch)
            && _minPitch >= -89f && _maxPitch <= 89f && _minPitch < _maxPitch
            && Finite(_slopeLimit) && _slopeLimit >= 0f && _slopeLimit <= 90f
            && Finite(_stepOffset) && _stepOffset >= 0f
            && Finite(_staminaMax) && _staminaMax >= 0f
            && (_staminaMax == 0f || (Finite(_sprintDrain) && _sprintDrain > 0f
                && Finite(_walkRegen) && _walkRegen >= 0f && Finite(_idleRegen) && _idleRegen >= _walkRegen
                && Finite(_staminaResumeAt) && _staminaResumeAt > 0f && _staminaResumeAt <= _staminaMax
                && Finite(_staminaRegenDelay) && _staminaRegenDelay >= 0f));

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
