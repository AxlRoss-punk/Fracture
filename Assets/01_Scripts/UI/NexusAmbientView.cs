using Fracture.Contracts;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fracture.UI
{
    /// <summary>Adornos locales del estado vigente, compartidos por Offline y proxies Fusion.</summary>
    [DisallowMultipleComponent]
    public sealed class NexusAmbientView : MonoBehaviour
    {
        [SerializeField, Tooltip("Componente INexusStateSource de esta composición (igual que NexusHudView).")]
        private MonoBehaviour _source;
        [SerializeField, Tooltip("Solo Nucleo_Blindaje y Nucleo_Cima. Excluir Nucleo_Banda: es una alerta.")]
        private Renderer[] _coreRenderers = new Renderer[0];
        [SerializeField, Tooltip("Opcional: un LineRenderer centrado en el núcleo, con material compartido Sprites/Default.")]
        private LineRenderer _energyRing;
        [SerializeField, Tooltip("Altura Y local al LineRenderer; mantener libres banda alta y rejillas.")]
        private float _ringHeight = .4f;
        [SerializeField, Min(.01f)] private float _ringRadius = 1.1f;
        [SerializeField, Range(.005f, .05f)] private float _ringWidth = .02f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int SpriteColorId = Shader.PropertyToID("_Color");
        private INexusStateSource _bound;
        private NexusSnapshot _state;
        private bool _hasSnapshot;
        private float _impactStartedAt = float.NegativeInfinity;
        private MaterialPropertyBlock _properties;
        private Renderer[] _renderers;
        private MaterialPropertyBlock[] _originalProperties;
        private MaterialPropertyBlock _originalRingProperties;

        private void OnEnable()
        {
            _hasSnapshot = false;
            _impactStartedAt = float.NegativeInfinity;
            if (_properties == null) _properties = new MaterialPropertyBlock();
            CaptureRenderers();
            ConfigureRing();
            _bound = _source as INexusStateSource;
            if (_bound == null) return;
            _bound.SnapshotChanged += Present;
            if (_bound.HasSnapshot) Present(_bound.Snapshot);
        }

        private void CaptureRenderers()
        {
            // Las únicas asignaciones son al enlazar; Update y Present reutilizan los bloques.
            _renderers = _coreRenderers == null ? new Renderer[0] : (Renderer[])_coreRenderers.Clone();
            _originalProperties = new MaterialPropertyBlock[_renderers.Length];
            for (int i = 0; i < _renderers.Length; ++i)
            {
                if (!_renderers[i] || _renderers[i] == _energyRing) continue;
                _originalProperties[i] = new MaterialPropertyBlock();
                _renderers[i].GetPropertyBlock(_originalProperties[i]);
            }
        }

        private void ConfigureRing()
        {
            if (!_energyRing) return;
            _originalRingProperties = new MaterialPropertyBlock();
            _energyRing.GetPropertyBlock(_originalRingProperties);
            _energyRing.enabled = false;
            _energyRing.useWorldSpace = false;
            _energyRing.loop = true;
            _energyRing.shadowCastingMode = ShadowCastingMode.Off;
            _energyRing.receiveShadows = false;
            _energyRing.startWidth = _energyRing.endWidth = Mathf.Clamp(_ringWidth, .005f, .05f);
            _energyRing.startColor = _energyRing.endColor = Color.white;
            const int segments = 48;
            _energyRing.positionCount = segments;
            float radius = Mathf.Max(.01f, _ringRadius);
            for (int i = 0; i < segments; ++i)
            {
                float angle = i * (2f * Mathf.PI / segments);
                _energyRing.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, _ringHeight, Mathf.Sin(angle) * radius));
            }
        }

        private void Present(NexusSnapshot state)
        {
            float now = Time.unscaledTime;
            if (NexusAmbientRules.IsNewImpact(_hasSnapshot, _state, state)) _impactStartedAt = now;
            else if (!_hasSnapshot || _state.Epoch != state.Epoch) _impactStartedAt = float.NegativeInfinity;
            if (state.Phase == NexusPhase.Stopped) _impactStartedAt = float.NegativeInfinity;
            _state = state;
            _hasSnapshot = true;
            Render(now);
        }

        private void Update()
        {
            if (_hasSnapshot) Render(Time.unscaledTime);
        }

        private void Render(float now)
        {
            NexusAmbientRules.Evaluate(_state, now, now - _impactStartedAt, out Color color, out Color emission);
            for (int i = 0; i < _renderers.Length; ++i)
                if (_renderers[i] && _originalProperties[i] != null) Apply(_renderers[i], color, emission, false);
            if (!_energyRing) return;
            _energyRing.enabled = NexusAmbientRules.RingVisible(_state.Phase);
            if (_energyRing.enabled) Apply(_energyRing, color, emission, true);
        }

        private void Apply(Renderer target, Color color, Color emission, bool sprite)
        {
            target.GetPropertyBlock(_properties);
            _properties.SetColor(BaseColorId, color);
            _properties.SetColor(EmissionColorId, emission);
            // Sprites/Default usa _Color; URP/Lit usa _BaseColor y _EmissionColor.
            if (sprite) _properties.SetColor(SpriteColorId, color);
            target.SetPropertyBlock(_properties);
        }

        private void OnDisable()
        {
            if (_bound != null) _bound.SnapshotChanged -= Present;
            _bound = null;
            _hasSnapshot = false;
            _impactStartedAt = float.NegativeInfinity;
            if (_renderers != null)
                for (int i = 0; i < _renderers.Length; ++i)
                    if (_renderers[i] && _originalProperties[i] != null)
                        _renderers[i].SetPropertyBlock(_originalProperties[i].isEmpty ? null : _originalProperties[i]);
            if (_energyRing)
            {
                _energyRing.enabled = false;
                _energyRing.SetPropertyBlock(_originalRingProperties == null || _originalRingProperties.isEmpty
                    ? null : _originalRingProperties);
            }
        }
    }
}
