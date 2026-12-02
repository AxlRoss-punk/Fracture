using System;
using UnityEngine;

namespace Fracture.Gameplay
{
    /// <summary>Parámetros de presentación; metros, grados y segundos. No cambian el movimiento real.</summary>
    [Serializable]
    public sealed class DeviceViewSettings
    {
        [Header("Balanceo (velocidad en m/s)")]
        [Min(.01f)] public float WalkSpeed = 4.5f;
        [Min(.01f)] public float RunSpeed = 7f;
        [Min(0f)] public float VelocityResponse = 12f;
        [Min(0f)] public float WalkFrequency = 1.6f;
        [Min(0f)] public float RunFrequency = 2.2f;
        public Vector3 WalkPosition = new Vector3(.006f, .004f, .002f);
        public Vector3 RunPosition = new Vector3(.01f, .007f, .003f);
        public Vector3 WalkRotation = new Vector3(.4f, .3f, .6f);
        public Vector3 RunRotation = new Vector3(.7f, .5f, 1f);
        [Header("Respiración en reposo")]
        [Min(0f)] public float BreathFrequency = .45f;
        public Vector3 BreathPosition = new Vector3(.001f, .002f, 0f);
        public Vector3 BreathRotation = new Vector3(.15f, 0f, .1f);
        [Header("Uso confirmado")]
        [Min(.01f)] public float PulseSeconds = .22f;
        public Vector3 PulsePosition = new Vector3(0f, .003f, -.025f);
        public Vector3 PulseRotation = new Vector3(-2f, 0f, .4f);
        [Header("Derribo")]
        [Min(.01f)] public float LowerSeconds = .2f;
        public Vector3 DownedPosition = new Vector3(0f, -.18f, -.05f);
        public Vector3 DownedRotation = new Vector3(20f, 0f, -8f);
        [Header("Encaje de pieza")]
        [Min(.01f)] public float SnapSeconds = .22f;
        public Vector3 SnapOffset = new Vector3(0f, -.025f, .015f);
        [Range(.01f, 1f)] public float SnapStartScale = .65f;
        [Header("Emisor")]
        [Min(0f)] public float EmissionIntensity = 1.4f;

        public bool IsValid => Positive(WalkSpeed) && Positive(RunSpeed) && RunSpeed > WalkSpeed
            && NonNegative(VelocityResponse) && NonNegative(WalkFrequency) && NonNegative(RunFrequency)
            && NonNegative(BreathFrequency) && Positive(PulseSeconds) && Positive(LowerSeconds)
            && Positive(SnapSeconds) && Positive(SnapStartScale) && SnapStartScale <= 1f
            && NonNegative(EmissionIntensity) && Finite(WalkPosition) && Finite(RunPosition)
            && Finite(WalkRotation) && Finite(RunRotation) && Finite(BreathPosition) && Finite(BreathRotation)
            && Finite(PulsePosition) && Finite(PulseRotation) && Finite(DownedPosition)
            && Finite(DownedRotation) && Finite(SnapOffset);
        internal static bool Finite(float n) => !float.IsNaN(n) && !float.IsInfinity(n);
        internal static bool Finite(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z);
        private static bool Positive(float n) => Finite(n) && n > 0f;
        private static bool NonNegative(float n) => Finite(n) && n >= 0f;
    }

    [CreateAssetMenu(menuName = "Fracture/Device View Data")]
    public sealed class DeviceViewData : ScriptableObject
    {
        [SerializeField] private DeviceViewSettings _settings = new DeviceViewSettings();
        public DeviceViewSettings Settings => _settings;
    }
}
