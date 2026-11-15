using UnityEngine;

namespace Fracture.AI
{
    /// <summary>Giro de navegación cuando otro sistema presenta el Transform entre pasos.</summary>
    public static class SentinelNavigationRotation
    {
        // Usa los parámetros del NavMeshAgent existente, sin otra velocidad ni balance de IA.
        public static Quaternion Advance(Quaternion simulated, Vector3 desiredVelocity,
            float angularSpeed, float deltaTime)
        {
            desiredVelocity.y = 0f;
            if (desiredVelocity.sqrMagnitude < 0.000001f || angularSpeed <= 0f || deltaTime <= 0f)
                return simulated;
            return Quaternion.RotateTowards(simulated, Quaternion.LookRotation(desiredVelocity),
                angularSpeed * deltaTime);
        }
    }
}
