using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    [DisallowMultipleComponent]
    public sealed class ReticleView : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Image _image;
        [Tooltip("Piezas adicionales de la retícula (p. ej. líneas de la cruz) que comparten el color.")]
        [SerializeField] private UnityEngine.UI.Image[] _parts;
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _validColor = Color.cyan;

        public void Show(TargetQueryResult target)
        {
            Color color = HudPresentation.ReticleColor(target.IsValid ? target.Reason : TargetQueryReason.NoTarget,
                _normalColor, _validColor);
            if (_image)
                _image.color = color;
            if (_parts == null)
                return;
            foreach (UnityEngine.UI.Image part in _parts)
                if (part)
                    part.color = color;
        }
    }
}
