using System;
using UnityEngine;

namespace Fracture.Contracts
{
    /// <summary>Datos exclusivos de N3. Duraciones cuantizadas al adquirir el escritor.</summary>
    [Serializable]
    public struct NexusSettings
    {
        public float MinimumMass, MaximumBaseGap, MaximumHorizontalSpeed, SealSeconds;
        public Vector3 GrateVolume;
        public float ShutterOpenSeconds, ShutterClosedSeconds, WarningSeconds, TransitionSeconds;
        public float BandMinimum, BandMaximum, MinimumImpactSpeed, StunSeconds;
        public int RequiredImpacts;
        public float ActionPeriod, LiftSeconds, RailSpeed, ScreenWaitSeconds, ScreenRiseSeconds, ScreenHeight;
        public float CounterweightMass, CounterweightSize, MaximumLift;
        public Vector3 CounterweightRest, RailEnd, CounterweightSweepCenter, CounterweightSweepSize;
        public float GravityFactor, MaximumRiseSpeed, AdditionalDamping, ReferenceMass, MinimumRiseScale;
        public float RejectionSeconds;
        public int S2CatalogId;

        public static NexusSettings Initial => new NexusSettings
        {
            MinimumMass = 25, MaximumBaseGap = .1f, MaximumHorizontalSpeed = .5f, SealSeconds = 1,
            GrateVolume = new Vector3(2, 2.5f, 2), ShutterOpenSeconds = 5, ShutterClosedSeconds = 3,
            WarningSeconds = 2, TransitionSeconds = 2, BandMinimum = 2.3f, BandMaximum = 4,
            MinimumImpactSpeed = 3, StunSeconds = 3, RequiredImpacts = 2, ActionPeriod = 15,
            LiftSeconds = 3, RailSpeed = 2, ScreenWaitSeconds = 2, ScreenRiseSeconds = 1, ScreenHeight = 2.5f,
            CounterweightMass = 40, CounterweightSize = 1.2f, MaximumLift = 1,
            CounterweightRest = new Vector3(-1.8f, .6f, 44.5f), RailEnd = new Vector3(1.8f, .6f, 44.5f),
            CounterweightSweepCenter = new Vector3(0, 1.1f, 44.5f), CounterweightSweepSize = new Vector3(4.8f, 2.2f, 1.2f),
            GravityFactor = -.15f, MaximumRiseSpeed = .5f, AdditionalDamping = 2,
            ReferenceMass = 25, MinimumRiseScale = .25f, RejectionSeconds = 2, S2CatalogId = 2
        };

        public bool IsValid => Positive(MinimumMass) && Nonnegative(MaximumBaseGap) && Nonnegative(MaximumHorizontalSpeed)
            && Positive(SealSeconds) && Positive(GrateVolume.x) && Positive(GrateVolume.y) && Positive(GrateVolume.z)
            && Positive(ShutterOpenSeconds) && Positive(ShutterClosedSeconds) && ShutterOpenSeconds >= ShutterClosedSeconds && Positive(WarningSeconds)
            && WarningSeconds <= ShutterOpenSeconds && WarningSeconds <= (ShutterOpenSeconds + ShutterClosedSeconds) / 2 && Positive(TransitionSeconds)
            && Nonnegative(BandMinimum) && Finite(BandMaximum) && BandMaximum > BandMinimum
            && Positive(MinimumImpactSpeed) && Positive(StunSeconds) && RequiredImpacts == 2
            && Positive(ActionPeriod) && ActionPeriod > WarningSeconds + LiftSeconds && Positive(LiftSeconds)
            && Positive(RailSpeed) && RailSpeed <= 2 && Nonnegative(ScreenWaitSeconds) && Positive(ScreenRiseSeconds)
            && Positive(ScreenHeight) && Positive(CounterweightMass) && Positive(CounterweightSize)
            && Positive(MaximumLift) && MaximumLift <= 1 && VectorFinite(CounterweightRest) && VectorFinite(RailEnd)
            && RailEnd.x > CounterweightRest.x && RailEnd.y == CounterweightRest.y && RailEnd.z == CounterweightRest.z
            && ActionPeriod > WarningSeconds + Vector3.Distance(CounterweightRest, RailEnd) / RailSpeed
            && VectorFinite(CounterweightSweepCenter) && Positive(CounterweightSweepSize.x)
            && Positive(CounterweightSweepSize.y) && Positive(CounterweightSweepSize.z)
            && Finite(GravityFactor) && GravityFactor < 0 && Positive(MaximumRiseSpeed)
            && Nonnegative(AdditionalDamping) && Positive(ReferenceMass) && Positive(MinimumRiseScale)
            && MinimumRiseScale <= 1 && Positive(RejectionSeconds) && S2CatalogId > 0;
        public static bool Finite(float n) => !float.IsNaN(n) && !float.IsInfinity(n);
        public static bool VectorFinite(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z);
        private static bool Positive(float n) => Finite(n) && n > 0;
        private static bool Nonnegative(float n) => Finite(n) && n >= 0;
        public static ulong Ticks(float seconds, float delta)
        {
            if (!Finite(seconds) || seconds < 0 || !Positive(delta)) throw new ArgumentOutOfRangeException();
            return checked((ulong)Math.Ceiling((double)seconds / delta));
        }
    }
}
