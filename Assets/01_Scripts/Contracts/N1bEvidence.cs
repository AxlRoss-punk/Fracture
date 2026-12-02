using System;
using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.QA
{
    /// <summary>Separa la recogida del plazo de preparación y del calentamiento FPS.</summary>
    public sealed class N1bDevicePreparation
    {
        public EquivalenceInputSequence Input { get; } = new EquivalenceInputSequence("Quieto");
        private double _started = double.NaN;
        public bool Started => !double.IsNaN(_started);
        public int ScheduledTick { get; private set; }
        public N1bDevicePreparation(LevelId level, bool collector) => Input.RequireDevicePrologue(collector, level);
        public bool TryStart(in SimulationStep step, double wall, int requestedTick, bool prepareSentinel)
        {
            if (Started || Input.Failure != null || !Input.DevicePrologue.Ready) return false;
            ScheduledTick = prepareSentinel ? checked((int)step.Tick + 32) : requestedTick;
            _started = wall;
            return true;
        }
        public double Elapsed(double wall) => Started ? Math.Max(0, wall - _started) : 0;
    }

    /// <summary>Contabilidad QA: nunca decide reglas de juego. Una entrada no demuestra un efecto.</summary>
    public sealed class N1bLoadEvidence
    {
        // Seis intervalos de 10 s: exige actividad efectiva al principio, medio y final.
        private readonly int[] _consumed = new int[6];
        private readonly Dictionary<string, int[]> _effects = new Dictionary<string, int[]>();
        private readonly HashSet<string> _commands = new HashSet<string>();
        public int Pushes { get; private set; }
        public int Gravities { get; private set; }
        public int Recoveries { get; private set; }
        public int Downings { get; private set; }
        public int Respawns { get; private set; }
        public bool Duplicate { get; private set; }
        private static int Bin(double seconds) => double.IsNaN(seconds) || seconds < 0 || seconds >= 60
            ? -1 : (int)(seconds / 10);
        public void Consumed(double seconds) { int bin = Bin(seconds); if (bin >= 0) ++_consumed[bin]; }
        public void Effect(double seconds, string kind, string command = null)
        {
            int bin = Bin(seconds); if (bin < 0) return;
            if (command != null && !_commands.Add(command)) { Duplicate = true; return; }
            if (!_effects.TryGetValue(kind, out var bins)) _effects[kind] = bins = new int[6];
            ++bins[bin];
            if (kind == "Push") ++Pushes;
            if (kind == "Gravity") ++Gravities;
            if (kind == "recovered") ++Recoveries;
            if (kind == "downed") ++Downings;
            if (kind == "respawn") ++Respawns;
        }
        public string Verdict(string load, double duration)
        {
            if (duration < 60 || double.IsNaN(duration) || double.IsInfinity(duration)) return "SIN EVIDENCIA: ventana incompleta";
            if (Duplicate) return "FALLA: comando duplicado";
            string[] required = load == "b" ? new[] { "Push", "Gravity" }
                : load == "c" ? new[] { "Push", "recovered", "downed", "respawn" } : null;
            if (required == null) return "SIN EVIDENCIA: carga desconocida";
            for (int i = 0; i < 6; ++i)
            {
                if (_consumed[i] == 0) return "FALLA: intervalo sin entrada " + i;
                foreach (string kind in required)
                    if (!_effects.TryGetValue(kind, out var bins) || bins[i] == 0)
                        return "FALLA: intervalo sin efecto " + kind + " " + i;
            }
            return "PASA";
        }
    }

    /// <summary>Flanco estable por tick de entrada, no por frame ni por poll del lote Fusion.</summary>
    public sealed class N1bShotClock
    {
        private ulong _tick = ulong.MaxValue;
        public ulong Sequence { get; private set; }
        public bool Fire(ulong inputTick, ulong scheduledTick)
        {
            if (inputTick != scheduledTick) return false;
            if (_tick != scheduledTick) { _tick = scheduledTick; ++Sequence; }
            return true;
        }
    }
}
