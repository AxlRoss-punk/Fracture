using UnityEngine;

namespace Fracture.UI
{
    [DisallowMultipleComponent]
    public sealed class GrenadeView : MonoBehaviour
    {
        [SerializeField] private TMPro.TMP_Text _text;
        public bool IsConfigured => isActiveAndEnabled && _text && _text.isActiveAndEnabled;
        public void Present(string message) { if (_text && _text.text != message) _text.text = message; }
    }
}
