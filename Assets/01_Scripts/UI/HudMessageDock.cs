using TMPro;
using UnityEngine;

namespace Fracture.UI
{
    /// <summary>
    /// D-065: separa los avisos sin tocar su lógica. El mismo <see cref="ActionMessageView"/> se muestra
    /// junto a la mira cuando es un aviso de acción y en la zona de eventos (arriba a la derecha) cuando
    /// es historia o aviso del dispositivo («¡Emboscada!» incluido).
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(ActionMessageView))]
    public sealed class HudMessageDock : MonoBehaviour
    {
        private ActionMessageView _view;
        private RectTransform _rect;
        private TMP_Text _text;
        private float _margin = 24f;
        private bool? _docked;

        public bool InEventZone => _docked == true;

        public void Configure(float margin) { EnsureInit(); _margin = margin; }

        private float _fontSize;

        private void Awake() => EnsureInit();

        private void EnsureInit()
        {
            if (_rect) return;
            _view = GetComponent<ActionMessageView>();
            _rect = transform as RectTransform;
            _text = GetComponent<TMP_Text>();
            _fontSize = _text ? _text.fontSize : 24f;
        }

        private void LateUpdate() => Dock(_view && (_view.IsStoryVisible || _view.IsDeviceVisible));

        public void Dock(bool events)
        {
            EnsureInit();
            if (!_rect || _docked == events) return;
            _docked = events;
            if (events)
            {
                _rect.anchorMin = _rect.anchorMax = _rect.pivot = new Vector2(1f, 1f);
                _rect.anchoredPosition = new Vector2(-_margin, -112f);
                _rect.sizeDelta = new Vector2(620f, 120f);
                if (_text) { _text.alignment = TextAlignmentOptions.TopRight; _text.fontSize = Mathf.Min(_fontSize, 22f); }
            }
            else
            {
                _rect.anchorMin = _rect.anchorMax = new Vector2(0.5f, 0.5f);
                _rect.pivot = new Vector2(0f, 0.5f);
                _rect.anchoredPosition = new Vector2(64f, 28f);
                _rect.sizeDelta = new Vector2(520f, 40f);
                if (_text) { _text.alignment = TextAlignmentOptions.Left; _text.fontSize = Mathf.Min(_fontSize, 24f); }
            }
        }
    }
}
