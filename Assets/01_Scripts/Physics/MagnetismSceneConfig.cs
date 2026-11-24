using Fracture.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Physics
{
    /// <summary>Única puerta de disponibilidad. Debe estar en la raíz común de Sandbox, fuera de las dos composiciones.</summary>
    [DisallowMultipleComponent]
    public sealed class MagnetismSceneConfig : MonoBehaviour, IMissionMilestoneSource
    {
        [SerializeField] private MagnetismData _data;
        [SerializeField] private MagnetismAnchor _anchor;
        [SerializeField] private MagnetismMechanism _mechanism;
        [Tooltip("N2-R1: iniciar captura solo con gravedad alterada vigente en la misma pieza.")]
        [SerializeField] private bool _captureRequiresAlteredGravity;
        [Tooltip("N3-R1: consulta el viento de esta pieza antes de cancelar su corriente al capturar.")]
        [SerializeField] private bool _captureRequiresWind;
        [SerializeField] private MagnetismWindCaptureData _windCaptureData;
        [Tooltip("N3-R2: la captura válida enclava G y emite el hito hasta el R completo.")]
        [SerializeField] private bool _latchAccessUntilMissionRestart;
        [SerializeField] private ObjectiveId _accessObjective = new ObjectiveId(1);
        [SerializeField] private ObjectiveSourceId _accessSource = new ObjectiveSourceId(1);
        private ulong _missionEpoch;
        public bool CaptureRequiresWind => _captureRequiresWind;
        public MagnetismWindCaptureData WindCaptureData => _windCaptureData;
        public bool LatchAccessUntilMissionRestart => _latchAccessUntilMissionRestart;
        public ObjectiveSourceId SourceId => _accessSource;
        public event System.Action<ValidatedMilestone> MilestoneValidated;
        public void BeginMissionEpoch(ulong epoch) => _missionEpoch = epoch;
        internal void ValidateAccess(ulong tick)
        {
            if (_latchAccessUntilMissionRestart && _missionEpoch != 0)
                MilestoneValidated?.Invoke(new ValidatedMilestone(_accessObjective, SourceId, _missionEpoch, tick));
        }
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
            && _mechanism.gameObject.scene == gameObject.scene && _mechanism.IsConfigured && _rayLayers.value != 0
            && (!_captureRequiresWind || (!_captureRequiresAlteredGravity && _windCaptureData && _windCaptureData.IsValid))
            && (!_latchAccessUntilMissionRestart || (_captureRequiresWind && _accessObjective.IsValid && SourceId.IsValid));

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
