using UnityEngine;

namespace Fracture.AI
{
    /// <summary>Umbrales inclusivos de un impacto ambiental, sin vida ni acumulación de golpes.</summary>
    public static class SentinelImpactRules
    {
        public static bool IsNeutralizingImpact(float impactorMass, float normalRelativeSpeed, SentinelData data)
            => data && data.IsValid && Finite(impactorMass) && Finite(normalRelativeSpeed)
                && impactorMass >= data.ImpactMinMass && normalRelativeSpeed >= data.ImpactMinSpeed
                && (double)impactorMass * normalRelativeSpeed >= data.ImpactMinMomentum;

        /// <summary>
        /// Velocidad normal que aporta el cuerpo que golpea, sin la del propio Centinela.
        /// La normal se orienta del impactor al Centinela, así que el signo de su velocidad previa
        /// distingue choque frontal (resta) de alcance por detrás (suma); cinemático equivale a cero.
        /// </summary>
        public static float ImpactorNormalSpeed(Vector3 relativeVelocity, Vector3 contactNormal,
            Vector3 impactorToSentinel, Vector3 sentinelVelocityBeforeContact)
        {
            Vector3 normal = contactNormal.normalized;
            if (normal == Vector3.zero)
                return 0f;
            if (Vector3.Dot(normal, impactorToSentinel) < 0f)
                normal = -normal;
            float closing = Mathf.Abs(Vector3.Dot(relativeVelocity, normal));
            float speed = closing + Vector3.Dot(sentinelVelocityBeforeContact, normal);
            return Finite(speed) ? Mathf.Max(0f, speed) : 0f;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
