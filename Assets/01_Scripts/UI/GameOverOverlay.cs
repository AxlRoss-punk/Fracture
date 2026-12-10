using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fracture.UI
{
    /// <summary>D-067 A1: «GAME OVER» grande y centrado (solo presentación; lo enciende PlayerHealthView).</summary>
    public sealed class GameOverOverlay : MonoBehaviour
    {
        public static readonly Color Accent = new Color(0.92f, 0.22f, 0.24f, 1f);
        private TMP_Text _title, _detail;
        private GameObject _root;
        public bool Visible => _root && _root.activeSelf;
        public string Title => _title ? _title.text : "";

        /// <summary>
        /// D-067d: lienzo raíz propio. Anidado bajo el texto de vida heredaba su rect de la esquina inferior izquierda
        /// (un Canvas anidado ignora su modo y su CanvasScaler) y el título salía descentrado. El dueño lo destruye.
        /// </summary>
        public static GameOverOverlay Create(Transform owner)
        {
            var go = new GameObject("GameOverOverlay_D067");
            if (owner)
            {
                var scene = owner.gameObject.scene;
                if (scene.name == "DontDestroyOnLoad") DontDestroyOnLoad(go);
                else if (scene.IsValid() && scene.isLoaded && scene != go.scene) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            }
            var overlay = go.AddComponent<GameOverOverlay>();
            overlay.Build();
            return overlay;
        }
        private void Build()
        {
            _root = new GameObject("Lienzo", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _root.transform.SetParent(transform, false);
            var canvas = _root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 90; // D-067d: sobre el HUD (10), bajo el aviso de carga de Fusion (100).
            var scaler = _root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            var shade = new GameObject("Velo", typeof(RectTransform), typeof(Image));
            shade.transform.SetParent(_root.transform, false); Stretch(shade.GetComponent<RectTransform>());
            var img = shade.GetComponent<Image>(); img.color = new Color(0.02f, 0.03f, 0.04f, .72f); img.raycastTarget = false;
            _title = Text("Titulo", 150, new Vector2(0, 40), FontStyles.Bold);
            _title.color = Accent; _title.characterSpacing = 18; _title.text = "GAME OVER";
            _detail = Text("Detalle", 34, new Vector2(0, -80), FontStyles.Normal);
            _detail.color = new Color(.82f, .88f, .9f, 1f);
            _root.SetActive(false);
        }
        private TMP_Text Text(string name, float size, Vector2 offset, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(_root.transform, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(1800, size * 1.6f); rt.anchoredPosition = offset;
            var t = go.GetComponent<TextMeshProUGUI>(); t.fontSize = size; t.alignment = TextAlignmentOptions.Center;
            t.fontStyle = style; t.raycastTarget = false; t.enableWordWrapping = false;
            return t;
        }
        private static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }
        public void Show(string detail)
        {
            if (!_root) return;
            if (!_root.activeSelf) _root.SetActive(true);
            if (_detail.text != detail) _detail.text = detail;
        }
        public void Hide() { if (_root && _root.activeSelf) _root.SetActive(false); }
    }
}
