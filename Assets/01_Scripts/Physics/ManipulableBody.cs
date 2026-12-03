using System;
using Fracture.Contracts;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Physics
{
    [DisallowMultipleComponent, RequireComponent(typeof(Rigidbody))]
    public sealed class ManipulableBody : MonoBehaviour, IManipulable
    {
        [SerializeField] private ManipulationCapabilities _capabilities =
            ManipulationCapabilities.Push | ManipulationCapabilities.Gravity;
        [SerializeField] private ManipulableData _data;
        private BodyRecovery _recovery;
        private ManipulationRegistry _registry;
        private IManipulationHost _host;
        private Rigidbody _gravityBody;
        private bool _gravityActive, _originalUseGravity;
        private float _originalDamping, _gravityFactor, _maxRiseSpeed;
        private double _gravityExpiresAt;
        private float _gravityDuration;
        public GravityEffectState GravityState => new GravityEffectState(_gravityActive, _gravityExpiresAt, _gravityDuration);
        public event Action<GravityEffectState> GravityStateChanged;
        public event Action<ManipulationCapabilities> ManipulationAccepted;
        public bool HasGravityEffect => _gravityActive;
        public double GravityExpiresAt => _gravityExpiresAt;
        public EntityId Id { get; private set; }
        // El respaldo conserva prefabs de F1-04; la recuperación requiere datos válidos asignados.
        public ManipulationCapabilities Capabilities => _data ? _data.Capabilities : _capabilities;
        public ManipulableData Data => _data;

        /// <summary>F3-08b: datos de la plantilla de escena, antes de registrar el cuerpo de red.</summary>
        public bool ConfigureData(ManipulableData data)
        {
            if (_registry != null || !data || !data.IsValid) return false;
            _data = data;
            return true;
        }

        internal bool BelongsTo(ManipulationRegistry registry) => _registry == registry;
        internal bool IsRegistered => _registry != null;

        private void Awake() => _host = GetComponent<IManipulationHost>();

        // Escribe después de que el host ceda la pose. Equivale a ForceMode.Impulse (Δv = J / m),
        // pero aplica inmediatamente para limitar también varios comandos del mismo paso.
        internal ManipulationResult ApplyPush(in ValidatedManipulation manipulation)
        {
            if (!isActiveAndEnabled || !Id.IsValid || Id != manipulation.Target
                || (Capabilities & ManipulationCapabilities.Push) == 0)
                return new ManipulationResult(ActionReason.MissingCapability);
            Rigidbody body = GetComponent<Rigidbody>();
            if (!body || !body.gameObject.activeInHierarchy)
                return new ManipulationResult(ActionReason.UnavailableBody);
            if (body.mass > manipulation.MaxMass)
                return new ManipulationResult(ActionReason.ExcessiveMass);
            // Se valida antes de que el host ceda la pose: un rechazo no debe dejarlo dinámico.
            Vector3 direction = PushRules.ImpulseDirection(manipulation.Query.Direction);
            if (direction == Vector3.zero)
                return new ManipulationResult(ActionReason.Invalid);
            if (!PrepareBody(body, ManipulationCapabilities.Push))
                return new ManipulationResult(ActionReason.UnavailableBody);
            Vector3 velocity = body.linearVelocity + direction * (manipulation.Impulse / body.mass);
            if (!Finite(velocity.x) || !Finite(velocity.y) || !Finite(velocity.z)
                || !Finite(velocity.sqrMagnitude))
                return new ManipulationResult(ActionReason.Invalid);
            body.linearVelocity = Vector3.ClampMagnitude(velocity, manipulation.MaxSpeed);
            if (_gravityActive)
                LimitRiseSpeed(body);
            body.WakeUp();
            ManipulationAccepted?.Invoke(ManipulationCapabilities.Push);
            return new ManipulationResult(ActionReason.Accepted);
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        internal ManipulationResult ApplyGravity(in ValidatedManipulation manipulation)
        {
            if (!isActiveAndEnabled || !Id.IsValid || Id != manipulation.Target
                || (Capabilities & ManipulationCapabilities.Gravity) == 0)
                return new ManipulationResult(ActionReason.MissingCapability);
            Rigidbody body = GetComponent<Rigidbody>();
            if (!body || !body.gameObject.activeInHierarchy)
                return new ManipulationResult(ActionReason.UnavailableBody);
            if (body.mass > manipulation.MaxMass)
                return new ManipulationResult(ActionReason.ExcessiveMass);
            if (!PrepareBody(body, ManipulationCapabilities.Gravity))
                return new ManipulationResult(ActionReason.UnavailableBody);
            if (!_gravityActive)
            {
                // El refresco conserva la primera captura, nunca captura la configuración alterada.
                _gravityBody = body;
                _originalUseGravity = body.useGravity;
                _originalDamping = body.linearDamping;
                // El peso ralentiza el ascenso sin recuperar la gravedad ni el apoyo contra el suelo.
                float riseScale = GravityMotionRules.RiseScale(manipulation.ReferenceMass, body.mass,
                    manipulation.MinRiseScale);
                _gravityFactor = manipulation.GravityFactor * riseScale;
                _maxRiseSpeed = manipulation.MaxRiseSpeed * riseScale;
                body.useGravity = false;
                body.linearDamping = _originalDamping + manipulation.AdditionalDamping;
                _gravityActive = true;
            }
            _gravityExpiresAt = manipulation.Time + manipulation.Duration;
            _gravityDuration = manipulation.Duration;
            LimitRiseSpeed(body);
            body.WakeUp();
            GravityStateChanged?.Invoke(GravityState);
            ManipulationAccepted?.Invoke(ManipulationCapabilities.Gravity);
            return new ManipulationResult(ActionReason.Accepted);
        }

        private bool PrepareBody(Rigidbody body, ManipulationCapabilities kind)
            => !body.isKinematic || (_host != null && _host.PrepareForManipulation(kind)
                && !body.isKinematic);

        internal void Simulate(in SimulationStep step)
        {
            if (!_gravityActive)
                return;
            if (!isActiveAndEnabled || !_gravityBody || _gravityBody.isKinematic
                || step.Time >= _gravityExpiresAt)
            {
                RestoreGravity();
                return;
            }
            // Integra con el delta del conductor y el factor de ascenso ajustado por masa.
            _gravityBody.linearVelocity = GravityMotionRules.Advance(_gravityBody.linearVelocity,
                UnityEngine.Physics.gravity, _gravityFactor, _maxRiseSpeed, step.DeltaTime);
            _gravityBody.WakeUp();
        }

        internal bool SimulateRecovery(Bounds bounds, in SimulationStep step, out BodyRecovered recovered)
        {
            recovered = default;
            Rigidbody body = GetComponent<Rigidbody>();
            return isActiveAndEnabled && body && !body.isKinematic && _recovery != null
                && _data && _data.IsValid
                && _recovery.Simulate(this, body, _data, bounds, step, out recovered);
        }

        private void LimitRiseSpeed(Rigidbody body)
        {
            body.linearVelocity = GravityMotionRules.LimitRise(body.linearVelocity, _maxRiseSpeed);
        }

        /// <summary>Cancela el efecto sin rebobinar pose ni impulsos recibidos durante la flotación.</summary>
        public void RestoreGravity()
        {
            if (!_gravityActive)
                return;
            if (_gravityBody)
            {
                _gravityBody.useGravity = _originalUseGravity;
                _gravityBody.linearDamping = _originalDamping;
                if (!_gravityBody.isKinematic)
                    _gravityBody.WakeUp();
            }
            _gravityActive = false;
            _gravityExpiresAt = 0;
            _gravityBody = null;
            _gravityDuration = 0f;
            GravityStateChanged?.Invoke(GravityState);
        }

        internal void Bind(ManipulationRegistry registry, EntityId id)
        {
            if (Id != id) GetComponent<WindBody>()?.Invalidate();
            if (registry == null)
                RestoreGravity();
            _registry = registry;
            _host = GetComponent<IManipulationHost>();
            Id = id;
            _recovery = registry != null ? new BodyRecovery(GetComponent<Rigidbody>()) : null;
        }

        private void OnDisable() => RestoreGravity();
        public bool CanRestoreCanonical => _recovery != null && _recovery.PoseIsFree(GetComponent<Rigidbody>());
        public void RestoreCanonical()
        {
            if (!CanRestoreCanonical) throw new System.InvalidOperationException("Pose canónica de cuerpo ocupada.");
            _recovery.RestoreCanonical(this, GetComponent<Rigidbody>());
        }
        private void OnDestroy()
        {
            RestoreGravity();
            _registry?.Unregister(this);
        }
    }
}
