using System;

namespace Fracture.Contracts
{
    /// <summary>Identidad del jugador asignada por composición; cero es inválido.</summary>
    public readonly struct PlayerId : IEquatable<PlayerId>
    {
        public ulong Value { get; }
        public bool IsValid => Value != 0;
        public PlayerId(ulong value) => Value = value;
        public bool Equals(PlayerId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is PlayerId other && Equals(other);
        public override int GetHashCode() => Value.GetHashCode();
        public static bool operator ==(PlayerId left, PlayerId right) => left.Equals(right);
        public static bool operator !=(PlayerId left, PlayerId right) => !left.Equals(right);
    }
}
