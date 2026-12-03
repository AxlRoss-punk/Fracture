using System;
using UnityEngine;

namespace Fracture.Missions
{
    /// <summary>Solapamiento de las cápsulas verticales de Fusion; posiciones de pies, sin consultas físicas.</summary>
    public static class CampaignPoseRules
    {
        public static bool Overlap(Vector3 a, Vector3 b)
        {
            double dx = a.x - b.x, dz = a.z - b.z;
            double dy = Math.Max(0, Math.Abs((double)a.y - b.y) - 1);
            return dx * dx + dy * dy + dz * dz < 1.002001; // radio total 1,001 m; segmentos de 1 m.
        }
    }
}
