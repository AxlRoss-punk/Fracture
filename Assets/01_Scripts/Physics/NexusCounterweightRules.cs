using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Physics
{
    public static class NexusCounterweightRules
    {
        /// <summary>Comparte gravedad por masa y limita el próximo barrido al metro aprobado.</summary>
        public static Vector3 LiftVelocity(NexusSettings data, Vector3 position, Vector3 velocity, Vector3 gravity, float delta)
        {
            float scale = GravityMotionRules.RiseScale(data.ReferenceMass, data.CounterweightMass, data.MinimumRiseScale);
            Vector3 result = GravityMotionRules.Advance(velocity, gravity, data.GravityFactor * scale, data.MaximumRiseSpeed * scale, delta);
            result.y = Mathf.Min(result.y, Mathf.Max(0, (data.CounterweightRest.y + data.MaximumLift - position.y) / delta));
            return result;
        }
    }
}
