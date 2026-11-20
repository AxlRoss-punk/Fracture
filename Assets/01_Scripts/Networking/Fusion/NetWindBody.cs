using Fracture.Physics;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Opt-in de la caja de red. La pose sigue perteneciendo a NetManipulableBody.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(WindBody), typeof(NetManipulableBody))]
    public sealed class NetWindBody : NetworkBehaviour
    {
        public WindBody Body { get; private set; }
        public int CatalogId => GetComponent<NetManipulableBody>().CatalogId;
        private NetWindWorld _world;
        public override void Spawned()
        { Body = GetComponent<WindBody>(); TryRegister(); }
        private void TryRegister()
        {
            if (!HasStateAuthority) return;
            if (_world && _world.Contains(this)) return;
            _world = NetWindWorld.ForRunner(Runner);
            if (_world && !_world.Register(this)) _world = null;
        }
        public override void FixedUpdateNetwork() { if (Runner.IsForward) TryRegister(); }
        private void Unregister()
        {
            if (_world) _world.Unregister(this);
            _world = null;
        }
        public override void Despawned(NetworkRunner runner, bool hasState) => Unregister();
        private void OnDisable() => Unregister();
        private void OnDestroy() => Unregister();
    }
}
