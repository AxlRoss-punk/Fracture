using System;
using UnityEngine;

namespace Fracture.Contracts
{
    public readonly struct GrenadeSettings
    {
        public readonly float Speed, Lift, Fuse, Radius, ProjectileRadius, ExitDistance;
        public readonly float Impulse, MaxSpeed, PushMass, GravityMass, GravitySeconds;
        public readonly float GravityFactor, RiseSpeed, Damping, ReferenceMass, MinRiseScale;
        public readonly int BodyLimit;
        public GrenadeSettings(float speed, float lift, float fuse, float radius, float projectileRadius,
            float exitDistance, float impulse, float maxSpeed, float pushMass, float gravityMass,
            float gravitySeconds, int bodyLimit, float gravityFactor, float riseSpeed, float damping,
            float referenceMass, float minRiseScale)
        {
            foreach (float v in new[] { speed, lift, fuse, radius, projectileRadius, exitDistance, impulse,
                maxSpeed, pushMass, gravityMass, gravitySeconds, riseSpeed, referenceMass, minRiseScale })
                if (!float.IsFinite(v) || v <= 0) throw new ArgumentException("Balance de granada inválido.");
            if (bodyLimit < 1 || bodyLimit > 4 || !float.IsFinite(gravityFactor) || gravityFactor >= 0
                || !float.IsFinite(damping) || damping < 0 || minRiseScale > 1 || exitDistance <= projectileRadius)
                throw new ArgumentException("Balance de granada inválido.");
            Speed = speed; Lift = lift; Fuse = fuse; Radius = radius; ProjectileRadius = projectileRadius;
            ExitDistance = exitDistance; Impulse = impulse; MaxSpeed = maxSpeed; PushMass = pushMass;
            GravityMass = gravityMass; GravitySeconds = gravitySeconds; BodyLimit = bodyLimit;
            GravityFactor = gravityFactor; RiseSpeed = riseSpeed; Damping = damping;
            ReferenceMass = referenceMass; MinRiseScale = minRiseScale;
        }
        public ulong CombineSignature(ulong hash)
        {
            hash = GrenadeSignature.Add(hash, 586001); // versión de las reglas B6
            foreach (float v in new[] { Speed, Lift, Fuse, Radius, ProjectileRadius, ExitDistance, Impulse,
                MaxSpeed, PushMass, GravityMass, GravitySeconds, GravityFactor, RiseSpeed, Damping, ReferenceMass, MinRiseScale })
                hash = GrenadeSignature.Add(hash, BitConverter.ToUInt32(BitConverter.GetBytes(v), 0));
            return GrenadeSignature.Add(hash, (ulong)BodyLimit);
        }
    }
    public static class GrenadeSignature
    {
        public static ulong Add(ulong hash, ulong value)
        { for (int i = 0; i < 8; ++i) { hash = unchecked((hash ^ (byte)value) * 1099511628211UL); value >>= 8; } return hash; }
    }
    public readonly struct GrenadeFlight
    {
        public readonly ulong Generation;
        public readonly PlayerId Player;
        public readonly AbilityKind Ability;
        public readonly MagneticPolarity Polarity;
        public readonly Vector3 Position, Velocity, Direction;
        public readonly double ExpiresAt;
        public bool Active => Generation != 0;
        public GrenadeFlight(ulong generation, PlayerId player, AbilityKind ability, MagneticPolarity polarity,
            Vector3 position, Vector3 velocity, Vector3 direction, double expiresAt)
        { Generation = generation; Player = player; Ability = ability; Polarity = polarity; Position = position;
            Velocity = velocity; Direction = direction; ExpiresAt = expiresAt; }
        public GrenadeFlight Move(Vector3 position, Vector3 velocity)
            => new GrenadeFlight(Generation, Player, Ability, Polarity, position, velocity, Direction, ExpiresAt);
    }
    /// <summary>Puente físico común. Los proxies solo presentan Flight; nunca llaman estos métodos.</summary>
    public interface IGrenadePhysics
    {
        bool TryExit(Vector3 origin, Vector3 forward, out Vector3 position);
        GrenadeFlight Advance(GrenadeFlight flight, in SimulationStep step, out bool lost);
        string Explode(GrenadeFlight flight, in SimulationStep step);
    }
}
