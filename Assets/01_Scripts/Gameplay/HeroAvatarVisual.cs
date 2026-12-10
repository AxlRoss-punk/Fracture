using UnityEngine;
using UnityEngine.Rendering;

namespace Fracture.Gameplay
{
    /// <summary>
    /// D-070: cuerpo visible del jugador en cooperativo. Sustituye la cápsula provisional (F3-04) por el héroe C2
    /// con reposo, andar y correr. Solo presentación: no toca física, entrada ni red; la velocidad sale del
    /// desplazamiento horizontal del transform, igual en el host y en los proxies interpolados.
    /// En la vista propia (primera persona) el cuerpo solo proyecta sombra para no tapar la cámara.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HeroAvatarVisual : MonoBehaviour
    {
        public static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private GameObject _heroPrefab;
        [SerializeField] private RuntimeAnimatorController _controller;
        [SerializeField, Tooltip("Renderer provisional (cápsula) que se oculta al mostrar el héroe.")]
        private Renderer _placeholder;
        [SerializeField, Tooltip("Altura local de los pies respecto al pivote del avatar.")]
        private float _feetOffset = -1f;
        [SerializeField, Tooltip("Altura visual del héroe en metros.")]
        private float _height = 1.8f;
        [SerializeField, Tooltip("Giro (grados) para que el frente del modelo mire a +Z del avatar.")]
        private float _yawOffset;
        [SerializeField, Tooltip("Velocidad (m/s) a la que el ciclo de correr va a ritmo 1; por encima se acelera.")]
        private float _runReferenceSpeed = 4.5f;
        [SerializeField, Tooltip("Hueso raíz de la animación; su desplazamiento horizontal se anula (animación en el sitio).")]
        private string _rootBoneName = "mixamorig:Hips";
        [SerializeField, Range(0f, 1f), Tooltip("Inercia por fotograma (60 fps); alta para absorber fotogramas sin tick.")]
        private float _smoothing = 0.85f;
        [SerializeField, Tooltip("Tope de la velocidad medida (m/s); absorbe picos de fotogramas cortos.")]
        private float _maxLocomotionSpeed = 9f;
        [SerializeField, Tooltip("Un salto mayor (m) en un fotograma es un reposicionamiento, no un paso.")]
        private float _teleportDistance = 2f;

        private GameObject _hero;
        private Animator _animator;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _block;
        private Transform _rootBone;
        private Vector3 _rootRest;
        public const float MeasureWindow = 0.06f;
        private Vector3 _lastPosition;
        private float _windowTime;
        private float _speed;
        private bool _firstPerson;
        private bool _downed;

        public bool HasHero => _hero != null;
        public bool FirstPerson => _firstPerson;
        public float Speed => _speed;

        /// <summary>Un paso de velocidad horizontal suavizada y acotada; 0 si el salto es un reposicionamiento.</summary>
        public static float Step(float current, Vector3 from, Vector3 to, float deltaTime, float smoothing,
            float maxSpeed, float teleportDistance)
        {
            if (deltaTime <= 0f) return current;
            Vector3 delta = to - from; delta.y = 0f;
            // Reposicionamiento: más de lo que se puede recorrer en ese tiempo más un margen fijo.
            if (delta.magnitude > teleportDistance + maxSpeed * deltaTime) return 0f;
            float raw = Mathf.Min(delta.magnitude / deltaTime, maxSpeed);
            return Mathf.Lerp(current, raw, 1f - Mathf.Pow(Mathf.Clamp01(smoothing), deltaTime * 60f));
        }

        /// <summary>Escala uniforme para que una malla de altura <paramref name="meshHeight"/> mida <paramref name="target"/>.</summary>
        public static float FitScale(float meshHeight, float target)
            => meshHeight > 0.01f && target > 0f ? target / meshHeight : 1f;

        /// <summary>Crea el héroe (una vez) y decide si se ve entero o solo su sombra.</summary>
        public void Present(bool firstPerson)
        {
            _firstPerson = firstPerson;
            if (_hero == null && _heroPrefab != null) Build();
            if (_hero == null) return; // sin modelo: queda la cápsula
            if (_placeholder) _placeholder.enabled = false;
            var mode = firstPerson ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            foreach (var r in _renderers) if (r) r.shadowCastingMode = mode;
            ApplyTint();
        }

        /// <summary>Derribado: el cuerpo se atenúa (equivale al gris de la cápsula).</summary>
        public void SetDowned(bool downed)
        {
            if (_downed == downed) return;
            _downed = downed;
            ApplyTint();
        }

        private void Build()
        {
            _hero = Instantiate(_heroPrefab, transform, false);
            _hero.name = "Heroe_C2";
            foreach (var t in _hero.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = gameObject.layer;
            foreach (var c in _hero.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
            }
            _renderers = _hero.GetComponentsInChildren<Renderer>(true);
            _hero.transform.localRotation = Quaternion.Euler(0f, _yawOffset, 0f);
            _hero.transform.localScale = Vector3.one;
            _hero.transform.localPosition = Vector3.zero;
            // Ajuste por límites reales: pies en _feetOffset y altura _height, sin depender de la escala del FBX.
            Bounds b = WorldBounds(_renderers);
            float scale = FitScale(b.size.y, _height);
            _hero.transform.localScale = Vector3.one * scale;
            b = WorldBounds(_renderers);
            Vector3 feet = transform.InverseTransformPoint(new Vector3(b.center.x, b.min.y, b.center.z));
            _hero.transform.localPosition = new Vector3(-feet.x, _feetOffset - feet.y, -feet.z);
            _animator = _hero.GetComponentInChildren<Animator>(true);
            if (!_animator) _animator = _hero.AddComponent<Animator>();
            if (_controller) _animator.runtimeAnimatorController = _controller;
            _animator.applyRootMotion = false;
            _animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            _rootBone = FindDeep(_hero.transform, _rootBoneName);
            if (_rootBone) _rootRest = _hero.transform.InverseTransformPoint(_rootBone.position);
            _block = new MaterialPropertyBlock();
            _lastPosition = transform.position;
            _windowTime = 0f;
            _speed = 0f;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        /// <summary>Animación en el sitio: conserva la altura animada de la raíz y su posición horizontal de reposo.</summary>
        public static Vector3 InPlace(Vector3 animatedLocal, Vector3 restLocal)
            => new Vector3(restLocal.x, animatedLocal.y, restLocal.z);

        private static Bounds WorldBounds(Renderer[] renderers)
        {
            bool any = false; Bounds b = default;
            foreach (var r in renderers)
            {
                if (!r) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        private void ApplyTint()
        {
            if (_renderers == null || _block == null) return;
            Color c = _downed ? new Color(0.35f, 0.35f, 0.35f, 1f) : Color.white;
            foreach (var r in _renderers)
            {
                if (!r) continue;
                r.GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, c);
                _block.SetColor(ColorId, c);
                r.SetPropertyBlock(_block);
            }
        }

        private void LateUpdate()
        {
            Vector3 position = transform.position;
            if (!_animator || !_animator.isActiveAndEnabled) { _lastPosition = position; _windowTime = 0f; return; }
            // Ventana de medida (~60 ms): el transform puede moverse solo en los ticks de simulación, no en cada
            // fotograma; medir por ventana evita que los fotogramas sin tick hundan la velocidad.
            _windowTime += Time.deltaTime;
            if (_windowTime >= MeasureWindow)
            {
                _speed = Step(_speed, _lastPosition, position, _windowTime, _smoothing, _maxLocomotionSpeed, _teleportDistance);
                _lastPosition = position;
                _windowTime = 0f;
            }
            float shown = _downed ? 0f : _speed;
            _animator.SetFloat(SpeedId, shown);
            _animator.speed = PlaybackRate(shown, _runReferenceSpeed);
            if (_rootBone)
            {
                Transform h = _hero.transform;
                _rootBone.position = h.TransformPoint(InPlace(h.InverseTransformPoint(_rootBone.position), _rootRest));
            }
        }

        /// <summary>Ritmo del Animator: 1 hasta la carrera de referencia; más rápido al esprintar, acotado a 2.</summary>
        public static float PlaybackRate(float speed, float runReference)
            => runReference <= 0f ? 1f : Mathf.Clamp(speed / runReference, 1f, 2f);
    }
}
