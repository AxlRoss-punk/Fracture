using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    [DisallowMultipleComponent]
    public sealed class ObjectiveMarkerView : MonoBehaviour
    {
        [SerializeField] private ObjectiveMarkerMode _mode;
        [SerializeField] private ObjectiveId _objectiveId;
        [SerializeField] private Renderer _beacon;
        [SerializeField] private TMPro.TextMeshPro _label;
        [SerializeField] private string _objectiveName = "Estabilizador";
        [SerializeField] private string _exitName = "Salida";
        [SerializeField] private string _pendingText = "pendiente";
        [SerializeField] private string _activatedText = "activado";
        [SerializeField] private string _closedText = "cerrada";
        [SerializeField] private string _openText = "abierta";
        [SerializeField] private Color _pendingColor = new Color(1f, 0.5f, 0f, 0.35f);
        [SerializeField] private Color _activatedColor = new Color(0f, 1f, 0f, 0.35f);
        [SerializeField] private Color _closedColor = new Color(1f, 0f, 0f, 0.35f);
        [SerializeField] private Color _openColor = new Color(0f, 1f, 0f, 0.35f);
        private MaterialPropertyBlock _properties;
        private bool _visible;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorProperty = Shader.PropertyToID("_Color");

        public void Show(MissionSnapshot snapshot)
        {
            bool exit = _mode == ObjectiveMarkerMode.Exit;
            ObjectiveMarkerState state = MissionGuidancePresentation.Marker(snapshot, _mode, _objectiveId,
                exit ? _exitName : _objectiveName, exit ? _closedText : _pendingText,
                exit ? _openText : _activatedText, exit ? _closedColor : _pendingColor,
                exit ? _openColor : _activatedColor);
            _visible = state.IsVisible;
            if (_beacon)
            {
                _beacon.enabled = _visible;
                if (_visible)
                {
                    if (_properties == null) _properties = new MaterialPropertyBlock();
                    _beacon.GetPropertyBlock(_properties);
                    _properties.SetColor(BaseColor, state.Color);
                    _properties.SetColor(ColorProperty, state.Color);
                    _beacon.SetPropertyBlock(_properties);
                }
            }
            if (_label)
            {
                _label.text = _visible ? state.Text : string.Empty;
                // El alfa del rótulo sigue siendo el del TMP para conservar su legibilidad.
                if (_visible) _label.color = new Color(state.Color.r, state.Color.g, state.Color.b, _label.color.a);
            }
        }

        private void LateUpdate()
        {
            if (!_visible || !_label) return;
            Camera camera = Camera.main;
            // TMP se lee por su cara -Z: alinear +Z desde la cámara hacia el rótulo.
            if (camera && (_label.transform.position - camera.transform.position).sqrMagnitude > 0.000001f)
                _label.transform.rotation = Quaternion.LookRotation(
                    _label.transform.position - camera.transform.position, camera.transform.up);
        }

        public void Clear()
        {
            _visible = false;
            if (_beacon) _beacon.enabled = false;
            if (_label) _label.text = string.Empty;
        }

        private void OnDisable() => Clear();
    }
}
