using System;
namespace Fracture.Physics
{
    public sealed class BreakableRules
    {
        private readonly float _threshold;
        public bool Broken { get; private set; }
        public BreakableRules(float threshold)
        { if (!float.IsFinite(threshold) || threshold <= 0) throw new ArgumentException("Umbral de rotura inválido."); _threshold = threshold; }
        public bool TryBreak(bool validBaseShot, float environmentalImpulse)
        {
            if (!CanBreak(validBaseShot, environmentalImpulse)) return false;
            Broken = true; return true;
        }
        public bool CanBreak(bool validBaseShot, float environmentalImpulse)
            => !Broken && (validBaseShot || (float.IsFinite(environmentalImpulse) && environmentalImpulse >= _threshold));
    }
}
