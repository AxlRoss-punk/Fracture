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
                Matrix4x4 matrix = Matrix4x4.TRS(position, delta, Vector3.one)
                    * Matrix4x4.Translate(-root.position) * own.transform.localToWorldMatrix;
                // PhysX no representa cizallamiento. No reconstruirlo con lossyScale: rechazar
                // conservadoramente hijos rotados bajo escala no uniforme, incluso sin ocupantes.
                Vector3 x = matrix.GetColumn(0), y = matrix.GetColumn(1), z = matrix.GetColumn(2);
                if (x.sqrMagnitude < 1e-10f || y.sqrMagnitude < 1e-10f || z.sqrMagnitude < 1e-10f
                    || Mathf.Abs(Vector3.Dot(x.normalized, y.normalized)) > .0001f
                    || Mathf.Abs(Vector3.Dot(x.normalized, z.normalized)) > .0001f
                    || Mathf.Abs(Vector3.Dot(y.normalized, z.normalized)) > .0001f) return false;
                Vector3 targetPosition = matrix.MultiplyPoint3x4(Vector3.zero);
                Quaternion targetRotation = delta * own.transform.rotation;
                Bounds local;
                if (own is BoxCollider box) local = new Bounds(box.center, box.size);
                else if (own is MeshCollider convex)
                {
                    if (!convex.sharedMesh) return false;
                    local = convex.sharedMesh.bounds;
                }
                else if (own is SphereCollider sphere) local = new Bounds(sphere.center, Vector3.one * sphere.radius * 2);
                else
                {
                    var capsule = (CapsuleCollider)own;
                    local = new Bounds(capsule.center, Vector3.one * Mathf.Max(capsule.height, capsule.radius * 2));
                }
                Vector3 center = matrix.MultiplyPoint3x4(local.center);
                // El máximo estiramiento acota todos los vértices del AABB local. También cubre
                // radios de Sphere/Capsule que PhysX escala por el mayor eje, no como elipsoides.
                float radius = local.extents.magnitude * Mathf.Max(x.magnitude, Mathf.Max(y.magnitude, z.magnitude));
                foreach (var other in UnityEngine.Physics.OverlapSphere(center,
                    radius + 0.01f, ~0, QueryTriggerInteraction.Ignore))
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
