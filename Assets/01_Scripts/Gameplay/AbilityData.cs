using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    // Balance compartido; el estado de recarga pertenece al servicio, nunca al asset.
    [CreateAssetMenu(menuName = "Fracture/Ability Data")]
    public sealed class AbilityData : ScriptableObject
    {
        [SerializeField] private ManipulationCapabilities _capability = ManipulationCapabilities.Push;
        [SerializeField, Min(0.01f)] private float _range = 10f;
        [SerializeField, Min(0f)] private float _cooldown = 0.6f;
        [SerializeField, Min(0.01f)] private float _impulse = 80f;
        [SerializeField, Min(0.01f)] private float _maxSpeed = 12f;
        [SerializeField, Min(0.01f)] private float _maxMass = 80f;
        [SerializeField, Min(0.01f)] private float _duration = 5f;
        [SerializeField] private float _gravityFactor = -0.15f;
        [SerializeField, Min(0.01f)] private float _maxRiseSpeed = 1.5f;
        [SerializeField, Min(0.01f)] private float _referenceMass = 25f;
        [SerializeField, Range(0.01f, 1f)] private float _minRiseScale = 0.25f;
        [SerializeField, Min(0f)] private float _additionalDamping = 0.1f;
        public ManipulationCapabilities Capability => _capability;
        public float Range => _range;
        public float Cooldown => _cooldown;
        public float Impulse => _impulse;
        public float MaxSpeed => _maxSpeed;
        public float MaxMass => _maxMass;
        public float Duration => _duration;
        public float GravityFactor => _gravityFactor;
        public float MaxRiseSpeed => _maxRiseSpeed;
        public float ReferenceMass => _referenceMass;
        public float MinRiseScale => _minRiseScale;
        public float AdditionalDamping => _additionalDamping;
        public AbilityKind Kind => _capability == ManipulationCapabilities.Push ? AbilityKind.Push
            : _capability == ManipulationCapabilities.Gravity ? AbilityKind.Gravity : AbilityKind.None;
        public bool IsValid => (_capability == ManipulationCapabilities.Push
            || _capability == ManipulationCapabilities.Gravity)
            && Finite(_range) && _range > 0f && Finite(_cooldown) && _cooldown >= 0f
            && Finite(_maxMass) && _maxMass > 0f
            && (Kind == AbilityKind.Push
                ? Finite(_impulse) && _impulse > 0f && Finite(_maxSpeed) && _maxSpeed > 0f
                : Finite(_duration) && _duration > 0f && Finite(_gravityFactor)
                    && Finite(_maxRiseSpeed) && _maxRiseSpeed > 0f
                    && Finite(_referenceMass) && _referenceMass > 0f
                    && Finite(_minRiseScale) && _minRiseScale > 0f && _minRiseScale <= 1f
                    && Finite(_additionalDamping) && _additionalDamping >= 0f);

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
