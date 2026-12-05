using System;
using UnityEngine;

namespace Fracture.AI
{
    /// <summary>D-060: unión de AABB mundiales estáticas; consulta compartida sin PhysX ni objetos de escena.</summary>
    public sealed class BeamSafeZoneRules
    {
        public static readonly BeamSafeZoneRules Empty = new BeamSafeZoneRules(Array.Empty<Bounds>());
        private readonly Bounds[] _bounds;

        public BeamSafeZoneRules(Bounds[] bounds)
        {
            if (bounds == null) throw new ArgumentNullException(nameof(bounds));
            _bounds = (Bounds[])bounds.Clone();
            foreach (var box in _bounds)
                if (!Finite(box.min) || !Finite(box.max) || box.size.x <= 0 || box.size.y <= 0 || box.size.z <= 0)
                    throw new ArgumentException("Zona segura del rayo requiere límites finitos y tamaño positivo.");
        }

        /// <summary>Incluye las caras. Solo el centro del jugador determina su protección.</summary>
        public bool Contains(Vector3 center)
        {
            if (!Finite(center)) return false;
            foreach (var box in _bounds)
            {
                var min = box.min; var max = box.max;
                if (center.x >= min.x && center.x <= max.x && center.y >= min.y && center.y <= max.y
                    && center.z >= min.z && center.z <= max.z) return true;
            }
            return false;
        }

        private static bool Finite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
    }
}
