using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    [CreateAssetMenu(menuName = "Fracture/Abilities/Base Shot Data")]
    public sealed class BaseShotData : ScriptableObject
    {
        [SerializeField] private float _range = 12f, _interval = .4f, _impulse = 3f, _maxMass = 15f, _maxSpeed = 1.5f;
        public BaseShotSettings Capture() => new BaseShotSettings(_range, _interval, _impulse, _maxMass, _maxSpeed);
    }
}
