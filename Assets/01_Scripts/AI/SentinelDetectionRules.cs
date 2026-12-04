using System;

namespace Fracture.AI
{
    /// <summary>Reglas B7 del sensor por objetivo; puras y sin estado.</summary>
    public static class SentinelDetectionRules
    {
        /// <summary>Alcance reducido por camuflaje; nunca baja del radio de proximidad ni sube del alcance base.</summary>
        public static float EffectiveRange(float range, float proximityRadius, float multiplier)
        {
            if (!float.IsFinite(multiplier) || multiplier >= 1f) return range;
            return Math.Min(range, Math.Max(proximityRadius, range * Math.Max(0f, multiplier)));
        }

        /// <summary>El camuflaje solo alarga la detección; un valor inválido o menor que 1 no la acorta.</summary>
        public static float DetectionMultiplier(float multiplier)
            => float.IsFinite(multiplier) && multiplier > 1f ? multiplier : 1f;
    }
}
