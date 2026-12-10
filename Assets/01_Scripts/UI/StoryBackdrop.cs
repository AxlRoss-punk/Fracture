using Fracture.Contracts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fracture.UI
{
    /// <summary>D-067 A8: imagen de fondo opcional detrás del texto de historia. Por datos: basta con dejar
    /// `Assets/Resources/Historia/{clave}.png` (claves en <see cref="Keys"/>); si falta, fondo oscuro.</summary>
    public static class StoryBackdropTable
    {
        public const string Folder = "Historia/";
        public const string Intro = "intro", N1 = "n1", N2 = "n2", N3 = "n3", Final = "final";
        public static readonly string[] Keys = { Intro, N1, N2, N3, Final };
        public static string ForLevel(LevelId level)
            => level == LevelId.N1 ? N1 : level == LevelId.N2 ? N2 : level == LevelId.N3 ? N3 : Intro;
        /// <summary>D-067f: rótulo de la franja de diálogo para cada clave.</summary>
        public static string Title(string key)
            => key == N1 ? "NIVEL 1 · EL EXPERIMENTO" : key == N2 ? "NIVEL 2 · CAMPO MAGNÉTICO"
             : key == N3 ? "NIVEL 3 · ACCESO AL NÚCLEO" : key == Final ? "EPÍLOGO" : "FRACTURE";
        /// <summary>N1 abre la campaña: usa su imagen y, si no existe, la de la intro del caos.</summary>
        public static Texture Load(string key)
        {
            var tex = Resources.Load<Texture>(Folder + key);
            if (!tex && key == N1) tex = Resources.Load<Texture>(Folder + Intro);
            return tex;
        }
    }

    /// <summary>
    /// D-067f: escena de historia a pantalla completa (imagen que cubre toda la pantalla) con una franja de diálogo
    /// abajo, estilo cinemática: línea de acento, rótulo y texto. Lienzo raíz propio (un Canvas anidado heredaba el
    /// rect de 100×100 de su dueño y la imagen salía pequeña en el centro, encima del texto). Orden 80: sobre el HUD
    /// (10) y la barra de carrera (40), bajo GAME OVER (90) y el aviso de carga de Fusion (100). El dueño lo destruye.
    /// </summary>
    public sealed class StoryBackdrop : MonoBehaviour
    {
        public static readonly Color Fallback = new Color(0.03f, 0.035f, 0.045f, 0.92f);
        public static readonly Color Accent = new Color(0.36f, 0.86f, 0.92f, 1f);
        public const int SortingOrder = 80;
        private RawImage _image;
        private TMP_Text _title, _body;
        private GameObject _root;
        private string _key;
        public bool Visible => _root && _root.activeSelf;
        public bool HasImage => _image && _image.texture;
        public string Key => _key;
        public string Title => _title ? _title.text : "";
        public string Body => _body ? _body.text : "";

        public static StoryBackdrop Create(Transform owner)
        {
            var go = new GameObject("StoryBackdrop_D067");
            if (owner)
            {
                var scene = owner.gameObject.scene;
                if (scene.name == "DontDestroyOnLoad") DontDestroyOnLoad(go);
                else if (scene.IsValid() && scene.isLoaded && scene != go.scene) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            }
            var b = go.AddComponent<StoryBackdrop>(); b.Build(); return b;
        }

        private void Build()
        {
            _root = new GameObject("Lienzo", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _root.transform.SetParent(transform, false);
            var canvas = _root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = SortingOrder;
            var scaler = _root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;

            // Fondo negro bajo la imagen (bandas si la pantalla no es 16:9) y la imagen cubriendo toda la pantalla.
            Panel("Negro", Color.black, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var go = new GameObject("Imagen", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            go.transform.SetParent(_root.transform, false);
            Stretch(go.GetComponent<RectTransform>());
            _image = go.GetComponent<RawImage>(); _image.raycastTarget = false;

            // Franja de diálogo: degradado suave hacia arriba, banda oscura y línea de acento.
            Panel("Sombra", new Color(0f, 0f, 0f, .35f), Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 400f));
            Panel("Franja", new Color(0.015f, 0.02f, 0.03f, .86f), Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 290f));
            Panel("Linea", Accent, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 290f), new Vector2(0f, 293f));
            Panel("Marca", Accent, Vector2.zero, Vector2.zero, new Vector2(120f, 196f), new Vector2(126f, 246f));

            _title = Text("Rotulo", new Vector2(146f, 196f), new Vector2(-120f, 250f), 34f, FontStyles.Bold);
            _title.color = Accent; _title.characterSpacing = 6f; _title.textWrappingMode = TextWrappingModes.NoWrap;
            _body = Text("Texto", new Vector2(146f, 34f), new Vector2(-120f, 190f), 31f, FontStyles.Normal);
            _body.color = new Color(.9f, .93f, .95f, 1f); _body.textWrappingMode = TextWrappingModes.Normal;
            _body.enableAutoSizing = true; _body.fontSizeMin = 20f; _body.fontSizeMax = 31f; _body.lineSpacing = 6f;
            _body.alignment = TextAlignmentOptions.TopLeft;
            _root.SetActive(false);
        }

        private Image Panel(string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_root.transform, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
            var img = go.GetComponent<Image>(); img.color = color; img.raycastTarget = false;
            return img;
        }

        private TMP_Text Text(string name, Vector2 offsetMin, Vector2 offsetMax, float size, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(_root.transform, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(1f, 0f);
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
            var t = go.GetComponent<TextMeshProUGUI>(); t.fontSize = size; t.fontStyle = style; t.raycastTarget = false;
            t.alignment = TextAlignmentOptions.BottomLeft;
            return t;
        }

        private static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }

        public void Show(string key) => Show(key, null);

        /// <summary>Muestra la imagen de <paramref name="key"/> a pantalla completa con su rótulo y el texto dado.</summary>
        public void Show(string key, string body)
        {
            if (!_root) return;
            if (_key != key)
            {
                _key = key; var tex = StoryBackdropTable.Load(key);
                _image.texture = tex; _image.color = tex ? Color.white : Fallback;
                var fit = _image.GetComponent<AspectRatioFitter>();
                fit.aspectMode = tex ? AspectRatioFitter.AspectMode.EnvelopeParent : AspectRatioFitter.AspectMode.None;
                if (tex) fit.aspectRatio = tex.width / (float)Mathf.Max(1, tex.height);
                else Stretch(_image.rectTransform);
                _title.text = StoryBackdropTable.Title(key);
            }
            string text = body ?? string.Empty;
            if (_body.text != text) _body.text = text;
            if (!_root.activeSelf) _root.SetActive(true);
        }

        public void Hide() { if (_root && _root.activeSelf) _root.SetActive(false); }
    }
}
