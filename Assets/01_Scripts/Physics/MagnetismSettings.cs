using System;

namespace Fracture.Physics
{
    /// <summary>Valores copiados del asset; las reglas nunca conservan UnityEngine.Object.</summary>
    public readonly struct MagnetismSettings
    {
        public readonly float Range, Radius, PairForce, MaxForce, MaxSpeed, CaptureRadius, CaptureSpeed;
        public readonly int ChargesPerSign;

        public MagnetismSettings(float range, float radius, float pairForce, float maxForce,
            float maxSpeed, int chargesPerSign, float captureRadius, float captureSpeed)
        {
            if (!Positive(range) || !Positive(radius) || !Positive(pairForce) || !Positive(maxForce)
                || !Positive(maxSpeed) || chargesPerSign < 1 || !Positive(captureRadius)
                || captureRadius >= radius || !Positive(captureSpeed))
                throw new ArgumentException("Balance magnético inválido.");
            Range = range; Radius = radius; PairForce = pairForce; MaxForce = maxForce;
            MaxSpeed = maxSpeed; ChargesPerSign = chargesPerSign;
            CaptureRadius = captureRadius; CaptureSpeed = captureSpeed;
        }

        private static bool Positive(float value) => value > 0f && !float.IsInfinity(value);
    }
}
