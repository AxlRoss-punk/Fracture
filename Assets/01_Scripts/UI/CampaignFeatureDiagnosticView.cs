using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    /// <summary>Solo presenta el diagnóstico de arranque; una partida válida no muestra información interna.</summary>
    public sealed class CampaignFeatureDiagnosticView : MonoBehaviour
    {
        [SerializeField, Tooltip("Componente que implementa ICampaignFeatureDiagnostics (CampaignFeatureSceneConfig).")]
        private MonoBehaviour _featureSource;
        private ICampaignFeatureDiagnostics _features;
        [SerializeField] private TMPro.TMP_Text _text;
        private void OnEnable()
        {
            _features = _featureSource as ICampaignFeatureDiagnostics;
            if (_features == null) return;
            _features.CompatibilityRejected += Show;
            Show(_features.Diagnostic);
        }
        private void Show(string diagnostic)
        { if (_text) { _text.text = diagnostic; _text.enabled = !string.IsNullOrEmpty(diagnostic); } }
        private void OnDisable()
        { if (_features != null) _features.CompatibilityRejected -= Show; _features = null; }
    }
}
