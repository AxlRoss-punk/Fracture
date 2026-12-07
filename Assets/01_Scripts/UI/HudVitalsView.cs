using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fracture.UI
{
    /// <summary>
    /// D-065: barra de VIDA de líneas finas, cargas del escudo y vidas del equipo. Solo lee lo que ya
    /// presenta <see cref="PlayerHealthView"/>; no consulta sistemas de juego.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HudVitalsView : MonoBehaviour
    {
        public const float LowHealth = 40f;
        private PlayerHealthView _source;
        private HudTheme _theme;
        private Image _fill;
        private TMP_Text _label, _lives;
        private Image[] _pips = new Image[0];
        private RectTransform _shieldRow;

        public string Label => _label ? _label.text : string.Empty;
        public float Fill => _fill ? _fill.fillAmount : 0f;

        public static HudVitalsView Create(RectTransform canvas, PlayerHealthView source, HudTheme theme, Vector2 position)
        {
            var go = new GameObject("Vitales_D065", typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = position; rect.sizeDelta = new Vector2(420f, 40f);
            var view = go.AddComponent<HudVitalsView>();
            view.Build(theme);
            view.Bind(source);
            return view;
        }

        private void Build(HudTheme theme)
        {
            _theme = theme;
            _label = HudWidgets.Text(transform, "Etiqueta", theme, 18f, new Vector2(0f, 14f), new Vector2(200f, 24f));
            var back = HudWidgets.Panel(transform, "Fondo", theme, new Vector2(0f, 0f), new Vector2(320f, 10f));
            _fill = HudWidgets.Fill(back.transform, "Relleno", theme.Line);
            _lives = HudWidgets.Text(transform, "Vidas", theme, 18f, new Vector2(330f, -4f), new Vector2(90f, 20f));
            _shieldRow = new GameObject("Escudo", typeof(RectTransform)).GetComponent<RectTransform>();
            _shieldRow.SetParent(transform, false);
            _shieldRow.anchorMin = _shieldRow.anchorMax = _shieldRow.pivot = Vector2.zero;
            _shieldRow.anchoredPosition = new Vector2(208f, 14f); _shieldRow.sizeDelta = new Vector2(112f, 20f);
        }

        public void Bind(PlayerHealthView source)
        {
            if (_source) _source.Changed -= Render;
            _source = source;
            if (_source) _source.Changed += Render;
            Render();
        }

        private void OnDestroy() { if (_source) _source.Changed -= Render; }

        private void Render()
        {
            var state = _source ? _source.Snapshot : default;
            bool valid = state.Personal.Player.IsValid;
            gameObject.SetActive(true);
            foreach (Transform child in transform) child.gameObject.SetActive(valid);
            if (!valid) return;
            float health = state.Personal.Health, maximum = Mathf.Max(1f, state.Personal.Maximum);
            bool low = health < LowHealth || state.Downed;
            _fill.fillAmount = Mathf.Clamp01(health / maximum);
            _fill.color = low ? _theme.Alert : _theme.Line;
            _label.text = state.Downed ? "VIDA — DERRIBADO" : "VIDA " + health.ToString("0");
            _label.color = low ? _theme.Alert : _theme.Text;
            _lives.text = "EQUIPO ×" + state.Lives;

            var shield = _source.Shield;
            _shieldRow.gameObject.SetActive(shield.Available);
            if (!shield.Available) return;
            if (_pips.Length != shield.Maximum)
            {
                foreach (var pip in _pips) if (pip) Destroy(pip.gameObject);
                _pips = new Image[Mathf.Max(0, shield.Maximum)];
                for (int i = 0; i < _pips.Length; i++)
                    _pips[i] = HudWidgets.Panel(_shieldRow, "Carga" + i, _theme, new Vector2(24f + i * 22f, 2f), new Vector2(16f, 12f));
            }
            for (int i = 0; i < _pips.Length; i++)
                _pips[i].color = i < shield.Charges ? (shield.Active ? _theme.Alert : _theme.Line) : _theme.Panel;
        }
    }

    /// <summary>D-065: piezas de presentación de líneas finas reutilizables.</summary>
    public static class HudWidgets
    {
        public static TMP_Text Text(Transform parent, string name, HudTheme theme, float size, Vector2 position, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.fontSize = size; text.color = theme.Text; text.raycastTarget = false;
            text.alignment = TextAlignmentOptions.BottomLeft; text.enableWordWrapping = false;
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = position; rect.sizeDelta = box;
            return text;
        }

        public static Image Panel(Transform parent, string name, HudTheme theme, Vector2 position, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = theme.Panel; image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = position; rect.sizeDelta = box;
            Frame(image.rectTransform, theme);
            return image;
        }

        public static Image Fill(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color; image.raycastTarget = false;
            image.type = Image.Type.Filled; image.fillMethod = Image.FillMethod.Horizontal;
            image.sprite = WhiteSprite;
            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(2f, 2f); rect.offsetMax = new Vector2(-2f, -2f);
            return image;
        }

        /// <summary>Marco de cuatro líneas finas (sustituye a Outline, que tiñe los fondos translúcidos).</summary>
        public static void Frame(RectTransform target, HudTheme theme, float alpha = 0.85f)
        {
            if (!target || target.Find("Marco_D065")) return;
            var root = new GameObject("Marco_D065", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(target, false);
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            Color color = theme.Line; color.a = alpha;
            float w = Mathf.Max(1f, theme.LineWidth);
            Line(root, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -w), Vector2.zero, color);
            Line(root, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, w), color);
            Line(root, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(w, 0f), color);
            Line(root, new Vector2(1f, 0f), Vector2.one, new Vector2(-w, 0f), Vector2.zero, color);
        }

        /// <summary>Divisiones verticales finas sobre una barra (energía segmentada).</summary>
        public static void Segments(RectTransform target, int count, HudTheme theme)
        {
            if (!target || count < 2 || target.Find("Segmentos_D065")) return;
            var root = new GameObject("Segmentos_D065", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(target, false);
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            Color color = theme.Panel; color.a = 1f;
            for (int i = 1; i < count; i++)
            {
                float x = (float)i / count;
                Line(root, new Vector2(x, 0f), new Vector2(x, 1f), new Vector2(-1f, 0f), new Vector2(1f, 0f), color);
            }
        }

        private static void Line(RectTransform parent, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var go = new GameObject("Linea", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>(); image.color = color; image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
        }

        private static Sprite _white;
        private static Sprite WhiteSprite
        {
            get
            {
                if (_white) return _white;
                var texture = Texture2D.whiteTexture;
                _white = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                return _white;
            }
        }
    }
}
