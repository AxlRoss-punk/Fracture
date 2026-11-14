using System;
using UnityEngine;

namespace Fracture.Physics
{
    /// <summary>Compuerta del banco: se retira al unir una pieza. Mantener un rodeo seguro en el montaje.</summary>
    [DisallowMultipleComponent]
    public sealed class MagnetismMechanism : MonoBehaviour
    {
        [SerializeField] private Transform _panel;
        [SerializeField] private Vector3 _openOffset = new Vector3(0f, 3f, 0f);
        private Vector3 _closedPosition;
        private bool _captured;
        public bool IsActive { get; private set; }
        public bool IsOpen { get; private set; }
        public bool ClosePending { get; private set; }
        public event Action<bool> StateChanged;
        public bool IsConfigured => _panel && _panel != transform && _panel.IsChildOf(transform);

        public void Present(bool active)
        {
            if (!IsConfigured) return;
            if (!_captured) { _closedPosition = _panel.localPosition; _captured = true; }
            bool canClose = !IsOpen || active || MagnetismPoseSafety.IsFree(_panel,
                _panel.parent.TransformPoint(_closedPosition), _panel.rotation);
            PresentReplicated(active, active || !canClose, !active && !canClose);
        }
        public void PresentReplicated(bool active, bool open, bool closePending)
        {
            if (!IsConfigured) return;
            if (!_captured) { _closedPosition = _panel.localPosition; _captured = true; }
            _panel.localPosition = _closedPosition + (open ? _openOffset : Vector3.zero);
            IsOpen = open; ClosePending = closePending;
            if (IsActive == active) return;
            IsActive = active;
            StateChanged?.Invoke(active);
        }
        private void OnDisable() => Present(false);
    }
}
