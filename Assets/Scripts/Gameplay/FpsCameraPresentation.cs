using UnityEngine;

namespace Fracture.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class FpsCameraPresentation : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private Transform _cameraPivot;

        private void Awake()
        {
            if (_input == null || _input.transform != transform || _cameraPivot == null
                || _cameraPivot == transform || !_cameraPivot.IsChildOf(transform))
            {
                Debug.LogError("FpsCameraPresentation requiere el lector del cuerpo y un pivote hijo.", this);
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            Vector2 orientation = _input.Orientation;
            // Solo presentación: la dirección de movimiento usa el yaw del frame simulado.
            transform.rotation = Quaternion.Euler(0f, orientation.x, 0f);
            _cameraPivot.localRotation = Quaternion.Euler(orientation.y, 0f, 0f);
        }
    }
}
