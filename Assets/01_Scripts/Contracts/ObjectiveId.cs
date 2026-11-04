using System;
using UnityEngine;

namespace Fracture.Contracts
{
    /// <summary>Identidad estable de contenido; cero es inválido.</summary>
    [Serializable]
    public struct ObjectiveId : IEquatable<ObjectiveId>
    {
        [SerializeField] private ulong _value;
        public ulong Value => _value;
        public bool IsValid => _value != 0;
        public ObjectiveId(ulong value) => _value = value;
        public bool Equals(ObjectiveId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is ObjectiveId other && Equals(other);
        public override int GetHashCode() => Value.GetHashCode();
        public static bool operator ==(ObjectiveId left, ObjectiveId right) => left.Equals(right);
        public static bool operator !=(ObjectiveId left, ObjectiveId right) => !left.Equals(right);
    }
}
