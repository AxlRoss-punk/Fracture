using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    // Datos compartidos por selección y, desde F1-03/F1-04, reglas de cada habilidad.
    [CreateAssetMenu(menuName = "Fracture/Ability Data")]
    public sealed class AbilityData : ScriptableObject
    {
        [SerializeField] private ManipulationCapabilities _capability = ManipulationCapabilities.Push;
        [SerializeField, Min(0.01f)] private float _range = 10f;
        public ManipulationCapabilities Capability => _capability;
        public float Range => _range;
        public bool IsValid => (_capability == ManipulationCapabilities.Push
            || _capability == ManipulationCapabilities.Gravity)
            && !float.IsNaN(_range) && !float.IsInfinity(_range) && _range > 0f;
    }
}
