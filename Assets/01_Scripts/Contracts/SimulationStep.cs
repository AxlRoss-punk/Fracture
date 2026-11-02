using System;

namespace Fracture.Contracts
{
    /// <summary>Paso elegido por un único conductor; no consulta el reloj de Unity.</summary>
    public readonly struct SimulationStep
    {
        /// <summary>Índice creciente dentro de la sesión.</summary>
        public ulong Tick { get; }
        /// <summary>Duración positiva y finita en segundos.</summary>
        public float DeltaTime { get; }
        /// <summary>Tiempo monotónico de simulación en segundos al inicio del paso.</summary>
        public double Time { get; }

        /// <summary>Crea un paso válido; el conductor garantiza orden y exclusividad.</summary>
        public SimulationStep(ulong tick, float deltaTime, double time)
        {
            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime <= 0f)
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            if (double.IsNaN(time) || double.IsInfinity(time) || time < 0d)
                throw new ArgumentOutOfRangeException(nameof(time));
            Tick = tick;
            DeltaTime = deltaTime;
            Time = time;
        }
    }
}
