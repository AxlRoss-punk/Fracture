using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Physics
{
    // Después del resaltador y del selector: cada escritor conserva las otras propiedades.
    [DefaultExecutionOrder(200), DisallowMultipleComponent, RequireComponent(typeof(ManipulableBody))]
    public sealed class GravityGlowPresenter : MonoBehaviour
    {
        [SerializeField] private ManipulableBody _body;
        [SerializeField] private MonoBehaviour _clockSource;
        [SerializeField] private Renderer[] _renderers;
        [SerializeField, ColorUsage(false, true)] private Color _emission = new Color(1.5f, 0f, 3f, 1f);
        private ISimulationClock _clock;
        private GravityEffectState _state;
        private MaterialPropertyBlock _properties;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        private void OnEnable()
        {
            if (!_body) _body = GetComponent<ManipulableBody>();
            _clock = _clockSource as ISimulationClock;
            if (!_body || _clock == null)
            {
                Debug.LogError("GravityGlowPresenter requiere cuerpo y conductor ISimulationClock explícito.", this);
                enabled = false;
                return;
            }
            if (_renderers == null || _renderers.Length == 0)
                _renderers = GetComponentsInChildren<Renderer>(true);
            _properties = new MaterialPropertyBlock();
            _body.GravityStateChanged += OnState;
            OnState(_body.GravityState);
        }

        private void OnState(GravityEffectState state)
        {
            _state = state;
            Render();
        }

        private void LateUpdate() => Render();

        private void Render()
            => ApplyEmission(_clock != null && _clockSource ? _state.Intensity(_clock.SimulationTime) : 0f);

        private void ApplyEmission(float intensity)
        {
            if (_properties == null || _renderers == null) return;
            foreach (Renderer renderer in _renderers)
            {
                if (!renderer) continue;
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; ++i)
                {
                    if (!materials[i] || !materials[i].HasProperty(EmissionColor)) continue;
                    renderer.GetPropertyBlock(_properties, i);
                    if (_properties.isEmpty) renderer.GetPropertyBlock(_properties);
                    _properties.SetColor(EmissionColor, _emission * intensity);
                    renderer.SetPropertyBlock(_properties, i);
                }
            }
        }

        private void OnDisable()
        {
            if (_body) _body.GravityStateChanged -= OnState;
            _state = default;
            ApplyEmission(0f);
            _clock = null;
        }
    }
}
