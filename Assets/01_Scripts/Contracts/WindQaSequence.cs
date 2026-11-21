using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.QA
{
    /// <summary>Guion de intención absoluta, cacheado por InputTick como automag. Sin acceso a física.</summary>
    public sealed class WindQaSequence : IScriptedPlayerInput, IScriptedInputClock, IScriptedAbilityHold
    {
        public bool UseInputTick => true;
        public bool AbilityHeld => Held && _lastTick >= StartTick && _lastTick < EndTick;
        public ulong StartTick { get; private set; } = ulong.MaxValue;
        public ulong EndTick { get; private set; } = ulong.MaxValue;
        public bool Held { get; private set; }
        public bool Missed { get; private set; }
        public bool Fired { get; private set; }
        public float Yaw, Pitch;
        public Vector2 Move;
        public static bool TrySchedule(int requested, int inputTick, out int start)
        {
            // Cero significa orden local sin cita. Las citas explícitas nunca se desplazan.
            start = requested == 0 && inputTick <= int.MaxValue - 8 ? inputTick + 8 : requested;
            return inputTick >= 0 && start > (long)inputTick + 2;
        }
        private string _action;
        private AbilityKind _ability;
        private bool _sampled;
        private ulong _lastTick, _sequence;
        private PlayerInputFrame _last;
        public void Arm(string action, AbilityKind ability, ulong tick, ulong ticks, float yaw, float pitch, bool held = false)
        {
            if (tick == 0 || ticks == 0 || tick > ulong.MaxValue - ticks) throw new ArgumentException("Reloj QA inválido.");
            _action = action; _ability = ability; StartTick = tick; EndTick = tick + ticks;
            Yaw = yaw; Pitch = pitch; Held = held; Missed = Fired = _sampled = false;
        }
        public PlayerInputFrame Sample(in SimulationStep step)
        {
            if (_sampled && _lastTick == step.Tick) return _last;
            bool active = step.Tick >= StartTick && step.Tick < EndTick;
            bool crossed = active && (!_sampled || _lastTick < StartTick);
            // No inventar el flanco perdido durante una carga o un runner sin muestras.
            if (crossed && step.Tick != StartTick) Missed = true;
            bool edge = crossed && !Missed;
            bool fire = edge && (_action == "shot" || _action == "unknown");
            if (fire) { ++_sequence; Fired = true; }
            _last = new PlayerInputFrame(active && _action == "move" ? Move : Vector2.zero,
                Yaw, Pitch, false, false, 0, fire, _sequence,
                _action == "unknown" ? AbilityKind.None : _ability,
                retryHeld: active && _action == "retry", magneticPolarity: MagneticPolarity.Negative,
                magnetismResetPressed: edge && _action == "reset");
            _lastTick = step.Tick; _sampled = true;
            return _last;
        }
    }

    /// <summary>Recorrido QA ordenado: solo calcula intención, nunca cambia una pose.</summary>
    public sealed class WindQaRoute
    {
        private readonly Vector2[] _points;
        public int Index { get; private set; }
        public bool Complete => Index == _points.Length;
        public Vector2 Destination => _points[_points.Length - 1];
        public Vector2 Waypoint => Complete ? Destination : _points[Index];
        public WindQaRoute(Vector2[] points)
        {
            if (points == null || points.Length == 0 || points.Length > 64) throw new ArgumentException("Ruta QA vacía o excesiva.");
            _points = (Vector2[])points.Clone();
            foreach (var p in _points)
                if (!float.IsFinite(p.x) || !float.IsFinite(p.y)) throw new ArgumentException("Waypoint QA no finito.");
        }
        public Vector2 Advance(Vector2 position)
        {
            if (!float.IsFinite(position.x) || !float.IsFinite(position.y)) throw new ArgumentException("Pose QA no finita.");
            while (!Complete && (Waypoint - position).sqrMagnitude < .04f) ++Index;
            return Complete ? Vector2.zero : Vector2.ClampMagnitude((Waypoint - position) * .8f, 1);
        }
    }
}
