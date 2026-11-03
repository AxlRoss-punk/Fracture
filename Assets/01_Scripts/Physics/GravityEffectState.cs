namespace Fracture.Physics
{
    /// <summary>Snapshot local del efecto; no expone el Rigidbody mutable.</summary>
    public readonly struct GravityEffectState
    {
        public bool IsActive { get; }
        public double ExpiresAt { get; }
        public float Duration { get; }

        public GravityEffectState(bool isActive, double expiresAt, float duration)
        {
            IsActive = isActive;
            ExpiresAt = expiresAt;
            Duration = duration;
        }

        public float Intensity(double simulationTime)
            => IsActive && Duration > 0f
                ? UnityEngine.Mathf.Clamp01((float)((ExpiresAt - simulationTime) / Duration)) : 0f;
    }
}
