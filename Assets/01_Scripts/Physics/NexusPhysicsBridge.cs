using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Physics
{
    /// <summary>Solo observaciones. C1 se arma antes de Simulate(k) y se drena únicamente en k+1.</summary>
    [DisallowMultipleComponent]
    public sealed class NexusPhysicsBridge : MonoBehaviour
    {
        // Límites de captura, no balance; desbordamiento descarta el lote entero, nunca un sello parcial.
        public const int SampleCapacity = 128;
        [SerializeField] private BoxCollider _westPlate, _eastPlate;
        [SerializeField] private BoxCollider _westShutterSweep, _eastShutterSweep, _screenSweep, _gateCrossing;
        [SerializeField] private Rigidbody _counterweight;
        private readonly List<NexusGrateSample> _grates = new List<NexusGrateSample>();
        private readonly List<NexusImpactSample> _impacts = new List<NexusImpactSample>();
        private readonly NexusContactBook _contacts = new NexusContactBook();
        private readonly Dictionary<NexusPiece, WindBody> _samplePieces = new Dictionary<NexusPiece, WindBody>();
        private readonly Dictionary<Collider, int> _colliderTokens = new Dictionary<Collider, int>();
        private int _nextToken;
        private readonly Collider[] _overlaps = new Collider[SampleCapacity];
        private NexusSnapshot _armed;
        private bool _capturing, _overflow;
        public Rigidbody Counterweight => _counterweight;
        public BoxCollider WestPlate => _westPlate;
        public BoxCollider EastPlate => _eastPlate;
        public bool IsConfigured => isActiveAndEnabled && SolidPlate(_westPlate) && SolidPlate(_eastPlate) && _westPlate != _eastPlate
            && Volume(_westShutterSweep) && Volume(_eastShutterSweep) && Volume(_screenSweep) && Volume(_gateCrossing)
            && _counterweight && _counterweight.gameObject.scene == gameObject.scene
            && _counterweight.GetComponent<BoxCollider>() && !_counterweight.GetComponent<BoxCollider>().isTrigger
            && NexusSettings.VectorFinite(_counterweight.transform.lossyScale)
            && _counterweight.transform.lossyScale.x != 0 && _counterweight.transform.lossyScale.y != 0 && _counterweight.transform.lossyScale.z != 0
            && !_counterweight.GetComponent<ManipulableBody>() && !_counterweight.GetComponent<WindBody>()
            && !_counterweight.GetComponent<MagnetismBody>();
        private bool SolidPlate(BoxCollider plate) => plate && plate.enabled && plate.gameObject.activeInHierarchy
            && plate.gameObject.scene == gameObject.scene && !plate.isTrigger && !plate.attachedRigidbody;
        private bool Volume(BoxCollider volume) => volume && volume.enabled && volume.gameObject.activeInHierarchy
            && volume.gameObject.scene == gameObject.scene && volume.isTrigger;
        public void Arm(NexusSnapshot snapshot) { _armed = snapshot; _capturing = true; }
        public void Clear()
        { _grates.Clear(); _impacts.Clear(); _contacts.Clear(); _samplePieces.Clear(); _colliderTokens.Clear(); _nextToken = 0; _capturing = _overflow = false; }
        public void Drain(ulong epoch, ulong tick, List<NexusGrateSample> grates, List<NexusImpactSample> impacts)
        {
            grates.Clear(); impacts.Clear();
            if (!_overflow && tick > 0)
            {
                foreach (var sample in _grates)
                    if (sample.Epoch == epoch && sample.Tick == tick - 1 && Current(sample.Piece)) grates.Add(sample);
                foreach (var sample in _impacts)
                    if (sample.Epoch == epoch && sample.Tick == tick - 1 && Current(sample.Piece)) impacts.Add(sample);
            }
            _grates.Clear(); _impacts.Clear(); _samplePieces.Clear(); _overflow = false; _capturing = false;
        }
        private bool Current(NexusPiece piece) => _samplePieces.TryGetValue(piece, out var body) && body && body.IsAvailable
            && body.Epoch == piece.Generation && body.Manipulable.Id.Value == piece.Id;
        private static bool Piece(Rigidbody body, out NexusPiece piece)
        {
            piece = default;
            if (!body || body.isKinematic) return false;
            var wind = body.GetComponent<WindBody>();
            // N3 registra todas sus piezas. K, actores y decorado quedan fuera por construcción.
            if (!wind || !wind.IsAvailable) return false;
            piece = new NexusPiece(wind.Manipulable.Id.Value, wind.Epoch); return piece.IsValid;
        }
        internal void Contact(NexusContactSensor sensor, Collision collision)
        {
            if (!_capturing || _overflow || !sensor.Surface || !Piece(collision.rigidbody, out var piece)) return;
            var body = collision.rigidbody;
            _samplePieces[piece] = body.GetComponent<WindBody>();
            if (sensor.Kind == NexusContactKind.WestPlate || sensor.Kind == NexusContactKind.EastPlate)
            {
                BoxCollider plate = sensor.Kind == NexusContactKind.WestPlate ? _westPlate : _eastPlate;
                if (sensor.Surface != plate) return;
                Bounds bounds = default; bool found = false;
                foreach (var collider in body.GetComponentsInChildren<Collider>())
                    if (collider.enabled && !collider.isTrigger && collider.attachedRigidbody == body)
                    { if (!found) { bounds = collider.bounds; found = true; } else bounds.Encapsulate(collider.bounds); }
                if (!found) return;
                var center = bounds.center - new Vector3(plate.bounds.center.x, plate.bounds.max.y, plate.bounds.center.z);
                Vector3 speed = body.linearVelocity;
                Add(new NexusGrateSample(piece, _armed.Epoch, _armed.Tick, _armed.Phase,
                    sensor.Kind == NexusContactKind.WestPlate ? 0 : 1, body.mass,
                    Mathf.Abs(bounds.min.y - plate.bounds.max.y), new Vector2(speed.x, speed.z).magnitude, center, true));
                return;
            }
            if (!_contacts.Enter(piece, Token(sensor.Surface), Token(collision.collider), _armed.Tick, out ulong encounter)) return;
            for (int i = 0; i < collision.contactCount; ++i)
            {
                ContactPoint contact = collision.GetContact(i);
                if (contact.thisCollider != sensor.Surface && contact.otherCollider != sensor.Surface) continue;
                Vector3 towardCore = sensor.Surface.bounds.center - body.worldCenterOfMass;
                // La velocidad pertenece a ESTE callback de k. Nunca usa la velocidad cacheada en k-1.
                float closing = NexusImpactKinematics.Approach(collision.relativeVelocity, contact.normal, towardCore);
                Add(new NexusImpactSample(piece, _armed.Epoch, _armed.Tick, _armed.Phase, encounter,
                    body.mass, contact.point.y, closing, sensor.Kind == NexusContactKind.Band));
            }
        }
        private void Add(NexusGrateSample sample)
        { if (_grates.Count + _impacts.Count >= SampleCapacity) _overflow = true; else _grates.Add(sample); }
        private void Add(NexusImpactSample sample)
        { if (_grates.Count + _impacts.Count >= SampleCapacity) _overflow = true; else _impacts.Add(sample); }
        internal void Exit(NexusContactSensor sensor, Collision collision)
        { if (sensor.Surface) _contacts.Exit(Token(sensor.Surface), Token(collision.collider)); }
        internal void Remove(NexusContactSensor sensor)
        { if (sensor.Surface) _contacts.RemoveSurface(Token(sensor.Surface)); }
        private int Token(Collider collider)
        {
            if (!_colliderTokens.TryGetValue(collider, out int token))
            { token = checked(++_nextToken); _colliderTokens.Add(collider, token); }
            return token;
        }

        public bool CrossedGate(Vector3 playerCenter) => _gateCrossing && _gateCrossing.bounds.Contains(playerCenter);
        public NexusSafety SampleSafety(NexusSettings data, NexusSnapshot snapshot, bool access, bool crossedGate, bool neutralized)
        {
            Bounds screen = _screenSweep.bounds;
            float low = Mathf.Min(screen.max.y, screen.min.y + snapshot.ScreenHeight);
            screen.SetMinMax(new Vector3(screen.min.x, low, screen.min.z), screen.max);
            return new NexusSafety(access, crossedGate, Occupied(_westShutterSweep.bounds), Occupied(_eastShutterSweep.bounds),
                Occupied(new Bounds(data.CounterweightSweepCenter, data.CounterweightSweepSize)), Occupied(screen), neutralized);
        }
        private bool Occupied(Bounds bounds)
        {
            if (bounds.size.y <= 0) return false;
            int count = gameObject.scene.GetPhysicsScene().OverlapBox(bounds.center, bounds.extents, _overlaps, Quaternion.identity,
                ~0, QueryTriggerInteraction.Ignore);
            if (count == _overlaps.Length) return true;
            for (int i = 0; i < count; ++i)
            {
                Collider collider = _overlaps[i];
                if (!collider || collider.attachedRigidbody == _counterweight) continue;
                if (collider.GetComponentInParent<CharacterController>()) return true;
                var piece = collider.GetComponentInParent<WindBody>();
                if (piece && piece.Manipulable && piece.Manipulable.Id.IsValid) return true;
            }
            return false;
        }
    }
}
