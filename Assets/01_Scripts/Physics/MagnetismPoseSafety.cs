using System.Collections.Generic;
using UnityEngine;

namespace Fracture.Physics
{
    /// <summary>No cerrar una puerta ni recuperar cajas sobre un jugador/cuerpo ajeno al reinicio.</summary>
    public static class MagnetismPoseSafety
    {
        public static bool IsFree(Transform root, Vector3 position, Quaternion rotation,
            ISet<Rigidbody> resettingBodies = null)
        {
            var ownColliders = new HashSet<Collider>(root.GetComponentsInChildren<Collider>());
            Quaternion delta = rotation * Quaternion.Inverse(root.rotation);
            foreach (var own in ownColliders)
            {
                if (!own.enabled || own.isTrigger) continue;
                // El montaje usa cajas; fallar cerrado ante una malla no convexa.
                if (!(own is BoxCollider || own is SphereCollider || own is CapsuleCollider
                    || own is MeshCollider mesh && mesh.convex)) return false;
                Vector3 targetPosition = position + delta * (own.transform.position - root.position);
                Quaternion targetRotation = delta * own.transform.rotation;
                // Centro desde el Transform de destino, no desde Collider.bounds: los bounds siguen la
                // pose física del Rigidbody, que puede diferir del Transform (interpolación o una pose
                // escrita en Rigidbody.position sin simular) y desplazaría la consulta.
                Vector3 localCenter = own is BoxCollider box ? box.center : own is SphereCollider sphere ? sphere.center
                    : own is CapsuleCollider capsule ? capsule.center : own.transform.InverseTransformPoint(own.bounds.center);
                Vector3 center = targetPosition + targetRotation * Vector3.Scale(localCenter, own.transform.lossyScale);
                foreach (var other in UnityEngine.Physics.OverlapSphere(center,
                    own.bounds.extents.magnitude + 0.01f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (ownColliders.Contains(other) || (other.attachedRigidbody
                        && resettingBodies != null && resettingBodies.Contains(other.attachedRigidbody))) continue;
                    if (UnityEngine.Physics.ComputePenetration(own, targetPosition, targetRotation,
                        other, other.transform.position, other.transform.rotation, out _, out float depth)
                        && depth > 0.02f) return false; // tolerancia de apoyo del MVP
                }
            }
            return true;
        }
    }
}
