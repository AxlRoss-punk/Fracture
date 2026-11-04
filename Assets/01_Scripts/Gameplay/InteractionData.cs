using UnityEngine;

namespace Fracture.Gameplay
{
    [CreateAssetMenu(menuName = "Fracture/Interaction Data")]
    public sealed class InteractionData : ScriptableObject
    {
        [SerializeField, Min(0.01f)] private float _range = 2.5f;
        public float Range => _range;
        public bool IsValid => !float.IsNaN(_range) && !float.IsInfinity(_range) && _range > 0f;
    }
}
