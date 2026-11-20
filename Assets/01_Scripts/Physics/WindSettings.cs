using System;
using UnityEngine;

namespace Fracture.Physics
{
    /// <summary>Copia inmutable de datos. No conserva objetos Unity ni consulta un reloj global.</summary>
    public readonly struct WindSettings
    {
        public readonly float Range, MaxMass, Acceleration, Duration, Cooldown, MaxAcceleration, MaxHorizontalSpeed;
        public readonly int CurrentsPerPlayer, TeamCapacity;
        public readonly string SelectionBinding;
        public WindSettings(float range, float maxMass, float acceleration, float duration, float cooldown,
            float maxAcceleration, float maxHorizontalSpeed, int currentsPerPlayer, int teamCapacity, string selectionBinding)
        {
            if (!Positive(range) || !Positive(maxMass) || !Positive(acceleration) || !Positive(duration)
                || !Positive(cooldown) || !Positive(maxAcceleration) || !Positive(maxHorizontalSpeed)
                || currentsPerPlayer < 1 || teamCapacity < currentsPerPlayer || string.IsNullOrWhiteSpace(selectionBinding))
                throw new ArgumentException("Datos de viento inválidos.");
            Range = range; MaxMass = maxMass; Acceleration = acceleration; Duration = duration; Cooldown = cooldown;
            MaxAcceleration = maxAcceleration; MaxHorizontalSpeed = maxHorizontalSpeed;
            CurrentsPerPlayer = currentsPerPlayer; TeamCapacity = teamCapacity; SelectionBinding = selectionBinding;
        }
        public static bool Positive(float value) => value > 0f && !float.IsInfinity(value);
        public static bool Finite(Vector3 value) => !float.IsNaN(value.sqrMagnitude) && !float.IsInfinity(value.sqrMagnitude);

        /// <summary>Conversión compartida Offline/Fusion. Decimal evita un tick extra por el binario de 0,02f.</summary>
        public static ulong SecondsToTicks(float seconds, float delta)
        {
            if (!Positive(seconds) || !Positive(delta)) throw new ArgumentException("Duración o paso inválidos.");
            decimal ticks;
            try { ticks = Math.Ceiling((decimal)seconds / (decimal)delta); }
            catch (Exception e) when (e is OverflowException || e is DivideByZeroException)
            { throw new ArgumentException("Duración fuera del reloj representable.", e); }
            if (ticks < 1 || ticks > ulong.MaxValue) throw new ArgumentException("Duración fuera del reloj representable.");
            return (ulong)ticks;
        }
    }
}
