using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    [DisallowMultipleComponent]
    public sealed class ReticleView : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Image _image;
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _validColor = Color.cyan;

        public void Show(TargetQueryResult target)
        {
            if (_image)
                _image.color = HudPresentation.ReticleColor(target.IsValid ? target.Reason : TargetQueryReason.NoTarget,
                    _normalColor, _validColor);
        }
    }
}
