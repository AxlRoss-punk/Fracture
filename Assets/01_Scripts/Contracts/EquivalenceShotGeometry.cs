using System.Collections.Generic;
using UnityEngine;

namespace Fracture.QA
{
    /// <summary>Geometría de observación QA. También funciona con cajas proxy sin detección física.
    /// No habilita colliders ni concede permisos de habilidad; el host conserva su raycast normal.</summary>
    public static class EquivalenceShotGeometry
    {
        public static Bounds BoxBounds(BoxCollider box)
        {
            Vector3 half = box.size * .5f;
            Vector3 x = box.transform.TransformVector(Vector3.right * half.x);
            Vector3 y = box.transform.TransformVector(Vector3.up * half.y);
            Vector3 z = box.transform.TransformVector(Vector3.forward * half.z);
            Vector3 extents = Abs(x) + Abs(y) + Abs(z);
            return new Bounds(box.transform.TransformPoint(box.center), extents * 2);
        }

        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        public static Bounds ObservedBounds(Collider collider)
        {
            if (collider is BoxCollider box) return BoxBounds(box);
            if (collider is CapsuleCollider capsule)
            {
                Vector3 scale = Abs(capsule.transform.lossyScale);
                int axis = capsule.direction;
                float radius = capsule.radius * Mathf.Max(scale[(axis + 1) % 3], scale[(axis + 2) % 3]);
                Vector3 direction = axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward;
                Vector3 extents = Abs(capsule.transform.TransformDirection(direction))
                    * Mathf.Max(0, capsule.height * scale[axis] * .5f - radius) + Vector3.one * radius;
                return new Bounds(capsule.transform.TransformPoint(capsule.center), extents * 2);
            }
            return collider.bounds;
        }

        // Convertir la distancia local a metros del mundo; la escala puede ser no uniforme.
        public static bool RayBox(Ray ray, BoxCollider box, out float distance)
        {
            Vector3 direction = box.transform.InverseTransformVector(ray.direction);
            float scale = direction.magnitude;
            distance = 0;
            if (scale <= 0) return false;
            var local = new Ray(box.transform.InverseTransformPoint(ray.origin), direction / scale);
            if (!new Bounds(box.center, box.size).IntersectRay(local, out float localDistance)) return false;
            distance = localDistance / scale;
            return true;
        }

        public static bool Visible(Vector3 eye, float range, BoxCollider target, IEnumerable<BoxCollider> boxes, Vector3? aimPoint = null)
            => Visible(eye, range, target, boxes, out _, aimPoint);

        public static bool Visible(Vector3 eye, float range, BoxCollider target, IEnumerable<BoxCollider> boxes,
            out Collider blocker, Vector3? aimPoint = null)
        {
            blocker = null;
            if (!target || !target.enabled || !target.gameObject.activeInHierarchy || !float.IsFinite(range) || range <= 0) return false;
            var ray = new Ray(eye, (aimPoint ?? BoxBounds(target).center) - eye);
            // Ray normaliza en el constructor; usar explícitamente una dirección unitaria.
            ray.direction = ray.direction.normalized;
            if (!RayBox(ray, target, out float distance) || distance > range) return false;
            foreach (var box in boxes)
                if (box && box != target && box.enabled && box.gameObject.activeInHierarchy
                    && RayBox(ray, box, out float other) && other <= distance) { blocker = box; return false; }
            foreach (var hit in UnityEngine.Physics.RaycastAll(ray, distance, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider != target && hit.collider.attachedRigidbody != target.attachedRigidbody)
                { blocker = hit.collider; return false; }
            return true;
        }

        /// <summary>AABB barrida completa hasta la intercepción. Los soportes bajo la caja no son
        /// obstáculos frontales. Bounds de obstáculos rotados es conservador: nunca los salta.</summary>
        public static bool ClearSweep(Bounds box, Vector3 end, IEnumerable<Bounds> obstacles)
            => ClearSweep(box, end, obstacles, out _);

        public static bool ClearSweep(Bounds box, Vector3 end, IEnumerable<Bounds> obstacles, out int blockedIndex)
        {
            blockedIndex = -1;
            int index = -1;
            Vector3 delta = end - box.center;
            float distance = delta.magnitude;
            foreach (var obstacle in obstacles)
            {
                ++index;
                if (obstacle.max.y <= box.min.y) continue;
                // El proxy cuantiza el giro: su AABB puede penetrar milímetros en el suelo.
                // Reconocer el soporte que contiene toda la base inicial; no ignorar escalones delante.
                if (obstacle.max.y <= box.center.y && obstacle.min.x <= box.min.x && obstacle.max.x >= box.max.x
                    && obstacle.min.z <= box.min.z && obstacle.max.z >= box.max.z) continue;
                var expanded = new Bounds(obstacle.center, obstacle.size + box.size);
                if (expanded.Contains(box.center)) { blockedIndex = index; return false; }
                if (distance > 0 && expanded.IntersectRay(new Ray(box.center, delta.normalized), out float hit)
                    && hit <= distance) { blockedIndex = index; return false; }
            }
            return true;
        }
    }
}
