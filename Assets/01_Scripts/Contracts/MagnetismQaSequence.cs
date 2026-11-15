using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.QA
{
    /// <summary>Entrada del banco, sin física ni reglas. Reloj local armado tras entrar los dos jugadores.</summary>
    public sealed class MagnetismQaSequence : IScriptedPlayerInput
    {
        public readonly bool Host;
        public bool Armed;
        public Vector2 Approach;
        public double Time { get; private set; }
        private double _start = double.NaN, _previous = -1;
        private ulong _tick, _shots;
        private bool _sampled;
        private PlayerInputFrame _last;
        public MagnetismQaSequence(string script)
        {
            if (script != "banco-host" && script != "banco-cliente") throw new ArgumentException("Guion automag desconocido.");
            Host = script == "banco-host";
        }
        public PlayerInputFrame Sample(in SimulationStep step)
        {
            if (!Armed) return new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0);
            if (_sampled && _tick == step.Tick) return _last;
            if (double.IsNaN(_start)) _start = step.Time;
            Time = Math.Max(0, step.Time - _start);
            bool fire = Host ? Cross(10) || Cross(12) : Cross(4);
            bool remove = Host && Cross(14), reset = Host && Cross(17);
            if (fire) ++_shots;
            float yaw = Host ? 23.629f : -33.690f, pitch = Host ? 5.56f : 6.96f; // cliente (5;1,6;-14) → caja preparada (0;0,5;-6,5)
            if (Host && Time >= 11) { yaw = 10.244f; pitch = 7.43f; }
            if (Host && Time >= 13) { yaw = -71.565f; pitch = 10.743f; }
            if (Host && Time < 3) { yaw = 0; pitch = 0; }
            _last = new PlayerInputFrame(Host && Time < 3 ? Approach : Vector2.zero, yaw, pitch,
                false, false, 0, fire, _shots, AbilityKind.Magnetism,
                magneticPolarity: Time < 3 ? MagneticPolarity.Positive : MagneticPolarity.Negative,
                magnetismRemovePressed: remove, magnetismResetPressed: reset);
            _previous = Time; _tick = step.Tick; _sampled = true;
            return _last;
        }
        private bool Cross(double at) => EquivalenceSequence.Crossed(_previous, Time, at);
    }
}
