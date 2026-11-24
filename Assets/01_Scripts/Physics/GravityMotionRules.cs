using UnityEngine;

namespace Fracture.Physics
{
    /// <summary>La misma integración por masa para piezas y para el contrapeso exclusivo de NEXUS.</summary>
    public static class GravityMotionRules
    {
        public static float RiseScale(float referenceMass, float mass, float minimum)
            => Mathf.Clamp(referenceMass / mass, minimum, 1f);
        public static Vector3 LimitRise(Vector3 velocity, float maximum)
        { velocity.y = Mathf.Min(velocity.y, maximum); return velocity; }
        public static Vector3 Advance(Vector3 velocity, Vector3 gravity, float factor, float maximum, float delta)
            => LimitRise(velocity + gravity * (factor * delta), maximum);
    }
}
