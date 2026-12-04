using UnityEngine;

namespace Fracture.Gameplay
{
    /// <summary>Escondite B7: caja trigger con límites inclusivos. No vuelve al jugador «no disponible» para la IA.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
    public sealed class CamouflageVolume : MonoBehaviour
    {
        [SerializeField] private BoxCollider _box;
        public BoxCollider Box => _box ? _box : (_box = GetComponent<BoxCollider>());
        public bool IsValid => Box && Box.isTrigger && Box.size.x > 0 && Box.size.y > 0 && Box.size.z > 0;

        /// <summary>Punto de pies del jugador; los bordes cuentan como dentro.</summary>
        public bool Contains(Vector3 point)
        {
            var box = Box;
            if (!box || !isActiveAndEnabled) return false;
            Vector3 local = box.transform.InverseTransformPoint(point) - box.center;
            Vector3 half = box.size * .5f;
            const float eps = 1e-4f;
            return Mathf.Abs(local.x) <= half.x + eps && Mathf.Abs(local.y) <= half.y + eps && Mathf.Abs(local.z) <= half.z + eps;
        }

        public static bool AnyContains(CamouflageVolume[] volumes, Vector3 point)
        {
            if (volumes == null) return false;
            foreach (var v in volumes) if (v && v.Contains(point)) return true;
            return false;
        }
    }
}
