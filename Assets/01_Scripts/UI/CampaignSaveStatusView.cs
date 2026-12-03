using TMPro;
using UnityEngine;

namespace Fracture.UI
{
    public sealed class CampaignSaveStatusView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _text;
        public void Present(string message, int lives)
        { if (_text) _text.text = "Vidas del equipo: " + lives + (string.IsNullOrEmpty(message) ? "" : "\n" + message); }
    }
}
