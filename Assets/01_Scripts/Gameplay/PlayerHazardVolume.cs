using System;
using UnityEngine;

namespace Fracture.Gameplay
{
    /// <summary>Volumen explícito muestreado por autoridad; no recibe callbacks de daño ni afecta enemigos.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
    public sealed class PlayerHazardVolume : MonoBehaviour
    {
        [SerializeField] private ulong _id;
        [SerializeField] private PlayerHazardData _data;
        [SerializeField] private BoxCollider _volume;
        public ulong Id => _id;
        public PlayerHazardData Data => _data;
        public void Validate()
        {
            if (_id == 0 || !_data || !_volume || !_volume.enabled || !_volume.isTrigger
                || !isActiveAndEnabled || _volume.gameObject != gameObject)
                throw new ArgumentException("Peligro incompleto: ID, datos y BoxCollider trigger propio activos.");
            _data.Validate();
        }
        public bool Contains(Vector3 point)
        {
            if (!_volume || !_volume.enabled || !isActiveAndEnabled) return false;
            Vector3 p = _volume.transform.InverseTransformPoint(point) - _volume.center;
            Vector3 half = _volume.size * .5f;
            return Mathf.Abs(p.x) <= half.x && Mathf.Abs(p.y) <= half.y && Mathf.Abs(p.z) <= half.z;
        }
        public void Sample(PlayerHealthRules health, Vector3 center, double now, bool grace)
        { if (Contains(center)) health.Damage(_id, _data.Cause, _data.Damage, _data.Interval, now, grace); }
    }
}
