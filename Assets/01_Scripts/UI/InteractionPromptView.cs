using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    [DisallowMultipleComponent]
    public sealed class InteractionPromptView : MonoBehaviour
    {
        [SerializeField] private TMPro.TMP_Text _text;
        public void ShowAction(string action) { if (_text) _text.text = "E — " + action; }
        public void ShowInfo(string text) { if (_text) _text.text = text; }
        public void Show(string displayName, ObjectiveSnapshot state)
        {
            if (_text) _text.text = HudPresentation.Interaction(displayName, state);
        }
        public void Clear() { if (_text) _text.text = string.Empty; }
    }
}
