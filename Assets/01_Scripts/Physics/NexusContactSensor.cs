using UnityEngine;

namespace Fracture.Physics
{
    public enum NexusContactKind { WestPlate, EastPlate, Armour, Band, Top }
    /// <summary>Un sensor en cada collider estático. No decide fases ni aplica fuerzas.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Collider))]
    public sealed class NexusContactSensor : MonoBehaviour
    {
        [SerializeField] private NexusPhysicsBridge _bridge;
        [SerializeField] private NexusContactKind _kind;
        private Collider _surface;
        public Collider Surface => _surface ? _surface : (_surface = GetComponent<Collider>());
        public NexusContactKind Kind => _kind;
        private void OnCollisionEnter(Collision collision) { if (isActiveAndEnabled && _bridge) _bridge.Contact(this, collision); }
        private void OnCollisionStay(Collision collision) { if (isActiveAndEnabled && _bridge) _bridge.Contact(this, collision); }
        private void OnCollisionExit(Collision collision) { if (isActiveAndEnabled && _bridge) _bridge.Exit(this, collision); }
        private void OnDisable() { if (_bridge) _bridge.Remove(this); }
    }
}
