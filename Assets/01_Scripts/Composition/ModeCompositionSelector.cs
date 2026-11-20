using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Offline
{
    /// <summary>
    /// Las dos raíces deben guardarse inactivas para elegir antes de sus Awake/OnEnable (D-034). Se ejecuta al
    /// final: los objetos comunes (p. ej. la NavMeshSurface de Entorno) se habilitan antes que la composición,
    /// como antes de D-034; de lo contrario el NavMeshAgent del Centinela se crea sin NavMesh.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    [DisallowMultipleComponent]
    public sealed class ModeCompositionSelector : MonoBehaviour
    {
        [SerializeField] private GameObject _offlineRoot;
        [SerializeField] private GameObject _networkRoot;

        /// <summary>Null hasta aplicar una composición válida o si faltan referencias.</summary>
        public CompositionMode? ActiveMode { get; private set; }

        private void Awake()
        {
            if ((_offlineRoot && _offlineRoot.activeSelf) || (_networkRoot && _networkRoot.activeSelf))
                Debug.LogWarning("[Modo] Las composiciones deben guardarse inactivas; se corregirá el estado al seleccionar el modo.", this);

            // Argumentos de QA una sola vez por proceso, con el mismo consumo que el menú: al volver al menú,
            // Individual sigue siendo Offline aunque el proceso arrancara con -fracture-host/-join.
            string[] args = SessionLaunch.TakeCommandLineOnce();
            SessionLaunch.QueueCommandLine(args);
            Apply(NetworkSessionContext.IsActive ? CompositionMode.Network
                : CompositionModeResolver.Resolve(SessionLaunch.PendingRole, null));
        }

        public void Apply(CompositionMode mode)
        {
            GameObject selected = mode == CompositionMode.Offline ? _offlineRoot : _networkRoot;
            GameObject other = mode == CompositionMode.Offline ? _networkRoot : _offlineRoot;
            if ((_offlineRoot && _offlineRoot == _networkRoot) || !selected)
            {
                // Un error de configuración deja apagada cualquier raíz disponible.
                if (_offlineRoot) _offlineRoot.SetActive(false);
                if (_networkRoot) _networkRoot.SetActive(false);
                ActiveMode = null;
                Debug.LogError(_offlineRoot && _offlineRoot == _networkRoot
                    ? "[Modo] Las raíces Offline y Network deben ser objetos distintos."
                    : $"[Modo] Falta la raíz elegida: {mode}.", this);
                return;
            }

            // Desactivar primero evita dos escritores, también al cambiar de modo mediante Apply.
            if (other) other.SetActive(false);
            ActiveMode = mode;
            selected.SetActive(true);
            Debug.Log($"[Modo] {mode}", this);
        }
    }
}
