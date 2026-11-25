using UnityEngine;
using Fracture.Contracts;
using Fracture.Physics;

namespace Fracture.AI
{
    /// <summary>Umbrales inclusivos de un impacto ambiental, sin vida ni acumulación de golpes.</summary>
    public static class SentinelImpactRules
    {
        /// <summary>Una caja dinámica puede aportar impacto; disparar otro actor contra él no es una solución ambiental.</summary>
        public static bool IsEnvironmentalImpactor(ManipulableBody impactor)
            => impactor && impactor.isActiveAndEnabled && impactor.TryGetComponent(out Rigidbody body)
                && !body.isKinematic && impactor.GetComponent<IManipulationHost>() == null;

        public static bool IsNeutralizingImpact(float impactorMass, float normalRelativeSpeed, SentinelData data)
            => data && data.IsValid && Finite(impactorMass) && Finite(normalRelativeSpeed)
                && impactorMass >= data.ImpactMinMass && normalRelativeSpeed >= data.ImpactMinSpeed
                && (double)impactorMass * normalRelativeSpeed >= data.ImpactMinMomentum;

        /// <summary>
        /// Velocidad normal que aporta el cuerpo que golpea, sin la del propio Centinela.
        /// <paramref name="relativeVelocity"/> es la de Unity (`Collision.relativeVelocity`): impactor menos Centinela.
        /// La normal se orienta del impactor al Centinela: un cierre no positivo es separación y nunca impacto;
        /// la velocidad previa del Centinela distingue choque frontal (resta) de alcance por detrás (suma).
        /// </summary>
        public static float ImpactorNormalSpeed(Vector3 relativeVelocity, Vector3 contactNormal,
            Vector3 impactorToSentinel, Vector3 sentinelVelocityBeforeContact)
        {
            Vector3 normal = contactNormal.normalized;
            if (normal == Vector3.zero)
                return 0f;
            if (Vector3.Dot(normal, impactorToSentinel) < 0f)
                normal = -normal;
            float closing = Vector3.Dot(relativeVelocity, normal);
            if (!Finite(closing) || closing <= 0f)
                return 0f;
            float speed = closing + Vector3.Dot(sentinelVelocityBeforeContact, normal);
            return Finite(speed) ? Mathf.Max(0f, speed) : 0f;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
