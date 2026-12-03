using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Physics
{
    /// <summary>Estado por registro. Solo ManipulableBody lo avanza desde el conductor.</summary>
    internal sealed class BodyRecovery
    {
        // Solo los contactos originales conservan el margen de apoyo de PhysX.
        private const float SupportTolerance = 0.02f;
        private const float NumericalTolerance = 0.001f;

        private readonly List<InitialContact> _initialContacts = new List<InitialContact>();

        private sealed class InitialContact
        {
            public Collider Own;
            public Collider Other;
            public Matrix4x4 OtherTransform;
        }

        private readonly Vector3 _position;
        private readonly Quaternion _rotation;
        private double? _outsideSince;
        private RecoveryReason _reason;

        public BodyRecovery(Rigidbody body)
        {
            _position = body.position;
            _rotation = body.rotation;
            UnityEngine.Physics.SyncTransforms();
            foreach (Collider own in body.GetComponentsInChildren<Collider>())
            {
                if (!own.enabled || own.isTrigger || own.attachedRigidbody != body
                    || !SupportedShape(own))
                    continue;
                foreach (Collider other in UnityEngine.Physics.OverlapSphere(own.bounds.center,
                    own.bounds.extents.magnitude + NumericalTolerance, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (other.attachedRigidbody == body)
                        continue;
                    bool penetrates = UnityEngine.Physics.ComputePenetration(own,
                        own.transform.position, own.transform.rotation, other,
                        other.transform.position, other.transform.rotation, out _, out float depth);
                    // ClosestPoint incluye el contacto exacto que ComputePenetration puede excluir.
                    Vector3 otherPoint = other.ClosestPoint(own.bounds.center);
                    bool touches = (own.ClosestPoint(otherPoint) - otherPoint).sqrMagnitude
                        <= NumericalTolerance * NumericalTolerance;
                    if ((penetrates && depth <= SupportTolerance) || (!penetrates && touches))
                        _initialContacts.Add(new InitialContact
                        {
                            Own = own,
                            Other = other,
                            OtherTransform = other.transform.localToWorldMatrix
                        });
                }
            }
        }

        private static bool SupportedShape(Collider own)
            => own is BoxCollider || own is SphereCollider || own is CapsuleCollider
                || (own is MeshCollider mesh && mesh.convex);

        private float ToleranceFor(Collider own, Collider other)
        {
            foreach (InitialContact contact in _initialContacts)
                // Las referencias no transfieren el margen a un collider sustituto.
                if (contact.Own == own && contact.Other && contact.Other == other
                    && contact.OtherTransform.Equals(other.transform.localToWorldMatrix))
                    return SupportTolerance;
            return NumericalTolerance;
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

            target.GetComponent<WindBody>()?.Invalidate();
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

        public bool PoseIsFree(Rigidbody body)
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
                if (!SupportedShape(own))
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
                    // Un objeto nuevo bloquea incluso si invade menos que el margen de apoyo.
                    if (UnityEngine.Physics.ComputePenetration(own, position, rotation,
                        other, other.transform.position, other.transform.rotation, out _, out float depth)
                        && depth > ToleranceFor(own, other))
                        return false;
                }
            }
            // Sin geometría sólida no se puede verificar una pose segura.
            return hasSolid;
        }
        public void RestoreCanonical(ManipulableBody target, Rigidbody body)
        {
            target.RestoreGravity(); target.GetComponent<WindBody>()?.Invalidate();
            body.position = _position; body.rotation = _rotation;
            body.transform.SetPositionAndRotation(_position, _rotation);
            if (!body.isKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
            _outsideSince = null; UnityEngine.Physics.SyncTransforms();
        }
    }
}
