using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Physics
{
    public static class NexusImpactKinematics
    {
        /// <summary>Velocidad relativa normal del callback actual; separación y roce nunca suman.</summary>
        public static float Approach(Vector3 relativeVelocity, Vector3 contactNormal, Vector3 towardCore)
        {
            if (!NexusSettings.VectorFinite(relativeVelocity) || !NexusSettings.VectorFinite(contactNormal)
                || !NexusSettings.VectorFinite(towardCore)) return 0;
            Vector3 normal = contactNormal.normalized;
            if (Vector3.Dot(normal, towardCore) < 0) normal = -normal;
            float speed = Vector3.Dot(relativeVelocity, normal);
            return NexusSettings.Finite(speed) ? Mathf.Max(0, speed) : 0;
        }
    }
}
