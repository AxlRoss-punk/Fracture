using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Physics
{
    /// <summary>Transform = punto de unión del centro de la caja; imán visible desplazado detrás.</summary>
    [DisallowMultipleComponent]
    public sealed class MagnetismAnchor : MonoBehaviour, IMagneticStateSource
    {
        [SerializeField] private MagneticPolarity _polarity = MagneticPolarity.Positive;
        public MagneticPolarity Polarity => _polarity;
        public bool IsAttached => false;
        // El signo del anclaje es configuración inmutable durante una sesión.
        public event System.Action<MagneticPolarity, bool> StateChanged { add { } remove { } }
    }
}
