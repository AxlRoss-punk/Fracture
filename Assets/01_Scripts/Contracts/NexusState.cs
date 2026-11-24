using System;
using UnityEngine;

namespace Fracture.Contracts
{
    public enum NexusPhase : byte { F1, Transition, F2, Stopped }
    public enum NexusShutter : byte { Open, Warning, Closed, ClosePending }
    public enum NexusScreen : byte { Down, Warning, Rising, Up, Cancelled }
    public enum NexusAction : byte { Rest, Warning, Executing }
    public enum NexusRejection : byte { None, TooLight, Armour }

    /// <summary>Foto acotada: ningún proxy necesita historial para reconstruirla.</summary>
    [Serializable]
    public struct NexusSnapshot
    {
        public ulong Epoch, Tick, Version;
        public NexusPhase Phase;
        public bool Started, WestSealed, EastSealed, Shield, DefenceActivated;
        public NexusShutter WestShutter, EastShutter;
        public NexusScreen Screen;
        public NexusAction CounterweightAction, DefenceAction;
        public NexusRejection Rejection;
        public int Impacts;
        public float WestProgress, EastProgress, ScreenHeight;
        public Vector3 CounterweightPosition;
        public ulong PhaseUntil, StunnedUntil, ActionUntil, DefenceUntil, RejectionUntil;
        public bool Stunned => Tick < StunnedUntil;
        public int SealedCount => (WestSealed ? 1 : 0) + (EastSealed ? 1 : 0);
    }

    public interface INexusStateSource
    {
        bool HasSnapshot { get; }
        NexusSnapshot Snapshot { get; }
        event Action<NexusSnapshot> SnapshotChanged;
    }

    /// <summary>Identidad registrada y generación de la pieza, no del collider.</summary>
    public readonly struct NexusPiece : IEquatable<NexusPiece>
    {
        public readonly ulong Id, Generation;
        public bool IsValid => Id != 0 && Generation != 0;
        public NexusPiece(ulong id, ulong generation) { Id = id; Generation = generation; }
        public bool Equals(NexusPiece other) => Id == other.Id && Generation == other.Generation;
        public override bool Equals(object obj) => obj is NexusPiece other && Equals(other);
        public override int GetHashCode() => (Id.GetHashCode() * 397) ^ Generation.GetHashCode();
    }

    public readonly struct NexusGrateSample
    {
        public readonly NexusPiece Piece;
        public readonly ulong Epoch, Tick;
        public readonly NexusPhase Phase;
        public readonly int Grate;
        public readonly float Mass, BaseGap, HorizontalSpeed;
        // Coordenadas métricas respecto al centro de la cara superior de la placa.
        public readonly Vector3 Center;
        public readonly bool Supported;
        public NexusGrateSample(NexusPiece piece, ulong epoch, ulong tick, NexusPhase phase, int grate,
            float mass, float baseGap, float horizontalSpeed, Vector3 center, bool supported)
        { Piece = piece; Epoch = epoch; Tick = tick; Phase = phase; Grate = grate; Mass = mass;
            BaseGap = baseGap; HorizontalSpeed = horizontalSpeed; Center = center; Supported = supported; }
    }

    public readonly struct NexusImpactSample
    {
        public readonly NexusPiece Piece;
        public readonly ulong Epoch, Tick, Encounter;
        public readonly NexusPhase Phase;
        public readonly float Mass, ContactHeight, NormalSpeed;
        public readonly bool Band;
        public NexusImpactSample(NexusPiece piece, ulong epoch, ulong tick, NexusPhase phase, ulong encounter,
            float mass, float contactHeight, float normalSpeed, bool band)
        { Piece = piece; Epoch = epoch; Tick = tick; Phase = phase; Encounter = encounter; Mass = mass;
            ContactHeight = contactHeight; NormalSpeed = normalSpeed; Band = band; }
    }

    /// <summary>Solo observaciones vigentes de seguridad; las muestras de contacto van por otra frontera.</summary>
    public readonly struct NexusSafety
    {
        public readonly bool Access, CrossedGate, WestOccupied, EastOccupied, RailOccupied, ScreenOccupied, S2Neutralized;
        public NexusSafety(bool access = true, bool crossedGate = false, bool westOccupied = false,
            bool eastOccupied = false, bool railOccupied = false, bool screenOccupied = false, bool s2Neutralized = false)
        { Access = access; CrossedGate = crossedGate; WestOccupied = westOccupied; EastOccupied = eastOccupied;
            RailOccupied = railOccupied; ScreenOccupied = screenOccupied; S2Neutralized = s2Neutralized; }
    }
}
