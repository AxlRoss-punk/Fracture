using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    [DisallowMultipleComponent]
    public sealed class WindHudView : MonoBehaviour
    {
        [SerializeField] private TMPro.TMP_Text _text;
        private readonly WindPresentation _presentation = new WindPresentation();
        public void SetAvailable(bool available, string selectionLabel = "")
        {
            _presentation.Available = available; _presentation.SelectionLabel = selectionLabel;
            _presentation.Result = WindReason.Duplicate; Render();
        }
        public void SetSelection(AbilityKind kind) { _presentation.Selected = kind; Render(); }
        public void SetState(WindPlayerSnapshot state) { _presentation.State = state; Render(); }
        public void ShowResult(WindReason reason) { _presentation.Result = reason; Render(); }
        private void Render() { if (_text) _text.text = _presentation.Text; }
        private void OnDisable() { if (_text) _text.text = string.Empty; }
    }
}
