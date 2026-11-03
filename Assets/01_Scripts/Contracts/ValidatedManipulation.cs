using UnityEngine;

namespace Fracture.Contracts
{
    /// <summary>Solo la autoridad lo construye con datos locales. Apply revalida rayo e identidad.</summary>
    public readonly struct ValidatedManipulation
    {
        public CommandId Command { get; }
        public EntityId Target { get; }
        public TargetQuery Query { get; }
        public Vector3 Point { get; }
        public float Impulse { get; }
        public float MaxSpeed { get; }
        public float MaxMass { get; }
        public ulong Tick { get; }
        public double Time { get; }
        public float Duration { get; }
        public float GravityFactor { get; }
        public float MaxRiseSpeed { get; }
        public float AdditionalDamping { get; }
        public float ReferenceMass { get; }
        public float MinRiseScale { get; }
        public ValidatedManipulation(CommandId command, EntityId target, TargetQuery query,
            Vector3 point, float impulse, float maxSpeed, float maxMass, ulong tick,
            double time = 0, float duration = 0, float gravityFactor = 0,
            float maxRiseSpeed = 0, float additionalDamping = 0,
            float referenceMass = 25f, float minRiseScale = 0.25f)
        {
            Command = command;
            Target = target;
            Query = query;
            Point = point;
            Impulse = impulse;
            MaxSpeed = maxSpeed;
            MaxMass = maxMass;
            Tick = tick;
            Time = time;
            Duration = duration;
            GravityFactor = gravityFactor;
            MaxRiseSpeed = maxRiseSpeed;
            AdditionalDamping = additionalDamping;
            ReferenceMass = referenceMass;
            MinRiseScale = minRiseScale;
        }
    }
}
