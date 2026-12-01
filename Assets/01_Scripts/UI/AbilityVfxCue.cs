using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    public enum AbilityVfxShape { Ring, Diamond, Hexagon, Wave }

    /// <summary>Datos visuales compartidos por Offline y Fusion; no contienen reglas ni fuerzas.</summary>
    public readonly struct AbilityVfxCue
    {
        public const float Duration = 0.32f;
        public readonly AbilityKind Kind;
        public readonly Vector3 Position;
        public readonly float CreatedAt;
        public AbilityVfxCue(AbilityKind kind, Vector3 position, float createdAt = 0)
        { Kind = kind; Position = position; CreatedAt = createdAt; }
        public static bool IsFresh(double age) => age >= 0 && age <= Duration;
        public bool IsValid => Kind >= AbilityKind.Push && Kind <= AbilityKind.Wind
            && Finite(Position.x) && Finite(Position.y) && Finite(Position.z)
            && Finite(CreatedAt) && CreatedAt >= 0;
        private static bool Finite(float n) => !float.IsNaN(n) && !float.IsInfinity(n);

        // Acentos desaturados: no compiten con azul manipulable, cian, naranja ni rojo de peligro.
        public Color Color => Kind == AbilityKind.Push ? new Color(.90f, .90f, .82f)
            : Kind == AbilityKind.Gravity ? new Color(.76f, .65f, .90f)
            : Kind == AbilityKind.Magnetism ? new Color(.86f, .66f, .76f)
            : new Color(.59f, .85f, .69f);
        public AbilityVfxShape Shape => Kind == AbilityKind.Push ? AbilityVfxShape.Ring
            : Kind == AbilityKind.Gravity ? AbilityVfxShape.Diamond
            : Kind == AbilityKind.Magnetism ? AbilityVfxShape.Hexagon : AbilityVfxShape.Wave;
    }

    /// <summary>Cola acotada sin asignaciones por señal. En saturación conserva las más recientes.</summary>
    public sealed class AbilityVfxQueue
    {
        public const int Capacity = 12;
        private readonly AbilityVfxCue[] _items = new AbilityVfxCue[Capacity];
        private int _head;
        public int Count { get; private set; }
        public bool Enqueue(AbilityVfxCue cue)
        {
            if (!cue.IsValid) return false;
            if (Count == Capacity) { _head = (_head + 1) % Capacity; --Count; }
            _items[(_head + Count) % Capacity] = cue; ++Count;
            return true;
        }
        public bool TryDequeue(out AbilityVfxCue cue)
        {
            cue = default;
            if (Count == 0) return false;
            cue = _items[_head]; _head = (_head + 1) % Capacity; --Count;
            return true;
        }
        public void Clear() { _head = 0; Count = 0; }
    }
}
