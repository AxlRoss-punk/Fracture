using UnityEngine;

namespace Fracture.AI
{
    public enum SentinelKind { Sentinel, Guardian }
    public enum SentinelActivationPolicy { AfterReceptor, AtStart }

    // Balance compartido; los acumuladores de cada Centinela pertenecen al cerebro.
    [CreateAssetMenu(menuName = "Fracture/AI/Sentinel Data")]
    public sealed class SentinelData : ScriptableObject
    {
        [SerializeField] private SentinelKind _kind = SentinelKind.Sentinel;
        [SerializeField] private SentinelActivationPolicy _activationPolicy = SentinelActivationPolicy.AfterReceptor;
        [SerializeField, Min(.01f)] private float _stunSeconds = 1.5f, _stunImmunitySeconds = 2f;
        [SerializeField, Min(.01f)] private float _guardianStunSeconds = .75f, _guardianStunImmunitySeconds = 3f;
        public SentinelActivationPolicy ActivationPolicy => _activationPolicy;
        public float StunSeconds => _kind == SentinelKind.Guardian ? _guardianStunSeconds : _stunSeconds;
        public float StunImmunitySeconds => _kind == SentinelKind.Guardian ? _guardianStunImmunitySeconds : _stunImmunitySeconds;
        public bool HasValidStunProfile => Finite(StunSeconds) && StunSeconds > 0f && Finite(StunImmunitySeconds) && StunImmunitySeconds >= 0f;
        [SerializeField, Min(0f), Tooltip("0 conserva la masa del prefab. El Guardián usa una masa de perfil positiva.")]
        private float _bodyMassOverride;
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
        [SerializeField, Min(0.01f)] private float _settleSpeed = 0.3f;
        [SerializeField, Min(0f)] private float _settleTime = 0.5f;
        [SerializeField, Min(0.01f)] private float _navMeshSnapDistance = 0.6f;
        [SerializeField, Min(0.01f)] private float _strandedTime = 10f;
        [SerializeField, Min(0f)] private float _impactMinSpeed = 1f;
        [SerializeField, Min(0f)] private float _impactMinMass = 5f;
        [SerializeField, Min(0.01f)] private float _impactMinMomentum = 40f;
        [SerializeField, Min(0.01f)] private float _catchDistance = 1.2f;
        [SerializeField, Min(0.01f)] private float _catchHeight = 1.5f;
        [SerializeField, Tooltip("D-063: false en los microrrobots de emboscada (solo rayo, no capturan al tocar).")]
        private bool _canCatch = true;
        [SerializeField, Range(0, 31)] private int _neutralizedBodyLayer = 11;
        [SerializeField, Min(0.01f)] private float _adhesionSeconds = 4f;
        [SerializeField, Min(0.01f)] private float _adhesionImmunitySeconds = 2f;
        [Header("D-060: rayo (habilitar solo en perfiles de jefes de N1, N2 y N3)")]
        [SerializeField] private bool _beamEnabled;
        [SerializeField, Min(.01f)] private float _beamWarningSeconds = 1.2f, _beamPulseInterval = 1f, _beamCooldownSeconds = 3.5f;
        [SerializeField, Min(.01f)] private float _beamRange = 10f, _beamDamage = 15f;
        public GuardianBeamSettings BeamSettings => new GuardianBeamSettings(_beamEnabled,
            _beamWarningSeconds, _beamPulseInterval, _beamCooldownSeconds, _beamRange, _beamDamage);
        [Header("D-059: alerta (requiere estabilizadores asignados al Centinela)")]
        [SerializeField] private bool _alertEnabled = false;
        [SerializeField, Min(0.01f)] private float _alertEnterRadius = 6f, _alertExitRadius = 7f, _alertPulseRadius = 10f;
        [SerializeField, Min(0.01f)] private float _alertPulseSeconds = 6f;
        [SerializeField, Min(1f)] private float _alertRangeMultiplier = 1.15f, _alertChaseMultiplier = 1.10f;
        public SentinelAlertSettings AlertSettings => new SentinelAlertSettings(_alertEnabled, _alertEnterRadius,
            _alertExitRadius, _alertPulseRadius, _alertPulseSeconds, _alertRangeMultiplier, _alertChaseMultiplier);
        public float AdhesionSeconds => _adhesionSeconds;
        public SentinelKind Kind => _kind;
        public float BodyMassOverride => _bodyMassOverride;
        public float AdhesionImmunitySeconds => _adhesionImmunitySeconds;
        public float CatchDistance => _catchDistance;
        public float CatchHeight => _catchHeight;
        public bool CanCatch => _canCatch;
        public int NeutralizedBodyLayer => _neutralizedBodyLayer;
        public float SettleSpeed => _settleSpeed;
        public float SettleTime => _settleTime;
        public float NavMeshSnapDistance => _navMeshSnapDistance;
        public float StrandedTime => _strandedTime;
        public float ImpactMinSpeed => _impactMinSpeed;
        public float ImpactMinMass => _impactMinMass;
        public float ImpactMinMomentum => _impactMinMomentum;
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
        public bool IsValid => (_kind == SentinelKind.Sentinel || _kind == SentinelKind.Guardian)
            && AlertSettings.IsValid
            && BeamSettings.IsValid
            && Finite(_detectionRange * _alertRangeMultiplier) && Finite(_chaseSpeed * _alertChaseMultiplier)
            && Finite(_bodyMassOverride) && _bodyMassOverride >= 0f
            && (_kind != SentinelKind.Guardian || _bodyMassOverride > 0f)
            && Finite(_patrolSpeed) && _patrolSpeed > 0f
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
            && Finite(_settleSpeed) && _settleSpeed > 0f
            && Finite(_settleTime) && _settleTime >= 0f
            && Finite(_navMeshSnapDistance) && _navMeshSnapDistance > 0f
            && Finite(_strandedTime) && _strandedTime > 0f
            && Finite(_impactMinSpeed) && _impactMinSpeed >= 0f
            && Finite(_impactMinMass) && _impactMinMass >= 0f
            && Finite(_impactMinMomentum) && _impactMinMomentum > 0f
            && Finite(_catchDistance) && _catchDistance > 0f
            && Finite(_catchHeight) && _catchHeight > 0f
            && _neutralizedBodyLayer >= 0 && _neutralizedBodyLayer <= 31
            && Finite(_adhesionSeconds) && _adhesionSeconds > 0f
            && Finite(_adhesionImmunitySeconds) && _adhesionImmunitySeconds > 0f
            && _occluderMask.value != 0;

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
