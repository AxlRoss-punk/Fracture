using UnityEngine;

namespace Fracture.Physics
{
    /// <summary>Dirección del impulso de D-023; no modifica el rayo de selección.</summary>
    public static class PushRules
    {
        private const float MinHorizontalMagnitude = 0.1f;

        public static Vector3 ImpulseDirection(Vector3 aim)
        {
            if (!Finite(aim.x) || !Finite(aim.y) || !Finite(aim.z))
                return Vector3.zero;
            // Escalar primero evita desbordamiento o pérdida de direcciones finitas muy pequeñas.
            float scale = Mathf.Max(Mathf.Abs(aim.x), Mathf.Max(Mathf.Abs(aim.y), Mathf.Abs(aim.z)));
            if (scale == 0f)
                return Vector3.zero;
            Vector3 direction = (aim / scale).normalized;
            if (direction.y >= 0f)
                return direction;
            Vector3 horizontal = new Vector3(direction.x, 0f, direction.z);
            // Casi vertical: conservar el apuntado en vez de inventar un rumbo horizontal.
            return horizontal.sqrMagnitude < MinHorizontalMagnitude * MinHorizontalMagnitude
                ? direction : horizontal.normalized;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
