using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Poses de pies del laboratorio y cápsula real de Avatar_Red (D-016, F3-08b).</summary>
    public static class NetSpawnSelection
    {
        public const float AvatarCenterHeight = 1.1f;

        public static Vector3 AvatarPosition(Pose feetPose) => feetPose.position + Vector3.up * AvatarCenterHeight;

        public static bool IsFree(Pose feetPose)
        {
            Vector3 center = AvatarPosition(feetPose);
            return !UnityEngine.Physics.CheckCapsule(center - Vector3.up * 0.5f, center + Vector3.up * 0.5f,
                0.5f, ~0, QueryTriggerInteraction.Ignore);
        }

        public static bool IsFreeForPlayer(Pose feetPose, Transform player)
        {
            UnityEngine.Physics.SyncTransforms(); // incluye al compañero teletransportado en este mismo reinicio
            Vector3 center = AvatarPosition(feetPose);
            foreach (Collider collider in UnityEngine.Physics.OverlapCapsule(center - Vector3.up * 0.5f,
                center + Vector3.up * 0.5f, 0.5f, ~0, QueryTriggerInteraction.Ignore))
                if (player == null || !collider.transform.IsChildOf(player)) return false;
            return true;
        }

        /// <summary>Plaza preferida primero; ninguna pose ocupada se devuelve como respaldo.</summary>
        public static bool TrySelect(IReadOnlyList<Pose> poses, int preferred, Func<Pose, bool> isFree, out Pose selected)
        {
            selected = default;
            if (poses == null || poses.Count == 0 || isFree == null) return false;
            int first = ((preferred % poses.Count) + poses.Count) % poses.Count;
            for (int i = 0; i < poses.Count; ++i)
            {
                Pose candidate = poses[(first + i) % poses.Count];
                if (!isFree(candidate)) continue;
                selected = candidate;
                return true;
            }
            return false;
        }
    }
}
