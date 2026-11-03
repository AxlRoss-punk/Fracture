using Fracture.Contracts;
using UnityEngine;

namespace Fracture.AI
{
    [DisallowMultipleComponent]
    public sealed class SentinelStatePresenter : MonoBehaviour
    {
        [SerializeField] private SentinelController _controller = null;
        [SerializeField] private Renderer _visor = null;
        private MaterialPropertyBlock _properties;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        private void OnEnable()
        {
            if (!_controller || !_visor)
            {
                Debug.LogError("SentinelStatePresenter requiere controlador y Renderer del visor.", this);
                enabled = false;
                return;
            }
            if (_properties == null) _properties = new MaterialPropertyBlock();
            _controller.StateChanged += OnStateChanged;
            Render(_controller.State);
        }

        private void OnStateChanged(SentinelStateChanged change) => Render(change.Current);

        private void Render(SentinelState state)
        {
            if (!_visor) return;
            Color color = state == SentinelState.Chase ? new Color(1f, 0.15f, 0.1f)
                : state == SentinelState.Search ? new Color(1f, 0.65f, 0.1f)
                : new Color(0.2f, 0.8f, 1f);
            // Conserva las propiedades ajenas y evita instanciar materiales por Centinela.
            _visor.GetPropertyBlock(_properties);
            _properties.SetColor(BaseColor, color);
            _properties.SetColor(EmissionColor, color * 2f);
            _visor.SetPropertyBlock(_properties);
        }

        private void OnDisable()
        {
            if (_controller) _controller.StateChanged -= OnStateChanged;
        }
    }
}
