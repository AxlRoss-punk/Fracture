using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.AI
{
    public enum GuardianBeamPhase : byte { Idle, Warning, Firing, Cooldown }
    public readonly struct GuardianBeamSettings
    {
        public readonly bool Enabled;
        public readonly float WarningSeconds, PulseInterval, CooldownSeconds, Range, Damage;
        public GuardianBeamSettings(bool enabled, float warning, float interval, float cooldown, float range, float damage)
        { Enabled = enabled; WarningSeconds = warning; PulseInterval = interval; CooldownSeconds = cooldown; Range = range; Damage = damage; }
        public bool IsValid => Positive(WarningSeconds) && Positive(PulseInterval) && Positive(CooldownSeconds) && Positive(Range) && Positive(Damage);
        private static bool Positive(float v) => float.IsFinite(v) && v > 0;
    }
    public readonly struct GuardianBeamSnapshot
    {
        public readonly GuardianBeamPhase Phase;
        public readonly ulong StartTick, EndTick, DischargeId, PulseId, PulseTick;
        public readonly Vector3 Origin, Direction;
        public GuardianBeamSnapshot(GuardianBeamPhase phase, ulong start, ulong end, ulong discharge, ulong pulse,
            ulong pulseTick, Vector3 origin, Vector3 direction)
        { Phase = phase; StartTick = start; EndTick = end; DischargeId = discharge; PulseId = pulse; PulseTick = pulseTick; Origin = origin; Direction = direction; }
    }
    /// <summary>D-060: dos pulsos por descarga, reloj de simulación, ninguna consulta al mundo.</summary>
    public sealed class GuardianBeamRules
    {
        private readonly GuardianBeamSettings _settings;
        private GuardianBeamPhase _phase;
        private ulong _start, _end, _discharge, _pulse, _pulseTick, _lastTick, _consumed;
        private bool _initialized, _hasStep, _firedThisStep;
        private int _target = -1;
        private Vector3 _origin, _direction;
        public GuardianBeamSnapshot Snapshot => new GuardianBeamSnapshot(_phase, _start, _end, _discharge, _pulse, _pulseTick, _origin, _direction);
        public bool BlocksCapture => _phase == GuardianBeamPhase.Warning || _phase == GuardianBeamPhase.Firing
            || _firedThisStep;
        public bool BlocksNavigation => BlocksCapture;
        public GuardianBeamRules(GuardianBeamSettings settings)
        { if (!settings.IsValid) throw new ArgumentException("Balance de rayo inválido."); _settings = settings; }
        /// <summary>Cono frontal horizontal del jefe (campo de visión de SentinelData).</summary>
        public static bool Faces(Vector3 position, Vector3 forward, Vector3 target, float fieldOfViewDegrees)
        {
            forward.y = 0f; var to = target - position; to.y = 0f;
            if (forward.sqrMagnitude < 1e-8f || to.sqrMagnitude < 1e-8f) return false;
            return Vector3.Dot(forward.normalized, to.normalized) >= Mathf.Cos(Mathf.Clamp(fieldOfViewDegrees, 0f, 360f) * 0.5f * Mathf.Deg2Rad);
        }
        public void Step(in SimulationStep step, SentinelState state, int visibleTarget, Vector3 origin, Vector3 target,
            bool interrupted, bool targetInSafeZone = false, bool facing = true)
        {
            if (!float.IsFinite(step.DeltaTime) || step.DeltaTime <= 0 || (_hasStep && step.Tick <= _lastTick)) return;
            _lastTick = step.Tick; _hasStep = true;
            _firedThisStep = false;
            if (!_initialized) { Reset(step); }
            if (!_settings.Enabled) return;
            bool visible = visibleTarget >= 0 && Finite(origin) && Finite(target);
            if (interrupted || (BlocksCapture && (!visible || visibleTarget != _target || state != SentinelState.Chase)))
            { Cancel(step); return; }
            if (_phase == GuardianBeamPhase.Cooldown)
            {
                if (step.Tick < _end) return;
                Transition(GuardianBeamPhase.Idle, step.Tick, 0);
            }
            if (_phase == GuardianBeamPhase.Idle)
            {
                var delta = target - origin;
                // Prueba manual 9ca0386: el aviso solo empieza con el objetivo de frente (la proximidad detecta, no apunta).
                if (state != SentinelState.Chase || !visible || !facing || targetInSafeZone || delta.sqrMagnitude < 1e-8f
                    || delta.sqrMagnitude > _settings.Range * _settings.Range) return;
                _origin = origin; _direction = delta.normalized; _target = visibleTarget; ++_discharge;
                Transition(GuardianBeamPhase.Warning, step.Tick, Ticks(_settings.WarningSeconds, step.DeltaTime));
            }
            else if (_phase == GuardianBeamPhase.Warning && step.Tick >= _end)
            {
                ++_pulse; _pulseTick = step.Tick; _firedThisStep = true;
                Transition(GuardianBeamPhase.Firing, step.Tick, Ticks(_settings.PulseInterval, step.DeltaTime));
            }
            else if (_phase == GuardianBeamPhase.Firing && step.Tick >= _end)
            {
                ++_pulse; _pulseTick = step.Tick; _firedThisStep = true;
                Transition(GuardianBeamPhase.Cooldown, step.Tick, Ticks(_settings.CooldownSeconds, step.DeltaTime));
            }
        }
        public void Cancel(in SimulationStep step)
        {
            if (!_settings.Enabled || (_phase != GuardianBeamPhase.Warning && _phase != GuardianBeamPhase.Firing)) return;
            _consumed = _pulse; _target = -1; _firedThisStep = false;
            Transition(GuardianBeamPhase.Cooldown, step.Tick, Ticks(_settings.CooldownSeconds, step.DeltaTime));
        }
        public void Reset(in SimulationStep step)
        {
            _initialized = true; _target = -1; _consumed = _pulse; _origin = _direction = default; _firedThisStep = false;
            Transition(_settings.Enabled ? GuardianBeamPhase.Cooldown : GuardianBeamPhase.Idle,
                step.Tick, _settings.Enabled ? Ticks(_settings.CooldownSeconds, step.DeltaTime) : 0);
        }
        /// <summary>Se consume incluso si falla el raycast o la salud rechaza por gracia/invulnerabilidad.</summary>
        public bool TakePulse(ulong tick, out GuardianBeamSnapshot pulse)
        {
            pulse = Snapshot;
            if (_pulse == 0 || _pulse <= _consumed || _pulseTick != tick) return false;
            _consumed = _pulse; return true;
        }
        private void Transition(GuardianBeamPhase phase, ulong tick, ulong duration)
        { _phase = phase; _start = tick; _end = checked(tick + duration); }
        private static ulong Ticks(float seconds, float delta)
        { double ticks = (double)seconds / delta; return checked((ulong)Math.Max(1, Math.Ceiling(ticks - Math.Max(1, ticks) * 1e-7))); }
        private static bool Finite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
    }
}
