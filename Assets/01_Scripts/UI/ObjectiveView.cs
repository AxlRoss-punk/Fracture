using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    [DisallowMultipleComponent]
    public sealed class ObjectiveView : MonoBehaviour
    {
        [SerializeField] private TMPro.TMP_Text _text;
        public void Show(MissionSnapshot snapshot)
        {
            if (_text) _text.text = HudPresentation.Objective(snapshot);
        }
        public void Clear() { if (_text) _text.text = string.Empty; }
    }
}
