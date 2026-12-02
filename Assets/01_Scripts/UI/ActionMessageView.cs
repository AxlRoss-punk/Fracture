using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    [DisallowMultipleComponent]
    public sealed class ActionMessageView : MonoBehaviour
    {
        [SerializeField] private TMPro.TMP_Text _text;
        [SerializeField] private CanvasGroup _group;
        [SerializeField, Min(0f)] private float _duration = 1.2f;
        private double _shownAt;
        private bool _visible;

        public void Show(ActionResult result, double presentationTime)
        {
            string message = HudPresentation.Message(result.Reason);
            // Una confirmación o un duplicado no borra el rechazo que sigue visible.
            if (message.Length == 0) return;
            ShowText(message, presentationTime);
        }
        public void ShowText(string message, double presentationTime)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            _shownAt = presentationTime;
            _visible = true;
            if (_text) _text.text = message;
            Render(presentationTime);
        }

        public void Render(double presentationTime)
        {
            float alpha = _visible ? HudPresentation.MessageAlpha(_shownAt, presentationTime, _duration) : 0f;
            if (_group) _group.alpha = alpha;
            if (alpha <= 0f) Clear();
        }

        public void Clear()
        {
            _visible = false;
            if (_text) _text.text = string.Empty;
            if (_group) _group.alpha = 0f;
        }
    }
}
