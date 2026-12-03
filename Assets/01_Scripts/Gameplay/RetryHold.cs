using System;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    /// <summary>Una acción por pulsación. El checkpoint se confirma al soltar antes del reinicio.</summary>
    public sealed class RetryHold
    {
        private readonly float _checkpoint, _restart;
        private bool _held, _consumed, _hasStep;
        private double _elapsed, _lastTime;
        private ulong _lastTick;
        public RetrySnapshot Snapshot => new RetrySnapshot(_held, _consumed, _elapsed, _checkpoint, _restart);
        /// <summary>Una muestra ausente u obsoleta no acredita que se haya soltado R tras cargar.</summary>
        public static bool FilterAfterLoad(ref bool requireRelease, bool held, bool current = true)
        {
            if (!requireRelease) return current && held;
            if (current && !held) requireRelease = false;
            return false;
        }
        public RetryHold(float checkpoint, float restart)
        {
            if (!PlayerLifeData.ValidRetryThresholds(checkpoint, restart))
                throw new ArgumentException("Umbrales de R inválidos.");
            _checkpoint = checkpoint;
            _restart = restart;
        }

        public RetryAction Advance(bool held, in SimulationStep step, bool missionCompleted = false)
        {
            if (_hasStep && (step.Tick <= _lastTick || step.Time < _lastTime)) return RetryAction.None;
            _hasStep = true;
            _lastTick = step.Tick;
            _lastTime = step.Time;
            bool pressed = held && !_held;
            RetryAction action = RetryAction.None;
            if (missionCompleted)
            {
                if (pressed) { action = RetryAction.RestartMission; _consumed = true; }
            }
            else if (held && !_consumed)
            {
                _elapsed += step.DeltaTime;
                if (_elapsed + 0.000001d >= _restart)
                { action = RetryAction.RestartMission; _consumed = true; }
            }
            else if (!held && _held && !_consumed && _elapsed + 0.000001d >= _checkpoint)
                action = RetryAction.Checkpoint;
            _held = held;
            if (!held) { _elapsed = 0d; _consumed = false; }
            return action;
        }
    }
}
