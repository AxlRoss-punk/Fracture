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
        private ManipulationRegistry _registry;
        public EntityId Id { get; private set; }
        public ManipulationCapabilities Capabilities => _capabilities;

        internal bool BelongsTo(ManipulationRegistry registry) => _registry == registry;
        internal bool IsRegistered => _registry != null;

        // Único escritor del Rigidbody. Equivale a ForceMode.Impulse (Δv = J / m),
        // pero aplica inmediatamente para limitar también varios comandos del mismo paso.
        internal ManipulationResult ApplyPush(in ValidatedManipulation manipulation)
        {
            if (!isActiveAndEnabled || !Id.IsValid || Id != manipulation.Target
                || (Capabilities & ManipulationCapabilities.Push) == 0)
                return new ManipulationResult(ActionReason.MissingCapability);
            Rigidbody body = GetComponent<Rigidbody>();
            if (!body || body.isKinematic || !body.gameObject.activeInHierarchy)
                return new ManipulationResult(ActionReason.UnavailableBody);
            if (body.mass > manipulation.MaxMass)
                return new ManipulationResult(ActionReason.ExcessiveMass);
            Vector3 velocity = body.linearVelocity + manipulation.Query.Direction * (manipulation.Impulse / body.mass);
            if (!Finite(velocity.x) || !Finite(velocity.y) || !Finite(velocity.z)
                || !Finite(velocity.sqrMagnitude))
                return new ManipulationResult(ActionReason.Invalid);
            body.linearVelocity = Vector3.ClampMagnitude(velocity, manipulation.MaxSpeed);
            body.WakeUp();
            return new ManipulationResult(ActionReason.Accepted);
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        internal void Bind(ManipulationRegistry registry, EntityId id)
        {
            _registry = registry;
            Id = id;
        }

        private void OnDestroy() => _registry?.Unregister(this);
    }
}
