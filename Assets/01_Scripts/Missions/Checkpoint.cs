using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Missions
{
    [DisallowMultipleComponent]
    public sealed class Checkpoint : MonoBehaviour
    {
        [SerializeField] private CheckpointId _id;
        [SerializeField] private bool _isInitial;
        [SerializeField] private BoxCollider _volume;
        [SerializeField] private Transform[] _poses = new Transform[0];
        public CheckpointId Id => _id;
        public bool IsInitial => _isInitial || !_volume;
        public bool IsConfigured
        {
            get
            {
                if (!enabled || !gameObject.activeInHierarchy || !Id.IsValid || _poses == null || _poses.Length == 0
                    || (_volume && (!_volume.enabled || !_volume.isTrigger || !_volume.gameObject.activeInHierarchy))) return false;
                foreach (Transform pose in _poses) if (!pose) return false;
                return true;
            }
        }

        public bool Contains(Vector3 center) => _volume && _volume.enabled && _volume.gameObject.activeInHierarchy
            && Contains(_volume, center);

        public CheckpointSpawnSet CapturePoses()
        {
            var poses = new Pose[_poses.Length];
            for (int i = 0; i < poses.Length; ++i)
                poses[i] = new Pose(_poses[i].position, Quaternion.Euler(0f, _poses[i].eulerAngles.y, 0f));
            return new CheckpointSpawnSet(Id, poses);
        }

        // Prueba geométrica por paso: también funciona sin callbacks y con cajas rotadas.
        public static bool Contains(BoxCollider volume, Vector3 point)
        {
            Vector3 local = volume.transform.InverseTransformPoint(point) - volume.center;
            Vector3 half = volume.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }
    }
}
