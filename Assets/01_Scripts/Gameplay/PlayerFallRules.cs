using System.Collections.Generic;
using UnityEngine;

namespace Fracture.Gameplay
{
    public static class PlayerFallRules
    {
        /// <summary>Centro de cápsula. Los límites verticales del volumen no impiden saltar.</summary>
        public static bool HasFallen(Vector3 center, Bounds playable, IReadOnlyList<Bounds> pits, float minimumHeight)
        {
            if (center.y < minimumHeight || center.x < playable.min.x || center.x > playable.max.x
                || center.z < playable.min.z || center.z > playable.max.z) return true;
            if (pits != null)
                for (int i = 0; i < pits.Count; ++i)
                {
                    // Bounds.Contains usa código nativo; mantener esta regla ejecutable sin Unity.
                    Vector3 min = pits[i].min, max = pits[i].max;
                    if (center.x >= min.x && center.x <= max.x && center.y >= min.y && center.y <= max.y
                        && center.z >= min.z && center.z <= max.z) return true;
                }
            return false;
        }
    }
}
