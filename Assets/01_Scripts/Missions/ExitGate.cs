using UnityEngine;

namespace Fracture.Missions
{
    /// <summary>Barrera y presentación; abrirla no completa la misión.</summary>
    [DisallowMultipleComponent]
    public sealed class ExitGate : MonoBehaviour
    {
        [SerializeField] private Collider _barrier;
        [SerializeField, Tooltip("Opcional: componente que bloquea la navegación, independiente del collider.")]
        private Behaviour _navigationBlocker;
        [SerializeField] private Renderer _renderer;
        [SerializeField] private Color _closedColor = Color.red;
        [SerializeField] private Color _openColor = Color.green;
        private MaterialPropertyBlock _properties;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorProperty = Shader.PropertyToID("_Color");
        public bool IsOpen { get; private set; }
        public bool IsConfigured => _barrier && !_barrier.isTrigger && _renderer;
        private void Awake() => SetOpen(IsOpen);

        public void SetOpen(bool open)
        {
            IsOpen = open;
            if (_barrier) _barrier.enabled = !open;
            if (_navigationBlocker) _navigationBlocker.enabled = !open;
            if (!_renderer) return;
            if (_properties == null) _properties = new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(_properties);
            Color color = open ? _openColor : _closedColor;
            _properties.SetColor(BaseColor, color);
            _properties.SetColor(ColorProperty, color);
            _renderer.SetPropertyBlock(_properties);
        }
    }
}
