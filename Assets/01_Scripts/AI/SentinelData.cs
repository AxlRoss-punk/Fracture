using UnityEngine;

namespace Fracture.AI
{
    // Balance compartido; los acumuladores de cada Centinela pertenecen al cerebro.
    [CreateAssetMenu(menuName = "Fracture/AI/Sentinel Data")]
    public sealed class SentinelData : ScriptableObject
    {
        [SerializeField, Min(0.01f)] private float _patrolSpeed = 2.5f;
        [SerializeField, Min(0.01f)] private float _chaseSpeed = 3.8f;
        [SerializeField, Min(0.01f)] private float _detectionRange = 12f;
        [SerializeField, Range(0.01f, 360f)] private float _fieldOfViewDegrees = 110f;
        [SerializeField, Min(0f)] private float _proximityRadius = 2.5f;
        [SerializeField, Min(0f)] private float _detectionDelay = 0.3f;
        [SerializeField, Min(0f)] private float _loseSightTime = 2.5f;
        [SerializeField, Min(0f)] private float _searchDuration = 3f;
        [SerializeField, Min(0f)] private float _patrolWaitTime = 1f;
        [SerializeField, Min(0.01f)] private float _arrivalTolerance = 0.5f;
        [SerializeField, Min(0.01f)] private float _maxTravelTime = 15f;
        [SerializeField, Min(0.01f)] private float _eyeHeight = 1.5f;
        [SerializeField, Min(0.01f)] private float _repathInterval = 0.25f;
        [SerializeField, Tooltip("Configurar las capas que bloquean la visión según el proyecto, excluyendo jugador y Centinela. La máscara vacía (0) es inválida.")]
        private LayerMask _occluderMask = 0;
        public float PatrolSpeed => _patrolSpeed;
        public float ChaseSpeed => _chaseSpeed;
        public float DetectionRange => _detectionRange;
        public float FieldOfViewDegrees => _fieldOfViewDegrees;
        public float ProximityRadius => _proximityRadius;
        public float DetectionDelay => _detectionDelay;
        public float LoseSightTime => _loseSightTime;
        public float SearchDuration => _searchDuration;
        public float PatrolWaitTime => _patrolWaitTime;
        public float ArrivalTolerance => _arrivalTolerance;
        public float MaxTravelTime => _maxTravelTime;
        public float EyeHeight => _eyeHeight;
        public float RepathInterval => _repathInterval;
        public LayerMask OccluderMask => _occluderMask;
        public bool IsValid => Finite(_patrolSpeed) && _patrolSpeed > 0f
            && Finite(_chaseSpeed) && _chaseSpeed >= _patrolSpeed
            && Finite(_detectionRange) && _detectionRange > 0f
            && Finite(_fieldOfViewDegrees) && _fieldOfViewDegrees > 0f && _fieldOfViewDegrees <= 360f
            && Finite(_proximityRadius) && _proximityRadius >= 0f && _proximityRadius <= _detectionRange
            && Finite(_detectionDelay) && _detectionDelay >= 0f
            && Finite(_loseSightTime) && _loseSightTime >= 0f
            && Finite(_searchDuration) && _searchDuration >= 0f
            && Finite(_patrolWaitTime) && _patrolWaitTime >= 0f
            && Finite(_arrivalTolerance) && _arrivalTolerance > 0f
            && Finite(_maxTravelTime) && _maxTravelTime > 0f
            && Finite(_eyeHeight) && _eyeHeight > 0f
            && Finite(_repathInterval) && _repathInterval > 0f
            && _occluderMask.value != 0;

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
