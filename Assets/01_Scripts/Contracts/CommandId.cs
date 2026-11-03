using System;

namespace Fracture.Contracts
{
    /// <summary>Jugador + secuencia + generación de vida. F3 añadirá el contexto de sesión.</summary>
    public readonly struct CommandId : IEquatable<CommandId>
    {
        public PlayerId Player { get; }
        public ulong Sequence { get; }
        public ulong Generation { get; }
        public bool IsValid => Player.IsValid && Sequence != 0 && Generation != 0;
        public CommandId(PlayerId player, ulong sequence, ulong generation)
        {
            Player = player;
            Sequence = sequence;
            Generation = generation;
        }
        public bool Equals(CommandId other) => Player == other.Player
            && Sequence == other.Sequence && Generation == other.Generation;
        public override bool Equals(object obj) => obj is CommandId other && Equals(other);
        public override int GetHashCode() => (Player.GetHashCode() * 397 ^ Sequence.GetHashCode())
            * 397 ^ Generation.GetHashCode();
        public static bool operator ==(CommandId left, CommandId right) => left.Equals(right);
        public static bool operator !=(CommandId left, CommandId right) => !left.Equals(right);
    }
}
