using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    [CreateAssetMenu(menuName = "Fracture/Gameplay/Player Hazard Data")]
    public sealed class PlayerHazardData : ScriptableObject
    {
        [SerializeField] private bool _lethal;
        [SerializeField, Min(0.01f)] private float _damage = 25;
        [SerializeField, Min(0.01f)] private float _interval = 1;
        public PlayerDamageCause Cause => _lethal ? PlayerDamageCause.Void : PlayerDamageCause.Contact;
        public float Damage => _damage;
        public float Interval => _interval;
        public void Validate()
        {
            if (!float.IsFinite(_damage) || _damage <= 0 || !float.IsFinite(_interval) || _interval <= 0)
                throw new ArgumentException("Peligro sin balance explícito válido.");
        }
        public ulong CombineSignature(ulong hash)
        {
            Validate();
            return PlayerHealthSettings.CombineHazardSignature(hash, Cause, _damage, _interval);
        }
    }
}
