using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.AI
{
    /// <summary>Visión horizontal con oclusión física; no conserva referencias ni asigna por consulta.</summary>
    public static class SentinelSensor
    {
        /// <summary>Recibe la base y el frente del Centinela y raíces de objetivos; ignora nulos e inactivos.</summary>
        public static SentinelPerception Sense(Vector3 position, Vector3 forward, Transform[] targets, SentinelData data,
            ISet<Transform> unavailable = null, IReadOnlyDictionary<Transform, CamouflageEffect> camouflage = null,
            Transform exempt = null, float alertRangeMultiplier = 1f)
        {
            var result = new SentinelPerception(-1, default, false);
            if (targets == null) return result;
            Vector3 eye = position + Vector3.up * data.EyeHeight;
            forward.y = 0f;
            forward.Normalize();
            float nearestSquared = float.PositiveInfinity;
            float range = data.DetectionRange * alertRangeMultiplier;
            float rangeSquared = range * range;
            float proximitySquared = data.ProximityRadius * data.ProximityRadius;
            float minimumDot = Mathf.Cos(data.FieldOfViewDegrees * 0.5f * Mathf.Deg2Rad);
            for (int i = 0; i < targets.Length; ++i)
            {
                Transform target = targets[i];
                if (!target || !target.gameObject.activeInHierarchy || (unavailable != null && unavailable.Contains(target))) continue;
                Vector3 targetPosition = target.position;
                Vector3 horizontal = targetPosition - position;
                horizontal.y = 0f;
                float distanceSquared = horizontal.sqrMagnitude;
                // Alcance por objetivo (B7): nunca baja del radio de proximidad ni toca SentinelData.
                var effect = CamouflageEffect.None;
                if (camouflage != null && target != exempt && camouflage.TryGetValue(target, out var found)) effect = found;
                float targetRangeSquared = effect.IsNone ? rangeSquared
                    : Square(SentinelDetectionRules.EffectiveRange(range, data.ProximityRadius, effect.RangeMultiplier));
                if (distanceSquared > targetRangeSquared || distanceSquared >= nearestSquared) continue;
                bool proximity = distanceSquared <= proximitySquared;
                if (!proximity && Vector3.Dot(forward, horizontal.normalized) < minimumDot) continue;
                if (!Clear(eye, targetPosition + Vector3.up * 0.9f, data.OccluderMask)
                    && !Clear(eye, targetPosition + Vector3.up * 1.6f, data.OccluderMask)) continue;
                nearestSquared = distanceSquared;
                result = new SentinelPerception(i, targetPosition, proximity,
                    SentinelDetectionRules.DetectionMultiplier(effect.DetectionMultiplier));
            }
            return result;
        }

        private static float Square(float value) => value * value;

        public static bool Clear(Vector3 origin, Vector3 target, LayerMask mask)
        {
            Vector3 direction = target - origin;
            float distance = direction.magnitude;
            return distance == 0f || !UnityEngine.Physics.Raycast(origin, direction / distance,
                distance, mask, QueryTriggerInteraction.Ignore);
        }
    }
}
