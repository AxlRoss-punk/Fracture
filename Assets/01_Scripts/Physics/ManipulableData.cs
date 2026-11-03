using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Physics
{
    public enum CeilingPolicy { CancelGravity, KeepEffect }

    // Configuración compartida; poses, efectos y temporizadores pertenecen a la sesión.
    [CreateAssetMenu(menuName = "Fracture/Manipulable Data")]
    public sealed class ManipulableData : ScriptableObject
    {
        [SerializeField] private ManipulationCapabilities _capabilities =
            ManipulationCapabilities.Push | ManipulationCapabilities.Gravity;
        [SerializeField, Min(0f)] private float _recoveryDelay = 1f;
        [SerializeField] private CeilingPolicy _ceilingPolicy = CeilingPolicy.CancelGravity;
        public ManipulationCapabilities Capabilities => _capabilities;
        public float RecoveryDelay => _recoveryDelay;
        public CeilingPolicy Ceiling => _ceilingPolicy;
        public bool IsValid => !float.IsNaN(_recoveryDelay) && !float.IsInfinity(_recoveryDelay)
            && _recoveryDelay >= 0f
            && (_capabilities & ~(ManipulationCapabilities.Push | ManipulationCapabilities.Gravity)) == 0
            && (_ceilingPolicy == CeilingPolicy.CancelGravity || _ceilingPolicy == CeilingPolicy.KeepEffect);
    }
}
