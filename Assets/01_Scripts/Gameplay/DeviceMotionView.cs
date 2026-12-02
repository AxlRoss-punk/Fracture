using UnityEngine;

namespace Fracture.Gameplay
{
    /// <summary>Solo en Dispositivo_Vista, hijo de la cámara. Nunca escribe en la cámara ni en el jugador.</summary>
    [DefaultExecutionOrder(400), DisallowMultipleComponent]
    public sealed class DeviceMotionView : MonoBehaviour
    {
        [SerializeField] private DeviceViewData _data;
        private readonly DeviceViewSettings _defaults = new DeviceViewSettings();
        private readonly DeviceViewMotion _motion = new DeviceViewMotion();
        private Vector3 _restPosition, _velocity;
        private Quaternion _restRotation;
        private bool _captured, _downed;
        public DeviceViewSettings Settings => _data && _data.Settings != null && _data.Settings.IsValid ? _data.Settings : _defaults;

        private void OnEnable()
        {
            if (GetComponentInChildren<Camera>(true) || !GetComponentInParent<Camera>())
            {
                Debug.LogError("DeviceMotionView debe estar en un hijo visual de la cámara local.", this);
                enabled = false; return;
            }
            _restPosition = transform.localPosition; _restRotation = transform.localRotation; _captured = true;
            ResetPresentation();
        }
        public void SetMotion(Vector3 localVelocity, bool downed) { _velocity = localVelocity; _downed = downed; }
        public void Confirm() { if (isActiveAndEnabled) _motion.Confirm(); }
        public void ResetPresentation()
        {
            _motion.Reset(); _velocity = default; _downed = false;
            if (_captured) { transform.localPosition = _restPosition; transform.localRotation = _restRotation; }
        }
        private void LateUpdate()
        {
            var pose = _motion.Step(_velocity, _downed, Time.deltaTime, Settings);
            transform.localPosition = _restPosition + pose.Position;
            transform.localRotation = _restRotation * Quaternion.Euler(pose.Rotation);
        }
        private void OnDisable() { ResetPresentation(); _captured = false; }
    }
}
