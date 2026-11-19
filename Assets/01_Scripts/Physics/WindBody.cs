using System;
using UnityEngine;

namespace Fracture.Physics
{
    /// <summary>Adhesión voluntaria de piezas. No añadir a actores, decorado ni anclajes.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(ManipulableBody), typeof(Rigidbody))]
    public sealed class WindBody : MonoBehaviour
    {
        private Rigidbody _body;
        private ManipulableBody _manipulable;
        public Rigidbody Body => _body ? _body : (_body = GetComponent<Rigidbody>());
        public ManipulableBody Manipulable => _manipulable ? _manipulable : (_manipulable = GetComponent<ManipulableBody>());
        public ulong Epoch { get; private set; } = 1;
        public bool ReturnPending { get; private set; }
        public bool IsCaptured => GetComponent<MagnetismBody>() is MagnetismBody magnetic && magnetic.IsLatched;
        public bool IsAvailable => isActiveAndEnabled && Manipulable && Manipulable.isActiveAndEnabled
            && Manipulable.IsRegistered && Manipulable.Id.IsValid && Body && !Body.isKinematic
            && !IsCaptured && !ReturnPending && GetComponent<IManipulationHost>() == null
            && !GetComponentInParent<CharacterController>();
        public event Action Invalidated;

        /// <summary>Antes de capturar, retornar o cambiar de registro. Una corriente vieja no puede revivir.</summary>
        public void Invalidate()
        {
            Epoch = checked(Epoch + 1);
            Invalidated?.Invoke();
        }
        public void BeginReturn() { ReturnPending = true; Invalidate(); }
        public void EndReturn() { ReturnPending = false; }
        private void OnDisable() => Invalidate();
    }
}
