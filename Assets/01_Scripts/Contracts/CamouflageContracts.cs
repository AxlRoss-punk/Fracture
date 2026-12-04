using System;

namespace Fracture.Contracts
{
    /// <summary>Balance B7 (ESPECIFICACION §10). Inmutable; firma propia para el perfil.</summary>
    public readonly struct CamouflageSettings
    {
        public readonly float EnterSeconds, MaxSpeed, RangeMultiplier, DetectionMultiplier, FireLockSeconds;
        public CamouflageSettings(float enterSeconds, float maxSpeed, float rangeMultiplier, float detectionMultiplier,
            float fireLockSeconds)
        {
            if (!float.IsFinite(enterSeconds) || enterSeconds <= 0 || !float.IsFinite(maxSpeed) || maxSpeed <= 0
                || !float.IsFinite(rangeMultiplier) || rangeMultiplier <= 0 || rangeMultiplier > 1
                || !float.IsFinite(detectionMultiplier) || detectionMultiplier < 1
                || !float.IsFinite(fireLockSeconds) || fireLockSeconds < 0)
                throw new ArgumentException("Balance de camuflaje inválido.");
            EnterSeconds = enterSeconds; MaxSpeed = maxSpeed; RangeMultiplier = rangeMultiplier;
            DetectionMultiplier = detectionMultiplier; FireLockSeconds = fireLockSeconds;
        }
        public CamouflageEffect Effect => new CamouflageEffect(RangeMultiplier, DetectionMultiplier);
        public ulong CombineSignature(ulong hash)
        {
            hash = GrenadeSignature.Add(hash, 587001); // versión de las reglas B7
            foreach (float v in new[] { EnterSeconds, MaxSpeed, RangeMultiplier, DetectionMultiplier, FireLockSeconds })
                hash = GrenadeSignature.Add(hash, BitConverter.ToUInt32(BitConverter.GetBytes(v), 0));
            return hash == 0 ? 1 : hash;
        }
    }

    /// <summary>Efecto por objetivo sobre un sensor: nunca modifica SentinelData.</summary>
    public readonly struct CamouflageEffect : IEquatable<CamouflageEffect>
    {
        public static CamouflageEffect None => new CamouflageEffect(1f, 1f);
        public readonly float RangeMultiplier, DetectionMultiplier;
        public CamouflageEffect(float rangeMultiplier, float detectionMultiplier)
        { RangeMultiplier = rangeMultiplier; DetectionMultiplier = detectionMultiplier; }
        public bool IsNone => RangeMultiplier >= 1f && DetectionMultiplier <= 1f;
        public bool Equals(CamouflageEffect other)
            => RangeMultiplier.Equals(other.RangeMultiplier) && DetectionMultiplier.Equals(other.DetectionMultiplier);
        public override bool Equals(object obj) => obj is CamouflageEffect other && Equals(other);
        public override int GetHashCode() => RangeMultiplier.GetHashCode() * 397 ^ DetectionMultiplier.GetHashCode();
    }

    public enum CamouflageStatus : byte { Outside = 0, Exposed = 1, Camouflaged = 2 }

    /// <summary>Muestra de la autoridad por jugador y paso: poses y movimiento reales.</summary>
    public readonly struct CamouflageSample
    {
        public readonly bool InVolume, Sprinting, Fired;
        public readonly float HorizontalSpeed;
        public CamouflageSample(bool inVolume, float horizontalSpeed, bool sprinting, bool fired)
        { InVolume = inVolume; HorizontalSpeed = horizontalSpeed; Sprinting = sprinting; Fired = fired; }
    }
}
