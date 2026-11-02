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

        internal void Bind(ManipulationRegistry registry, EntityId id)
        {
            _registry = registry;
            Id = id;
        }

        private void OnDestroy() => _registry?.Unregister(this);
    }
}
