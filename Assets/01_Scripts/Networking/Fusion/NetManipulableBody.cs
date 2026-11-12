using Fracture.Physics;
using Fusion;
using UnityEngine;
using UnityEngine.AI;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Caja manipulable de red (F3-05). El host la registra en el mundo del MVP y simula su física; los
    /// clientes la ven por NetworkTransform con el cuerpo cinemático. -fracture-report registra su posición.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(ManipulableBody))]
    public sealed class NetManipulableBody : NetworkBehaviour
    {
        private ManipulableBody _body;
        private Rigidbody _rigidbody;
        private float _nextReport;
        private static bool _report;
        private static bool _reportChecked;

        /// <summary>F3-08b: índice + 1; cero conserva la caja del banco de pruebas sin catálogo.</summary>
        [Networked] public int CatalogId { get; set; }

        public override void Spawned()
        {
            _body = GetComponent<ManipulableBody>();
            _rigidbody = GetComponent<Rigidbody>();
            if (CatalogId != 0)
            {
                NetWorldLayout layout = NetPhysicsWorld.Instance != null ? NetPhysicsWorld.Instance.Layout : null;
                if (layout == null || !layout.TryApplyBody(CatalogId - 1, _body))
                {
                    Debug.LogError("[Red] La caja requiere una entrada válida de la disposición de su escena.", this);
                    _rigidbody.isKinematic = true;
                    _rigidbody.detectCollisions = false;
                    return;
                }
            }
            if (!_reportChecked)
            {
                _reportChecked = true;
                foreach (string argument in System.Environment.GetCommandLineArgs())
                    if (argument == "-fracture-report") _report = true;
            }
            if (HasStateAuthority)
            {
                NetPhysicsWorld.Instance?.Register(_body);
            }
            else
            {
                _rigidbody.isKinematic = true; // el cliente solo muestra la pose replicada
                _rigidbody.detectCollisions = false;
                var obstacle = GetComponent<NavMeshObstacle>();
                if (obstacle != null) obstacle.enabled = false; // solo el host navega y talla el NavMesh
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (HasStateAuthority) NetPhysicsWorld.Instance?.Unregister(_body);
        }

        private void Update()
        {
            if (!_report || Object == null || !Object.IsValid || Time.unscaledTime < _nextReport) return;
            _nextReport = Time.unscaledTime + 1f;
            Debug.Log("[Caja] " + name + " " + (HasStateAuthority ? "host" : "cliente") + " pos " + transform.position.ToString("F2"));
        }
    }
}
