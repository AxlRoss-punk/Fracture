using System;
using Fracture.Contracts;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Physics
{
    /// <summary>Opt-in metálico. No añadir a decorado, jugadores ni Centinelas.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(ManipulableBody), typeof(Rigidbody))]
    public sealed class MagnetismBody : MonoBehaviour, IManipulable, IMagneticStateSource
    {
        private Rigidbody _body;
        private ManipulableBody _manipulable;
        private bool _latched;
        private bool _speedLimited;
        private float _originalMaxLinearVelocity;
        public EntityId Id => Manipulable ? Manipulable.Id : default;
        public ManipulationCapabilities Capabilities => Manipulable ? Manipulable.Capabilities : ManipulationCapabilities.None;
        private ManipulableBody Manipulable => _manipulable ? _manipulable : (_manipulable = GetComponent<ManipulableBody>());
        public Rigidbody Body => _body ? _body : (_body = GetComponent<Rigidbody>());
        public MagneticPolarity Polarity { get; private set; }
        public bool IsLatched => _latched;
        public bool IsAttached => _presentedLatch;
        public event Action<MagneticPolarity, bool> StateChanged;
        public bool IsAvailable => isActiveAndEnabled && Manipulable && Manipulable.isActiveAndEnabled
            && Body && (!Body.isKinematic || _latched);

        // Solo la composición autoritativa puede tocar cuerpo/captura. Los clientes llaman Present.
        public void ApplyMotion(Vector3 velocity, bool latched, Vector3 anchor)
        {
            if (latched)
            {
                if (!_latched)
                {
                    GetComponent<WindBody>()?.Invalidate();
                    Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero;
                }
                Body.isKinematic = true;
                Body.position = anchor;
                Body.transform.position = anchor;
            }
            else
            {
                if (_latched) Body.isKinematic = false;
                if (!Body.isKinematic) { Body.linearVelocity = velocity; Body.WakeUp(); }
            }
            _latched = latched;
        }

        public void Release()
        {
            if (_latched && Body) { Body.isKinematic = false; Body.WakeUp(); }
            _latched = false;
        }

        public void LimitSpeed(float maxSpeed)
        {
            if (!_speedLimited) { _originalMaxLinearVelocity = Body.maxLinearVelocity; _speedLimited = true; }
            // Incluye la integración de PhysX posterior al paso magnético; al retirar se restaura el dato original.
            Body.maxLinearVelocity = Mathf.Min(_originalMaxLinearVelocity, maxSpeed);
        }
        public void RestoreSpeedLimit()
        {
            if (_speedLimited && Body) Body.maxLinearVelocity = _originalMaxLinearVelocity;
            _speedLimited = false;
        }

        public void Present(MagneticPolarity polarity, bool latched)
        {
            // Estado visual separado de _latched: en clientes no se libera nunca el Rigidbody.
            if (Polarity == polarity && _presentedLatch == latched) return;
            Polarity = polarity; _presentedLatch = latched;
            StateChanged?.Invoke(polarity, latched);
        }
        private bool _presentedLatch;
        private void OnDisable() { Release(); RestoreSpeedLimit(); Present(MagneticPolarity.None, false); }
    }
}
