using System;
using UnityEngine;

namespace Fracture.Contracts
{
    /// <summary>Identidad de checkpoint de la sesión; cero es inválido.</summary>
    [Serializable]
    public struct CheckpointId : IEquatable<CheckpointId>
    {
        [SerializeField] private ulong _value;
        public ulong Value => _value;
        public bool IsValid => _value != 0;
        public CheckpointId(ulong value) => _value = value;
        public bool Equals(CheckpointId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is CheckpointId other && Equals(other);
        public override int GetHashCode() => Value.GetHashCode();
        public static bool operator ==(CheckpointId a, CheckpointId b) => a.Equals(b);
        public static bool operator !=(CheckpointId a, CheckpointId b) => !a.Equals(b);
    }
}
