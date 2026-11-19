using System;
using System.Collections.Generic;

namespace Fracture.QA
{
    /// <summary>Contabilidad QA: nunca decide reglas de juego. Una entrada no demuestra un efecto.</summary>
    public sealed class N1bLoadEvidence
    {
        // Seis intervalos de 10 s: exige actividad efectiva al principio, medio y final.
        private readonly int[] _consumed = new int[6], _effects = new int[6];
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
            ++_effects[bin];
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
            for (int i = 0; i < 6; ++i)
                if (_consumed[i] == 0 || _effects[i] == 0) return "FALLA: intervalo sin entrada/efecto " + i;
            if (load == "b" && (Pushes < 6 || Gravities < 6)) return "FALLA: no alterna ambas habilidades";
            if (load == "c" && (Pushes < 6 || Recoveries < 6 || Downings < 6 || Respawns < 6))
                return "FALLA: faltan expulsiones/recuperaciones/derribos/reapariciones";
            return load == "b" || load == "c" ? "PASA" : "SIN EVIDENCIA: carga desconocida";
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
