using Fracture.Contracts;

namespace Fracture.Physics
{
    /// <summary>Elegibilidad del primer impacto, compartida por carga y resaltado. Sin consultas Unity.
    /// El cupo, signo y estado de adhesión se resuelven al actuar; no cambian qué cuerpo se apunta.</summary>
    public static class MagnetismTargetRules
    {
        public static MagneticReason Evaluate(float distance, float range, bool hasMagneticBody,
            bool registeredAndAvailable)
        {
            if (float.IsNaN(distance) || float.IsInfinity(distance) || distance < 0f
                || float.IsNaN(range) || float.IsInfinity(range) || range <= 0f)
                return MagneticReason.Invalid;
            if (distance > range) return MagneticReason.OutOfRange;
            // Incluye al Centinela solo si el adaptador lo registró y admite adhesión.
            if (registeredAndAvailable) return MagneticReason.Accepted;
            return hasMagneticBody ? MagneticReason.NotMetal : MagneticReason.Blocked;
        }
    }
}
