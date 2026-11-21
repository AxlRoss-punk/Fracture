using Fracture.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Physics
{
    /// <summary>Única puerta de disponibilidad. Debe estar en la raíz común de Sandbox, fuera de las dos composiciones.</summary>
    [DisallowMultipleComponent]
    public sealed class MagnetismSceneConfig : MonoBehaviour
    {
        [SerializeField] private MagnetismData _data;
        [SerializeField] private MagnetismAnchor _anchor;
        [SerializeField] private MagnetismMechanism _mechanism;
        [Tooltip("N2-R1: iniciar captura solo con gravedad alterada vigente en la misma pieza.")]
        [SerializeField] private bool _captureRequiresAlteredGravity;
        [Tooltip("D-045: habilitar solo en N2; no añadir MagnetismBody al Centinela.")]
        [SerializeField] private bool _sentinelAdhesionEnabled;
        public bool SentinelAdhesionEnabled => _sentinelAdhesionEnabled;
        [Tooltip("Solo las cajas individuales; las de Fusion se registran al aparecer.")]
        [SerializeField] private MagnetismBody[] _offlineBodies = new MagnetismBody[0];
        [Tooltip("Oclusores y objetivos; no excluir paredes ni cajas.")]
        [SerializeField] private LayerMask _rayLayers = ~0;
        public MagnetismData Data => _data;
        public MagnetismAnchor Anchor => _anchor;
        public MagnetismMechanism Mechanism => _mechanism;
        public bool CaptureRequiresAlteredGravity => _captureRequiresAlteredGravity;
        public MagnetismBody[] OfflineBodies => _offlineBodies != null
            ? (MagnetismBody[])_offlineBodies.Clone() : System.Array.Empty<MagnetismBody>();
        public int RayLayers => _rayLayers.value;
        public bool IsConfigured => isActiveAndEnabled && _data && _data.IsValid
            && _anchor && _anchor.isActiveAndEnabled && _anchor.gameObject.scene == gameObject.scene
            && MagnetismRules.IsSign(_anchor.Polarity) && _mechanism && _mechanism.isActiveAndEnabled
            && _mechanism.gameObject.scene == gameObject.scene && _mechanism.IsConfigured && _rayLayers.value != 0;

        public static MagnetismSceneConfig FindFor(Scene scene)
        {
            MagnetismSceneConfig found = null;
            foreach (var config in FindObjectsByType<MagnetismSceneConfig>())
            {
                if (config.gameObject.scene != scene || !config.IsConfigured) continue;
                if (found) return null; // Configuración ambigua: falla cerrada, nunca sumar equipos.
                found = config;
            }
            return found;
        }
    }
}
