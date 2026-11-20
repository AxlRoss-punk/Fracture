using Fracture.Contracts;
using Fracture.Physics;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Configuración congelada por época. El cliente exige revisión y valores compatibles.</summary>
    public struct NetWindConfiguration : INetworkStruct
    {
        public uint Revision;
        public ulong BindingHash;
        public float Range, MaxMass, Acceleration, Duration, Cooldown, MaxAcceleration, MaxHorizontalSpeed;
        public int CurrentsPerPlayer, TeamCapacity;
        public static NetWindConfiguration From(WindSettings s) => new NetWindConfiguration
        {
            Revision = 1, BindingHash = Hash(s.SelectionBinding), Range = s.Range, MaxMass = s.MaxMass,
            Acceleration = s.Acceleration, Duration = s.Duration, Cooldown = s.Cooldown,
            MaxAcceleration = s.MaxAcceleration, MaxHorizontalSpeed = s.MaxHorizontalSpeed,
            CurrentsPerPlayer = s.CurrentsPerPlayer, TeamCapacity = s.TeamCapacity
        };
        public bool Matches(WindSettings s) => Equals(From(s));
        private static ulong Hash(string value)
        {
            ulong hash = 14695981039346656037UL;
            foreach (char c in value) hash = unchecked((hash ^ c) * 1099511628211UL);
            return hash;
        }
    }

    /// <summary>Identidad lógica y física; no contiene una orden ni aplica delta-v al recibirse.</summary>
    public struct NetWindCurrent : INetworkStruct
    {
        public NetworkId Body;
        public int CatalogId, Player;
        public ulong Effect, Epoch, BodyEpoch, StartTick, EndTick;
        public Vector3 Direction;
        public static NetWindCurrent From(WindCurrentSnapshot c, NetworkId body) => new NetWindCurrent
        {
            Body = body, CatalogId = c.Target, Player = c.Player, Effect = c.Effect, Epoch = c.Epoch,
            BodyEpoch = c.TargetEpoch, Direction = c.Direction, StartTick = c.StartTick, EndTick = c.EndTick
        };
        public bool IsCurrent(ulong epoch, ulong tick) => Effect != 0 && Epoch == epoch && CatalogId > 0
            && Body.Raw != 0 && BodyEpoch != 0 && StartTick <= tick && tick < EndTick;
        public double RemainingSeconds(ulong epoch, ulong tick, float delta)
            => IsCurrent(epoch, tick) && WindSettings.Positive(delta) ? (EndTick - tick) * (double)delta : 0;
    }

    public struct NetWindCooldown : INetworkStruct
    {
        public int Player;
        public NetworkId Avatar;
        public ulong Generation, ReadyTick;
    }
}
