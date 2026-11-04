using Fracture.Contracts;
using UnityEngine;

namespace Fracture.AI
{
    public static class SentinelCatchRules
    {
        /// <summary>Altura estrictamente menor al máximo; distancia horizontal inclusiva, entre centros.</summary>
        public static bool CanCatch(SentinelState state, int chasedTarget, int target, bool available,
            Vector3 sentinelCenter, Vector3 playerCenter, float distance, float height, bool lineOfSight)
        {
            if (state != SentinelState.Chase || target < 0 || chasedTarget != target || !available || !lineOfSight)
                return false;
            Vector3 delta = playerCenter - sentinelCenter;
            return delta.x * delta.x + delta.z * delta.z <= distance * distance && Mathf.Abs(delta.y) < height;
        }
    }
}
