using System;
using UnityEngine;

namespace Fracture.Contracts
{
    /// <summary>Rayo local y alcance en metros; no es una validación de autoridad.</summary>
    public readonly struct TargetQuery
    {
        public Vector3 Origin { get; }
        public Vector3 Direction { get; }
        public float Range { get; }
        public ManipulationCapabilities RequiredCapabilities { get; }

        public TargetQuery(Vector3 origin, Vector3 direction, float range,
            ManipulationCapabilities requiredCapabilities)
        {
            if (!Finite(origin.x) || !Finite(origin.y) || !Finite(origin.z)
                || !Finite(direction.x) || !Finite(direction.y) || !Finite(direction.z)
                || !Finite(direction.sqrMagnitude) || direction.sqrMagnitude < 0.000001f
                || !Finite(range) || range <= 0f)
                throw new ArgumentException("La consulta requiere rayo finito y alcance positivo.");
            Origin = origin;
            Direction = direction.normalized;
            Range = range;
            RequiredCapabilities = requiredCapabilities;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
