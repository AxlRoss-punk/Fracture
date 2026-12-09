using Fracture.Contracts;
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
        /// <summary>N1 abre la campaña: usa su imagen y, si no existe, la de la intro del caos.</summary>
        public static Texture Load(string key)
        {
            var tex = Resources.Load<Texture>(Folder + key);
            if (!tex && key == N1) tex = Resources.Load<Texture>(Folder + Intro);
            return tex;
        }
    }

    public sealed class StoryBackdrop : MonoBehaviour
    {
        public static readonly Color Fallback = new Color(0.03f, 0.035f, 0.045f, 0.92f);
        private RawImage _image;
        private GameObject _root;
        private string _key;
        public bool Visible => _root && _root.activeSelf;
        public bool HasImage => _image && _image.texture;
        public string Key => _key;

        public static StoryBackdrop Create(Transform owner)
        {
            var go = new GameObject("StoryBackdrop_D067"); go.transform.SetParent(owner, false);
            var b = go.AddComponent<StoryBackdrop>(); b.Build(); return b;
        }
        private void Build()
        {
            _root = new GameObject("Lienzo", typeof(RectTransform), typeof(Canvas));
            _root.transform.SetParent(transform, false);
            var canvas = _root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = -50;
            var go = new GameObject("Imagen", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            go.transform.SetParent(_root.transform, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            _image = go.GetComponent<RawImage>(); _image.raycastTarget = false;
            _root.SetActive(false);
        }
        public void Show(string key)
        {
            if (!_root) return;
            if (_key != key)
            {
                _key = key; var tex = StoryBackdropTable.Load(key);
                _image.texture = tex; _image.color = tex ? Color.white : Fallback;
                var fit = _image.GetComponent<AspectRatioFitter>();
                fit.aspectMode = tex ? AspectRatioFitter.AspectMode.EnvelopeParent : AspectRatioFitter.AspectMode.None;
                if (tex) fit.aspectRatio = tex.width / (float)Mathf.Max(1, tex.height);
            }
            if (!_root.activeSelf) _root.SetActive(true);
        }
        public void Hide() { if (_root && _root.activeSelf) _root.SetActive(false); }
    }
}
