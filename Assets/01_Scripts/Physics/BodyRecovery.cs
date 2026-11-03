using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Physics
{
    /// <summary>Estado por registro. Solo ManipulableBody lo avanza desde el conductor.</summary>
    internal sealed class BodyRecovery
    {
        // Profundidad máxima tolerada en metros antes de considerar ocupada la pose original.
        private const float PenetrationTolerance = 0.02f;

        private readonly Vector3 _position;
        private readonly Quaternion _rotation;
        private double? _outsideSince;
        private RecoveryReason _reason;

        public BodyRecovery(Rigidbody body)
        {
            _position = body.position;
            _rotation = body.rotation;
        }

        public bool Simulate(ManipulableBody target, Rigidbody body, ManipulableData data,
            Bounds bounds, in SimulationStep step, out BodyRecovered recovered)
        {
            recovered = default;
            Vector3 position = body.position;
            if (position.y > bounds.max.y && data.Ceiling == CeilingPolicy.CancelGravity)
                target.RestoreGravity();

            bool below = position.y < bounds.min.y;
            bool sides = position.x < bounds.min.x || position.x > bounds.max.x
                || position.z < bounds.min.z || position.z > bounds.max.z;
            if (!below && !sides)
            {
                _outsideSince = null;
                return false;
            }
            if (!_outsideSince.HasValue)
            {
                _outsideSince = step.Time;
                _reason = below ? RecoveryReason.BelowVolume : RecoveryReason.OutsideSides;
            }
            if (step.Time - _outsideSince.Value < data.RecoveryDelay || !PoseIsFree(body))
                return false;

            target.RestoreGravity();
            body.position = _position;
            body.rotation = _rotation;
            // Sincroniza también Transform: el siguiente cuerpo del mismo tick debe ver esta pose.
            body.transform.SetPositionAndRotation(_position, _rotation);
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.WakeUp();
            UnityEngine.Physics.SyncTransforms();
            _outsideSince = null;
            recovered = new BodyRecovered(target.Id, _reason, step.Tick);
            return true;
        }

        private bool PoseIsFree(Rigidbody body)
        {
            // El delta se calcula desde Transform para conservar offsets de colliders hijos.
            Quaternion delta = _rotation * Quaternion.Inverse(body.transform.rotation);
            bool hasSolid = false;
            foreach (Collider own in body.GetComponentsInChildren<Collider>())
            {
                if (!own.enabled || own.isTrigger || own.attachedRigidbody != body)
                    continue;
                hasSolid = true;
                // ComputePenetration exige al menos una forma primitiva o malla convexa.
                if (!(own is BoxCollider) && !(own is SphereCollider) && !(own is CapsuleCollider)
                    && !(own is MeshCollider mesh && mesh.convex))
                    return false;
                Vector3 position = _position + delta * (own.transform.position - body.transform.position);
                Quaternion rotation = delta * own.transform.rotation;
                Vector3 center = _position + delta * (own.bounds.center - body.transform.position);
                Collider[] neighbours = UnityEngine.Physics.OverlapSphere(center,
                    own.bounds.extents.magnitude, ~0, QueryTriggerInteraction.Ignore);
                foreach (Collider other in neighbours)
                {
                    if (other.attachedRigidbody == body)
                        continue;
                    // Un contacto superficial (p. ej. apoyado en el suelo) no ocupa la pose:
                    // PhysX lo reporta como penetración mínima dentro del contact offset.
                    if (UnityEngine.Physics.ComputePenetration(own, position, rotation,
                        other, other.transform.position, other.transform.rotation, out _, out float depth)
                        && depth > PenetrationTolerance)
                        return false;
                }
            }
            // Sin geometría sólida no se puede verificar una pose segura.
            return hasSolid;
        }
    }
}
