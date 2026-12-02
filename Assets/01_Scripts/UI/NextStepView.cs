using Fracture.Contracts;
using TMPro;
using UnityEngine;

namespace Fracture.UI
{
    /// <summary>Recibe las mismas fotos que el HUD; sin Update ni consultas de física.</summary>
    [DisallowMultipleComponent]
    public sealed class NextStepView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _text;
        [SerializeField] private GuidanceLevel _level;
        [SerializeField] private NextStepTexts _n1 = NextStepTexts.ForLevel(GuidanceLevel.N1);
        [SerializeField] private NextStepTexts _n2 = NextStepTexts.ForLevel(GuidanceLevel.N2);
        [SerializeField] private NextStepTexts _n3 = NextStepTexts.ForLevel(GuidanceLevel.N3);
        [SerializeField, Tooltip("Opcional, solo N3: el mismo INexusStateSource que NexusHudView en esta escena.")]
        private MonoBehaviour _nexusSource;
        private INexusStateSource _nexus;
        private MissionSnapshot? _mission;
        private MagnetismState? _mechanism;
        private NexusSnapshot? _nexusState;
        private DeviceAssemblySnapshot? _device;
        public void SetDevice(DeviceAssemblySnapshot state) { _device = state; Render(); }
        public void ClearDevice() { _device = null; Render(); }

        public void Show(MissionSnapshot state) { _mission = state; Render(); }
        public void SetMechanism(MagnetismState state) { _mechanism = state; Render(); }
        public void ClearMechanism() { _mechanism = null; Render(); }
        public void ClearMission() { _mission = null; Render(); }

        private void OnEnable()
        {
            _nexusState = null;
            _nexus = _nexusSource as INexusStateSource;
            if (_nexus != null)
            {
                _nexus.SnapshotChanged += OnNexus;
                if (_nexus.HasSnapshot) _nexusState = _nexus.Snapshot;
            }
            Render();
        }

        private void OnNexus(NexusSnapshot state) { _nexusState = state; Render(); }

        private void Render()
        {
            if (!_text || !isActiveAndEnabled) return;
            NextStepTexts texts = _level == GuidanceLevel.N2 ? _n2 : _level == GuidanceLevel.N3 ? _n3 : _n1;
            string message = NextStepRules.Evaluate(_level, texts, _mission, _mechanism, _nexusState, _device);
            if (_text.text != message) _text.text = message;
        }

        private void OnDisable()
        {
            if (_nexus != null) _nexus.SnapshotChanged -= OnNexus;
            _nexus = null; _nexusState = null;
            if (_text) _text.text = string.Empty;
            // Conserva las fotos del HUD: sus productores siguen actualizándolas si solo se oculta la vista.
        }
    }
}
