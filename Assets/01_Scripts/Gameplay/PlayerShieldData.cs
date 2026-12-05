using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    [CreateAssetMenu(menuName = "Fracture/Gameplay/Player Shield Data")]
    public sealed class PlayerShieldData : ScriptableObject
    {
        [SerializeField, Min(1)] private int _charges = 3;
        [SerializeField, Range(1, 180)] private float _arcDegrees = 100;
        public PlayerShieldSettings Capture() => new PlayerShieldSettings(_charges, _arcDegrees);
    }
}
