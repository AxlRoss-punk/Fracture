using Fracture.AI;
using Fracture.Contracts;
using Fracture.Missions;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// D-053: proyección local de un estado existente, sin RPC ni otro escritor de IA/física.
    /// Vive en el assembly que ya conoce Missions, AI y Fusion; sirve también a Offline (D-041).
    /// Montar en Entorno común, fuera de las raíces de composición.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SentinelGate : MonoBehaviour
    {
        [SerializeField] private ExitGate _gate;
        [SerializeField] private ulong _sentinelEntityId;
        [SerializeField, Tooltip("Plantilla de escena del mismo EntityId; solo se consulta si está activa en Offline.")]
        private SentinelController _offlineSentinel;

        public ExitGate Gate => _gate;
        public ulong SentinelEntityId => _sentinelEntityId;
        public bool IsConfigured => _gate && _gate.IsConfigured && _sentinelEntityId != 0
            && _offlineSentinel && _offlineSentinel.Id.Value == _sentinelEntityId
            && _offlineSentinel.gameObject.scene == gameObject.scene;

        private void OnEnable() => Close();
        private void OnDisable() => Close();
        private void LateUpdate() => Refresh();

        /// <summary>Reevalúa también tras restaurar una preparación QA. Ausencia/despawn siempre cierra.</summary>
        public void Refresh()
        {
            bool available = TryObserve(out ulong id, out SentinelState state);
            bool open = SentinelGateRules.ShouldOpen(_sentinelEntityId, available, id, state);
            if (_gate && _gate.IsOpen != open) _gate.SetOpen(open);
        }

        private bool TryObserve(out ulong id, out SentinelState state)
        {
            id = 0; state = SentinelState.Patrol;
            if (!IsConfigured) return false;
            var world = NetPhysicsWorld.Instance;
            if (world && world.isActiveAndEnabled && world.gameObject.scene == gameObject.scene)
            {
                // La plantilla Offline queda inactiva en red. No usar su estado ni el controlador
                // deshabilitado del proxy: State ya llega en el snapshot inicial de la entrada tardía.
                var mission = NetMissionState.Current;
                if (!mission || !mission.Object || !mission.Object.IsValid) return false;
                foreach (var sentinel in NetSentinel.All)
                {
                    if (!sentinel || sentinel.Id.Value != _sentinelEntityId) continue;
                    var net = sentinel.GetComponent<NetSentinel>();
                    if (!net || !net.isActiveAndEnabled || !net.Object || !net.Object.IsValid
                        || net.Runner != mission.Runner || !net.Runner.IsRunning) continue;
                    id = sentinel.Id.Value;
                    state = net.HasStateAuthority ? sentinel.State : (SentinelState)net.State;
                    return true;
                }
                return false;
            }
            if (!_offlineSentinel.isActiveAndEnabled) return false;
            id = _offlineSentinel.Id.Value; state = _offlineSentinel.State;
            return true;
        }

        private void Close()
        {
            if (_gate) _gate.SetOpen(false);
        }
    }
}
