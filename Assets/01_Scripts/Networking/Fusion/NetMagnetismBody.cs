using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Physics;
using Fusion;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>En el prefab Sandbox de caja; conserva la pose de NetManipulableBody/NetworkTransform.</summary>
    [UnityEngine.RequireComponent(typeof(MagnetismBody), typeof(NetManipulableBody))]
    [UnityEngine.DisallowMultipleComponent]
    public sealed class NetMagnetismBody : NetworkBehaviour
    {
        public static readonly List<NetMagnetismBody> All = new List<NetMagnetismBody>();
        [Networked] public MagneticPolarity Polarity { get; set; }
        [Networked] public NetworkBool Attached { get; set; }
        // Cero = persistente. Preparado para una futura alternativa de balance por tick.
        [Networked] public int ExpiresTick { get; set; }
        public int MagneticId { get; private set; }
        public MagnetismBody Body { get; private set; }
        private NetMagnetismWorld _world;
        public override void Spawned()
        {
            MagneticId = checked((int)Object.Id.Raw);
            Body = GetComponent<MagnetismBody>();
            All.Add(this);
            TryRegister();
            Body.Present(Polarity, Attached);
        }
        private void TryRegister()
        {
            if (!HasStateAuthority || _world) return;
            _world = NetMagnetismWorld.ForRunner(Runner);
            if (_world) _world.Register(this);
        }
        public override void FixedUpdateNetwork() => TryRegister();
        internal void Publish(MagneticPolarity sign, bool attached)
        { if (HasStateAuthority) { Polarity = sign; Attached = attached; ExpiresTick = 0; } }
        public override void Render() { if (Body) Body.Present(Polarity, Attached); }
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            All.Remove(this);
            if (_world) _world.Unregister(MagneticId);
            _world = null;
            if (Body) { if (HasStateAuthority) Body.Release(); Body.Present(MagneticPolarity.None, false); }
        }
    }
}
