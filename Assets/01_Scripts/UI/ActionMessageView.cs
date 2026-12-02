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
        private bool _storyVisible;
        private float _shownDuration;
        private ActionResult? _deferredResult;
        private double _deferredAt;
        public bool IsVisible => _visible;
        public bool IsStoryVisible => _visible && _storyVisible;

        public void Show(ActionResult result, double presentationTime)
        {
            string message = HudPresentation.Message(result.Reason);
            // Una confirmación o un duplicado no borra el rechazo que sigue visible.
            if (message.Length == 0) return;
            // Conserva el tiempo de lectura de la historia; al terminar solo queda el rechazo más reciente y vigente.
            if (_storyVisible) { _deferredResult = result; _deferredAt = presentationTime; return; }
            _deferredResult = null;
            ShowFor(message, presentationTime, _duration);
        }

        /// <summary>Aviso directo (p. ej. concesión del dispositivo): responde a una acción del jugador y sustituye a la historia visible.</summary>
        public void ShowText(string message, double presentationTime)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            _deferredResult = null;
            ShowFor(message, presentationTime, Mathf.Max(2.5f, message.Length * 0.055f));
        }

        private void ShowFor(string message, double presentationTime, float duration)
        {
            _shownAt = presentationTime;
            _visible = true;
            _storyVisible = false;
            _shownDuration = duration;
            if (_text) _text.text = message;
            Render(presentationTime);
        }

        public void Render(double presentationTime)
        {
            float alpha = _visible ? HudPresentation.MessageAlpha(_shownAt, presentationTime, _shownDuration) : 0f;
            if (_visible && _storyVisible)
                alpha = Mathf.Clamp01((float)(_shownAt + _shownDuration - presentationTime));
            if (_group) _group.alpha = alpha;
            if (alpha <= 0f)
            {
                var deferred = _deferredResult;
                double deferredAt = _deferredAt;
                Clear();
                if (deferred.HasValue && presentationTime - deferredAt < _duration)
                { Show(deferred.Value, deferredAt); Render(presentationTime); }
            }
        }

        public void Clear()
        {
            _visible = false;
            _storyVisible = false;
            _deferredResult = null;
            if (_text) _text.text = string.Empty;
            if (_group) _group.alpha = 0f;
        }

        public void ShowStory(string message, double presentationTime)
        {
            if (string.IsNullOrEmpty(message)) return;
            _shownAt = presentationTime;
            _visible = _storyVisible = true;
            _deferredResult = null;
            // La frase narrativa necesita más lectura que un rechazo de habilidad.
            _shownDuration = Mathf.Max(4f, message.Length * 0.055f);
            if (_text) _text.text = message;
            Render(presentationTime);
        }

        public void ClearStory() { if (_storyVisible) Clear(); }
    }
}
