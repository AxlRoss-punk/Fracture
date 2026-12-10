using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fracture.UI
{
    /// <summary>
    /// D-069d: portada de arranque. La primera vez que el proceso abre el menú principal (sin argumentos de QA),
    /// muestra `Resources/Portada/portada.png` a pantalla completa con el título y una barra de carga de
    /// <see cref="Duration"/> s; bloquea los clics del menú y se desvanece al terminar. Orden 200: encima de todo.
    /// </summary>
    public sealed class SplashScreen : MonoBehaviour
    {
        public const string ImagePath = "Portada/portada";
        public const float Duration = 5f, FadeTime = .4f;
        public const int SortingOrder = 200;
        public const string RunnerPath = "Portada/heroe_barra";
        public const float RunnerSize = 135f, RunnerBobHeight = 10f, RunnerStepRate = 3f;
        private static readonly Color Accent = new Color32(0x2E, 0xE6, 0xE6, 0xFF);
        private static readonly Color Ink = new Color32(0xE6, 0xE4, 0xDE, 0xFF);
        private static bool _shown;

        private CanvasGroup _group;
        private RectTransform _fill, _runner;
        public bool HasRunner => _runner;
        private TMP_Text _percent;
        private float _elapsed;

        public float Elapsed => _elapsed;
        public float Progress => BarProgress(_elapsed);
        public bool HasImage { get; private set; }

        /// <summary>Barra lineal de 0 a 1 en <see cref="Duration"/> s.</summary>
        public static float BarProgress(float elapsed) => Mathf.Clamp01(elapsed / Duration);
        /// <summary>Opacidad: 1 durante la carga y desvanecimiento en <see cref="FadeTime"/> s después.</summary>
        public static float Alpha(float elapsed) => 1f - Mathf.Clamp01((elapsed - Duration) / FadeTime);
        public static bool Finished(float elapsed) => elapsed >= Duration + FadeTime;
        /// <summary>Rebote de carrera (0..RunnerBobHeight px); quieto cuando la barra está llena.</summary>
        public static float RunnerBob(float elapsed)
            => elapsed >= Duration ? 0f : Mathf.Abs(Mathf.Sin(elapsed * RunnerStepRate * Mathf.PI)) * RunnerBobHeight;
        /// <summary>Balanceo de zancada en grados, inclinado hacia delante.</summary>
        public static float RunnerTilt(float elapsed)
            => elapsed >= Duration ? 0f : -6f + Mathf.Sin(elapsed * RunnerStepRate * Mathf.PI) * 4f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnce() => _shown = false;

        /// <summary>Muestra la portada una sola vez por proceso; nunca en modo por lotes.</summary>
        public static SplashScreen ShowOnce(Transform owner)
        {
            if (_shown || Application.isBatchMode) return null;
            _shown = true;
            return Create(owner);
        }

        public static SplashScreen Create(Transform owner)
        {
            var go = new GameObject("Portada_D069d");
            if (owner) go.transform.SetParent(owner, false);
            var s = go.AddComponent<SplashScreen>(); s.Build(); return s;
        }

        private void Build()
        {
            var root = new GameObject("Lienzo", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = SortingOrder;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            _group = root.GetComponent<CanvasGroup>();

            // Negro de fondo (atrapa los clics) e imagen que cubre la pantalla conservando su proporción.
            var black = Panel(root.transform, "Negro", Color.black, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            black.raycastTarget = true;
            var tex = Resources.Load<Texture>(ImagePath);
            HasImage = tex;
            var imgGo = new GameObject("Imagen", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            imgGo.transform.SetParent(root.transform, false);
            var raw = imgGo.GetComponent<RawImage>(); raw.texture = tex; raw.raycastTarget = false;
            var fitter = imgGo.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = tex ? (float)tex.width / tex.height : 16f / 9f;
            if (!tex) raw.color = new Color(.05f, .06f, .08f, 1f);

            // Degradado inferior para que título y barra se lean sobre la ilustración.
            Panel(root.transform, "Sombra", new Color(0f, 0f, 0f, .2f), Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 470f));
            Panel(root.transform, "Banda", new Color(.01f, .015f, .025f, .78f), Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 350f));
            Panel(root.transform, "Linea", Accent, Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, 350f), new Vector2(0f, 352f));

            var title = Text(root.transform, "Titulo", "FRACTURE", 120f, FontStyles.Bold, Ink, new Vector2(0f, 295f), new Vector2(1400f, 140f));
            title.characterSpacing = 22f;
            var sub = Text(root.transform, "Subtitulo", "REALITY WARFARE", 34f, FontStyles.Bold, Accent, new Vector2(0f, 218f), new Vector2(1000f, 50f));
            sub.characterSpacing = 28f;

            // Barra de carga: carril fino y relleno que crece de izquierda a derecha.
            var track = Panel(root.transform, "Barra", new Color(1f, 1f, 1f, .12f), new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(-500f, 42f), new Vector2(500f, 50f));
            var fill = Panel(track.transform, "Relleno", Accent, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            _fill = fill.rectTransform;
            // El héroe corre sobre la punta del relleno (rebote y balanceo de zancada).
            var heroTex = Resources.Load<Texture>(RunnerPath);
            if (heroTex)
            {
                var heroGo = new GameObject("Heroe", typeof(RectTransform), typeof(RawImage));
                heroGo.transform.SetParent(track.transform, false);
                _runner = heroGo.GetComponent<RectTransform>();
                _runner.anchorMin = _runner.anchorMax = new Vector2(0f, 1f);
                _runner.pivot = new Vector2(.5f, 0f); _runner.sizeDelta = new Vector2(RunnerSize, RunnerSize);
                var hero = heroGo.GetComponent<RawImage>(); hero.texture = heroTex; hero.raycastTarget = false;
            }
            Text(root.transform, "Cargando", "CARGANDO", 22f, FontStyles.Bold, new Color(1f, 1f, 1f, .7f), new Vector2(-380f, 18f), new Vector2(240f, 30f)).characterSpacing = 10f;
            _percent = Text(root.transform, "Porcentaje", "0 %", 22f, FontStyles.Bold, Accent, new Vector2(440f, 18f), new Vector2(120f, 30f));
            Apply();
        }

        private void Update() => Advance(Time.unscaledDeltaTime);

        /// <summary>Avanza el reloj (tiempo real, independiente de timeScale) y destruye la portada al terminar.</summary>
        public void Advance(float dt)
        {
            _elapsed += Mathf.Max(0f, dt);
            Apply();
            if (!Finished(_elapsed)) return;
            if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
        }

        private void Apply()
        {
            float p = Progress;
            if (_fill) _fill.anchorMax = new Vector2(p, 1f);
            if (_runner)
            {
                _runner.anchorMin = _runner.anchorMax = new Vector2(p, 1f);
                _runner.anchoredPosition = new Vector2(0f, RunnerBob(_elapsed));
                _runner.localRotation = Quaternion.Euler(0f, 0f, RunnerTilt(_elapsed));
            }
            if (_percent) _percent.text = Mathf.RoundToInt(p * 100f) + " %";
            if (_group)
            {
                _group.alpha = Alpha(_elapsed);
                // Durante el desvanecimiento el menú vuelve a recibir clics.
                _group.blocksRaycasts = _elapsed < Duration;
            }
        }

        private static Image Panel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
            var img = go.GetComponent<Image>(); img.color = color; img.raycastTarget = false;
            return img;
        }

        private static TMP_Text Text(Transform parent, string name, string text, float size, FontStyles style, Color color, Vector2 position, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = new Vector2(.5f, 0f);
            rt.sizeDelta = box; rt.anchoredPosition = position;
            var t = go.GetComponent<TextMeshProUGUI>(); t.text = text; t.fontSize = size; t.fontStyle = style; t.color = color;
            t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }
    }
}
