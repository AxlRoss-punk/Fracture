using TMPro;
using UnityEngine;

namespace Fracture.UI
{
    public sealed class CampaignSaveStatusView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _text;
        private string _message = "";
        private int _lives;
        private bool _livesShownByHealth;
        /// <summary>Con Health activo, PlayerHealthView ya muestra las vidas del equipo; aquí solo queda el aviso de guardado.</summary>
        public bool LivesShownByHealth
        {
            get => _livesShownByHealth;
            set { if (_livesShownByHealth == value) return; _livesShownByHealth = value; Refresh(); }
        }
        public void Present(string message, int lives) { _message = message ?? ""; _lives = lives; Refresh(); }
        private void Refresh()
        {
            if (!_text) return;
            _text.text = _livesShownByHealth ? _message
                : "Vidas del equipo: " + _lives + (string.IsNullOrEmpty(_message) ? "" : "\n" + _message);
        }
    }
}
