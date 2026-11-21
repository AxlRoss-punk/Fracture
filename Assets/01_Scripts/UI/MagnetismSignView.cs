using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    /// <summary>Indicador TMP separado del material de la caja: convive con resaltado y brillo de gravedad.</summary>
    [DisallowMultipleComponent]
    public sealed class MagnetismSignView : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour _source;
        [SerializeField] private TMPro.TMP_Text _label;
        [SerializeField] private bool _fixedAnchor;
        [SerializeField, Tooltip("Indicador de Centinela: adhesión temporal, sin etiqueta de carga infinita.")]
        private bool _sentinel;
        private IMagneticStateSource _state;
        private void OnEnable()
        {
            _state = _source as IMagneticStateSource;
            if (_state == null) { if (_label) _label.text = string.Empty; return; }
            _state.StateChanged += Present;
            Present(_state.Polarity, _state.IsAttached);
        }
        private void Present(MagneticPolarity sign, bool attached)
        {
            if (!_label) return;
            if (_sentinel && sign == MagneticPolarity.None) { _label.text = string.Empty; return; }
            _label.text = (_fixedAnchor ? "IMÁN FIJO " : sign == MagneticPolarity.None ? "METAL " : "")
                + MagnetismHudView.Sign(sign) + (_sentinel ? " · INMÓVIL"
                    : attached ? " · UNIDO" : sign == MagneticPolarity.None ? "" : " · ∞");
            _label.color = sign == MagneticPolarity.Positive ? new Color(1f, 0.45f, 0.25f)
                : sign == MagneticPolarity.Negative ? new Color(0.25f, 0.8f, 1f) : Color.white;
        }
        private void OnDisable()
        {
            if (_state != null) _state.StateChanged -= Present;
            _state = null;
            if (_label) _label.text = string.Empty;
        }
    }
}
