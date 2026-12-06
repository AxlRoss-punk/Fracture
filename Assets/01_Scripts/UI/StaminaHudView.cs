using UnityEngine;
using UnityEngine.UI;

namespace Fracture.UI
{
    /// <summary>
    /// D-064: barra fina de resistencia de carrera bajo la retícula. Se crea sola la primera vez que la
    /// composición (Offline o Fusion) presenta un valor, así no exige montaje en escena; se oculta llena.
    /// No consulta reglas de juego: solo pinta la fracción y si el jugador está agotado.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StaminaHudView : MonoBehaviour
    {
        public static readonly Color Normal = new Color(.35f, .95f, .85f, .9f);
        public static readonly Color Exhausted = new Color(1f, .3f, .25f, .9f);
        private static StaminaHudView _instance;
        private Image _fill;
        private GameObject _root;
        private Sprite _sprite;
        private float _lastPresented;
        private const float StaleAfter = .25f; // sin valores nuevos (caído, pausa, victoria) = se oculta

        /// <summary>Pinta la resistencia del jugador local. Fracción ≥ 1 sin agotamiento = oculta.</summary>
        public static void Present(float fraction, bool exhausted)
        {
            if (!_instance)
            {
                if (fraction >= .999f && !exhausted) return; // no crear nada mientras no haga falta
                _instance = Create();
            }
            _instance.Render(fraction, exhausted);
        }

        public static bool IsVisible => _instance && _instance._root && _instance._root.activeSelf;
        public static float ShownFraction => _instance && _instance._fill ? _instance._fill.fillAmount : 1f;

        private static StaminaHudView Create()
        {
            var go = new GameObject("D064_StaminaHud", typeof(Canvas), typeof(CanvasScaler));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 40;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);
            var view = go.AddComponent<StaminaHudView>();
            view._root = new GameObject("Barra", typeof(RectTransform), typeof(Image));
            view._root.transform.SetParent(go.transform, false);
            var back = (RectTransform)view._root.transform;
            back.anchorMin = back.anchorMax = new Vector2(.5f, .5f);
            back.sizeDelta = new Vector2(140f, 6f); back.anchoredPosition = new Vector2(0f, -48f);
            var backImage = view._root.GetComponent<Image>(); backImage.color = new Color(0f, 0f, 0f, .45f); backImage.raycastTarget = false;
            var fillGo = new GameObject("Relleno", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(back, false);
            var fill = (RectTransform)fillGo.transform;
            fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.offsetMin = new Vector2(1f, 1f); fill.offsetMax = new Vector2(-1f, -1f);
            view._fill = fillGo.GetComponent<Image>();
            view._fill.sprite = view._sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f));
            view._fill.type = Image.Type.Filled; view._fill.fillMethod = Image.FillMethod.Horizontal; view._fill.raycastTarget = false;
            return view;
        }

        private void Render(float fraction, bool exhausted)
        {
            _lastPresented = Time.unscaledTime;
            fraction = float.IsFinite(fraction) ? Mathf.Clamp01(fraction) : 1f;
            bool show = exhausted || fraction < .999f;
            if (_root.activeSelf != show) _root.SetActive(show);
            if (!show) return;
            _fill.fillAmount = fraction;
            _fill.color = exhausted ? Exhausted : Normal;
        }

        private void LateUpdate()
        {
            if (_root && _root.activeSelf && Time.unscaledTime - _lastPresented > StaleAfter) _root.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            if (_sprite) Destroy(_sprite);
        }
    }
}
