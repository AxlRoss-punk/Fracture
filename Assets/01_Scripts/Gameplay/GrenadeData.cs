using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    [CreateAssetMenu(menuName = "Fracture/Gameplay/Grenade Data")]
    public sealed class GrenadeData : ScriptableObject
    {
        [SerializeField] private float _speed = 8, _lift = 2, _fuse = 1, _radius = 4;
        [SerializeField] private float _projectileRadius = .12f, _exitDistance = .6f;
        [SerializeField] private float _impulse = 60, _maxSpeed = 6, _pushMass = 80, _gravityMass = 100, _gravitySeconds = 2.5f;
        [SerializeField] private int _bodyLimit = 4;
        [SerializeField] private float _gravityFactor = -1, _riseSpeed = 3, _damping = 1, _referenceMass = 25, _minRiseScale = .25f;
        public GrenadeSettings Capture() => new GrenadeSettings(_speed, _lift, _fuse, _radius, _projectileRadius,
            _exitDistance, _impulse, _maxSpeed, _pushMass, _gravityMass, _gravitySeconds, _bodyLimit,
            _gravityFactor, _riseSpeed, _damping, _referenceMass, _minRiseScale);
        public ulong CombineSignature(ulong previous) => Capture().CombineSignature(previous);
    }
}
