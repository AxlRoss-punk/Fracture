using Fracture.Contracts;
using UnityEngine;

namespace Fracture.AI
{
    [DisallowMultipleComponent, DefaultExecutionOrder(200)]
    public sealed class SentinelStatePresenter : MonoBehaviour
    {
        [SerializeField] private SentinelController _controller = null;
        [SerializeField] private Renderer _visor = null;
        [SerializeField] private bool _externalPresentation;
        [SerializeField, Tooltip("Armadura o marcador exclusivo del Guardián, separado del visor y del signo magnético.")]
        private GameObject _guardianMarker;
        [SerializeField, Tooltip("Malla visual exclusiva del Centinela común (F5-10.c); se oculta en el Guardián. Sin collider.")]
        private GameObject _sentinelVisual;
        [SerializeField, Tooltip("Opcional: punto de la cabeza animada del Guardián que el visor sigue (F5-10.c). Solo visual.")]
        private Transform _guardianVisorAnchor;
        private Vector3 _visorLocalPosition;
        private Quaternion _visorLocalRotation;
        private bool _visorPoseCaptured;
        private SentinelState _state;
        private SentinelKind _kind;
        private MaterialPropertyBlock _properties;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        private void OnEnable()
        {
            if ((!_externalPresentation && !_controller) || !_visor)
            {
                Debug.LogError("SentinelStatePresenter requiere controlador y Renderer del visor.", this);
                enabled = false;
                return;
            }
            if (_properties == null) _properties = new MaterialPropertyBlock();
            if (!_externalPresentation) _controller.StateChanged += OnStateChanged;
            SetKind(_externalPresentation ? _kind : _controller.Data.Kind);
            SetState(_externalPresentation ? _state : _controller.State);
        }

        private void OnStateChanged(SentinelStateChanged change) => SetState(change.Current);

        /// <summary>Estado presentado, igual en Offline y en proxies Fusion (lo usa la locomoción visual).</summary>
        public SentinelState State => !_externalPresentation && _controller ? _controller.State : _state;
        public SentinelKind Kind => !_externalPresentation && _controller ? _controller.Data.Kind : _kind;

        public void SetState(SentinelState state) { _state = state; Render(state); }

        /// <summary>D-062: robot de emboscada dormido; cada máquina lo deriva de lo replicado. Neutralizado prevalece.</summary>
        public bool Dormant { get; private set; }
        public void SetDormant(bool dormant)
        {
            if (Dormant == dormant) return;
            Dormant = dormant;
            if (isActiveAndEnabled) Render(_externalPresentation ? _state : _controller.State);
        }

        /// <summary>Presentación local del tipo de catálogo, también en proxies; no modifica física ni IA.</summary>
        public void SetKind(SentinelKind kind)
        {
            _kind = kind;
            if (_guardianMarker) _guardianMarker.SetActive(kind == SentinelKind.Guardian);
            if (_sentinelVisual) _sentinelVisual.SetActive(kind != SentinelKind.Guardian);
            CaptureVisorPose();
            // Fuera del Guardián, el visor vuelve a su pose de prefab sobre la esfera.
            if (_visor && kind != SentinelKind.Guardian)
                _visor.transform.SetLocalPositionAndRotation(_visorLocalPosition, _visorLocalRotation);
        }

        private void CaptureVisorPose()
        {
            if (_visorPoseCaptured || !_visor) return;
            _visorLocalPosition = _visor.transform.localPosition;
            _visorLocalRotation = _visor.transform.localRotation;
            _visorPoseCaptured = true;
        }

        // El resaltador restaura colores capturados; el visor conserva siempre el estado actual.
        private void LateUpdate()
        {
            FollowGuardianHead();
            Render(_externalPresentation ? _state : _controller.State);
        }

        // Tras animar (orden 200), el visor acompaña la cabeza para no quedarse flotando delante del cuerpo.
        private void FollowGuardianHead()
        {
            if (_kind != SentinelKind.Guardian || !_visor || !_guardianVisorAnchor
                || !_guardianVisorAnchor.gameObject.activeInHierarchy) return;
            _visor.transform.SetPositionAndRotation(_guardianVisorAnchor.position, _guardianVisorAnchor.rotation);
        }

        private void Render(SentinelState state)
        {
            if (!_visor) return;
            SentinelVisorPresentation.Resolve(state, Dormant, out Color color, out Color emission);
            // Conserva las propiedades ajenas y evita instanciar materiales por Centinela.
            _visor.GetPropertyBlock(_properties);
            _properties.SetColor(BaseColor, color);
            _properties.SetColor(EmissionColor, emission);
            _visor.SetPropertyBlock(_properties);
            // Un bloque por material del resaltador prevalece sobre el bloque general del visor.
            for (int i = 0; i < _visor.sharedMaterials.Length; ++i)
            {
                _visor.GetPropertyBlock(_properties, i);
                if (_properties.isEmpty) continue;
                _properties.SetColor(BaseColor, color);
                _properties.SetColor(EmissionColor, emission);
                _visor.SetPropertyBlock(_properties, i);
            }
        }

        private void OnDisable()
        {
            if (!_externalPresentation && _controller) _controller.StateChanged -= OnStateChanged;
        }
    }

    /// <summary>Colores del visor por estado (pura). D-062: dormido = azul de patrulla tenue, nunca el negro de neutralizado.</summary>
    public static class SentinelVisorPresentation
    {
        public const float DormantBrightness = 0.35f, DormantEmission = 0.25f;
        public static void Resolve(SentinelState state, bool dormant, out Color color, out Color emission)
        {
            if (state == SentinelState.Neutralized) { color = new Color(0.08f, 0.08f, 0.08f); emission = Color.black; return; }
            if (dormant)
            {
                Color patrol = new Color(0.2f, 0.8f, 1f);
                color = new Color(patrol.r * DormantBrightness, patrol.g * DormantBrightness, patrol.b * DormantBrightness, 1f);
                emission = patrol * DormantEmission;
                return;
            }
            color = state == SentinelState.Chase ? new Color(1f, 0.15f, 0.1f)
                : state == SentinelState.Search ? new Color(1f, 0.65f, 0.1f)
                : state == SentinelState.Manipulated ? new Color(0.9f, 0.9f, 0.95f)
                : new Color(0.2f, 0.8f, 1f);
            emission = color * (state == SentinelState.Manipulated ? 1.5f : 2f);
        }
    }
}
