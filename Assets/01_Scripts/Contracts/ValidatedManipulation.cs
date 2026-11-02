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
        public ValidatedManipulation(CommandId command, EntityId target, TargetQuery query,
            Vector3 point, float impulse, float maxSpeed, float maxMass, ulong tick)
        {
            Command = command;
            Target = target;
            Query = query;
            Point = point;
            Impulse = impulse;
            MaxSpeed = maxSpeed;
            MaxMass = maxMass;
            Tick = tick;
        }
    }
}
