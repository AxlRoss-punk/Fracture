using System;

namespace Fracture.Contracts
{
    /// <summary>Identidad asignada por el registro de sesión; cero es inválido.</summary>
    public readonly struct EntityId : IEquatable<EntityId>
    {
        public ulong Value { get; }
        public bool IsValid => Value != 0;
        public EntityId(ulong value) => Value = value;
        public bool Equals(EntityId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is EntityId other && Equals(other);
        public override int GetHashCode() => Value.GetHashCode();
        public static bool operator ==(EntityId left, EntityId right) => left.Equals(right);
        public static bool operator !=(EntityId left, EntityId right) => !left.Equals(right);
    }
}
