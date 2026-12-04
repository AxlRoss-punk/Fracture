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
        internal bool IsRegistered => _world != null;
        private bool _report, _reported, _shownAttached, _ineligible;
        private MagneticPolarity _shownPolarity;
        public override void Spawned()
        {
            _ineligible = false;
            MagneticId = checked((int)Object.Id.Raw);
            Body = GetComponent<MagnetismBody>();
            All.Add(this);
            _report = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-fracture-report") >= 0;
            TryRegister();
            Body.Present(Polarity, Attached);
        }
        private void TryRegister()
        {
            if (!HasStateAuthority || _world || _ineligible) return;
            // La plantilla del catálogo decide la elegibilidad, igual que en Offline (p. ej. Caja_Reto_3002 sin MagnetismBody).
            int catalogId = GetComponent<NetManipulableBody>().CatalogId;
            NetWorldLayout layout = NetPhysicsWorld.Instance != null ? NetPhysicsWorld.Instance.Layout : null;
            if (catalogId != 0 && layout != null && layout.TryGetBody(catalogId - 1, out NetWorldLayout.BodyEntry entry) && !entry.Magnetic)
            { _ineligible = true; return; }
            _world = NetMagnetismWorld.ForRunner(Runner);
            if (_world) _world.Register(this);
        }
        public override void FixedUpdateNetwork() => TryRegister();
        internal void Publish(MagneticPolarity sign, bool attached)
        { if (HasStateAuthority) { Polarity = sign; Attached = attached; ExpiresTick = 0; } }
        public override void Render()
        {
            if (Body) Body.Present(Polarity, Attached);
            if (!_report || (_reported && _shownPolarity == Polarity && _shownAttached == (bool)Attached)) return;
            _reported = true; _shownPolarity = Polarity; _shownAttached = Attached;
            UnityEngine.Debug.Log("[Magnetismo] " + (HasStateAuthority ? "host" : "cliente") + " cuerpo=" + MagneticId
                + " catalogo=" + GetComponent<NetManipulableBody>().CatalogId + " polaridad=" + Polarity + " unido=" + (bool)Attached);
        }
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            All.Remove(this);
            if (_world) _world.Unregister(MagneticId);
            _world = null;
            if (Body) { if (HasStateAuthority) Body.Release(); Body.Present(MagneticPolarity.None, false); }
        }
    }
}
