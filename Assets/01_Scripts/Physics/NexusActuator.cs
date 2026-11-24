using Fracture.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Physics
{
    /// <summary>Escribe únicamente mecanismos exclusivos de N3; nunca registra K como pieza o habilidad.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(NexusPhysicsBridge))]
    public sealed class NexusActuator : MonoBehaviour
    {
        [SerializeField] private GameObject _shield;
        [SerializeField] private Transform _westShutter, _eastShutter, _screen;
        [SerializeField] private Vector3 _westOpenOffset = new Vector3(0, 2.5f, 0);
        [SerializeField] private Vector3 _eastOpenOffset = new Vector3(0, 2.5f, 0);
        private Vector3 _westClosed, _eastClosed, _screenDown;
        private NexusPhysicsBridge _bridge;
        private NexusSettings _data;
        private bool _initialized, _lifting;
        private float _damping;
        private readonly Collider[] _contacts = new Collider[NexusPhysicsBridge.SampleCapacity];
        public bool IsConfigured => isActiveAndEnabled && _shield && _shield != gameObject && _westShutter && _eastShutter && _screen
            && _westShutter != transform && _eastShutter != transform && _screen != transform
            && _shield.scene == gameObject.scene && _westShutter.gameObject.scene == gameObject.scene
            && _eastShutter.gameObject.scene == gameObject.scene && _screen.gameObject.scene == gameObject.scene;
        public void Initialize(NexusSettings data)
        {
            if (_initialized) return;
            _bridge = GetComponent<NexusPhysicsBridge>(); _data = data;
            _westClosed = _westShutter.localPosition; _eastClosed = _eastShutter.localPosition;
            _screenDown = _screen.localPosition; _damping = _bridge.Counterweight.linearDamping;
            var scale = _bridge.Counterweight.transform.lossyScale;
            _bridge.Counterweight.GetComponent<BoxCollider>().size = new Vector3(data.CounterweightSize / Mathf.Abs(scale.x),
                data.CounterweightSize / Mathf.Abs(scale.y), data.CounterweightSize / Mathf.Abs(scale.z));
            _initialized = true;
        }
        public void Apply(NexusSnapshot state, float delta, bool authority)
        {
            if (!_initialized) return;
            _shield.SetActive(state.Shield);
            _westShutter.localPosition = _westClosed + (state.WestShutter == NexusShutter.Closed ? Vector3.zero : _westOpenOffset);
            _eastShutter.localPosition = _eastClosed + (state.EastShutter == NexusShutter.Closed ? Vector3.zero : _eastOpenOffset);
            _screen.localPosition = _screenDown + Vector3.up * state.ScreenHeight;
            var body = _bridge.Counterweight;
            if (!authority)
            {
                body.isKinematic = true; body.position = state.CounterweightPosition;
                body.transform.position = state.CounterweightPosition; return;
            }
            body.mass = _data.CounterweightMass;
            bool lift = state.Phase == NexusPhase.F1 && state.CounterweightAction == NexusAction.Executing;
            if (state.Phase == NexusPhase.F2 || state.Phase == NexusPhase.Stopped)
            {
                body.linearDamping = _damping; body.useGravity = false; _lifting = false;
                if (!body.isKinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
                body.isKinematic = true;
                body.constraints = RigidbodyConstraints.FreezeRotation;
                body.MovePosition(state.CounterweightPosition);
            }
            else
            {
                body.isKinematic = false;
                body.constraints = RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
                body.useGravity = !lift;
                body.linearDamping = lift ? _damping + _data.AdditionalDamping : _damping;
                if (lift)
                {
                    // Límite físico de ascenso de §0.5, independiente del paso y del amortiguamiento.
                    body.linearVelocity = NexusCounterweightRules.LiftVelocity(_data, body.position,
                        body.linearVelocity, UnityEngine.Physics.gravity, delta); body.WakeUp();
                }
                else if (_lifting)
                {
                    Vector3 falling = body.linearVelocity; falling.y = Mathf.Min(0, falling.y);
                    body.linearVelocity = falling; body.WakeUp();
                }
                _lifting = lift;
            }
            // PhysX omite OnCollisionStay en cuerpos dormidos. Se despiertan solo los candidatos
            // de las placas para obtener una observación de apoyo nueva en cada integración.
            if (state.Phase == NexusPhase.F1)
            { WakeCandidates(_bridge.WestPlate); WakeCandidates(_bridge.EastPlate); }
        }
        private void WakeCandidates(BoxCollider plate)
        {
            Bounds bounds = plate.bounds;
            int count = gameObject.scene.GetPhysicsScene().OverlapBox(bounds.center, bounds.extents + Vector3.up * _data.MaximumBaseGap,
                _contacts, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; ++i)
            {
                Rigidbody body = _contacts[i] ? _contacts[i].attachedRigidbody : null;
                if (body && !body.isKinematic && body.GetComponent<WindBody>()) body.WakeUp();
            }
        }
        public void Restore()
        {
            if (!_initialized) return;
            if (_westShutter) _westShutter.localPosition = _westClosed + _westOpenOffset;
            if (_eastShutter) _eastShutter.localPosition = _eastClosed;
            if (_screen) _screen.localPosition = _screenDown;
            if (_shield) _shield.SetActive(true);
            var body = _bridge ? _bridge.Counterweight : null;
            if (!body) return;
            if (!body.isKinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.isKinematic = false; body.linearDamping = _damping; body.useGravity = true;
            body.constraints = RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
            body.position = _data.CounterweightRest; body.transform.position = _data.CounterweightRest;
            _lifting = false;
        }
    }
}
