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
        // Mallas de presentación montadas en tiempo de ejecución (copia de variante en Fusion): misma regla y emisión.
        private Renderer[] _extraRenderers = System.Array.Empty<Renderer>();
        private ISimulationClock _clock;
        private IGravityStateSource _source;
        private GravityEffectState _state;
        private MaterialPropertyBlock _properties;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        private void OnEnable()
        {
            if (!_body) _body = GetComponent<ManipulableBody>();
            _clock = _clockSource as ISimulationClock;
            _source = _clockSource as IGravityStateSource;
            if (!_body || _clock == null)
            {
                Debug.LogError("GravityGlowPresenter requiere cuerpo y conductor ISimulationClock explícito.", this);
                enabled = false;
                return;
            }
            if (_renderers == null || _renderers.Length == 0)
                _renderers = GetComponentsInChildren<Renderer>(true);
            _properties = new MaterialPropertyBlock();
            if (_source != null) _source.GravityStateChanged += OnState;
            else _body.GravityStateChanged += OnState;
            OnState(_source != null ? _source.GravityState : _body.GravityState);
        }

        /// <summary>Sustituye los renderers añadidos en tiempo de ejecución; los anteriores quedan sin emisión.</summary>
        public void SetExtraRenderers(Renderer[] renderers)
        {
            WriteEmission(_extraRenderers, 0f);
            _extraRenderers = renderers != null ? (Renderer[])renderers.Clone() : System.Array.Empty<Renderer>();
            Render();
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
            WriteEmission(_renderers, intensity);
            WriteEmission(_extraRenderers, intensity);
        }

        private void WriteEmission(Renderer[] renderers, float intensity)
        {
            if (_properties == null || renderers == null) return;
            foreach (Renderer renderer in renderers)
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
            if (_source != null) _source.GravityStateChanged -= OnState;
            else if (_body) _body.GravityStateChanged -= OnState;
            _state = default;
            ApplyEmission(0f);
            _clock = null;
            _source = null;
        }
    }
}
