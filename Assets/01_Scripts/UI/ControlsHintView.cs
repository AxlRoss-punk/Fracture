using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    [DisallowMultipleComponent]
    public sealed class ControlsHintView : MonoBehaviour
    {
        [SerializeField] private TMPro.TMP_Text _text;
        [SerializeField, TextArea] private string _message = MissionGuidancePresentation.DefaultControls;

        public void Show(MissionSnapshot snapshot)
        {
            if (_text) _text.text = MissionGuidancePresentation.Controls(snapshot, _message);
        }

        public void Clear() { if (_text) _text.text = string.Empty; }
        private void OnDisable() => Clear();
    }
}
