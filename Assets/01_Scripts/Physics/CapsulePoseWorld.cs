using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Physics
{
    [DisallowMultipleComponent]
    public sealed class CapsulePoseWorld : MonoBehaviour, IPlayerPoseWorld
    {
        [SerializeField] private CharacterController _player;
        [SerializeField] private ulong _playerId = 1;
        public CharacterController Player => _player;
        public PlayerId PlayerId => new PlayerId(_playerId);
        public bool IsConfigured => _player && _playerId != 0 && _player.enabled && _player.gameObject.activeInHierarchy
            && _player.height > 0f && _player.radius > 0f;

        public bool IsPoseFree(PlayerId player, in Pose pose)
        {
            if (!IsConfigured || player.Value != _playerId) return false;
            Vector3 scale = _player.transform.lossyScale;
            float radius = _player.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float height = Mathf.Max(_player.height * Mathf.Abs(scale.y), radius * 2f);
            Vector3 center = pose.position + pose.rotation * Vector3.Scale(_player.center, scale);
            Vector3 halfSegment = pose.rotation * Vector3.up * (height * 0.5f - radius);
            // Solo tolerancia de contacto (máximo 1 mm), no descontar toda la piel:
            // hacerlo admitiría cajas o jugadores parcialmente dentro de la cápsula.
            float contactTolerance = Mathf.Min(0.001f, Mathf.Max(0f, _player.skinWidth));
            float queryRadius = Mathf.Max(radius - contactTolerance, radius * 0.5f);
            Collider[] overlaps = UnityEngine.Physics.OverlapCapsule(center - halfSegment, center + halfSegment,
                queryRadius, ~0, QueryTriggerInteraction.Ignore);
            foreach (Collider collider in overlaps)
            {
                if (collider.transform == _player.transform || collider.transform.IsChildOf(_player.transform)) continue;
                if (UnityEngine.Physics.GetIgnoreLayerCollision(_player.gameObject.layer, collider.gameObject.layer)) continue;
                return false;
            }
            return true;
        }
    }
}
