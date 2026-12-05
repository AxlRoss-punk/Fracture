using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.AI
{
    /// <summary>Balance por valor; no conserva referencias a assets ni al reloj de Unity.</summary>
    public readonly struct SentinelAlertSettings
    {
        public readonly bool Enabled;
        public readonly float EnterRadius, ExitRadius, PulseRadius, PulseSeconds, RangeMultiplier, ChaseMultiplier;
        public SentinelAlertSettings(bool enabled, float enterRadius, float exitRadius, float pulseRadius,
            float pulseSeconds, float rangeMultiplier, float chaseMultiplier)
        {
            Enabled = enabled; EnterRadius = enterRadius; ExitRadius = exitRadius; PulseRadius = pulseRadius;
            PulseSeconds = pulseSeconds; RangeMultiplier = rangeMultiplier; ChaseMultiplier = chaseMultiplier;
        }
        public bool IsValid => float.IsFinite(EnterRadius) && EnterRadius > 0f
            && float.IsFinite(ExitRadius) && ExitRadius > EnterRadius
            && float.IsFinite(PulseRadius) && PulseRadius >= ExitRadius
            && float.IsFinite(PulseSeconds) && PulseSeconds > 0f
            && float.IsFinite(RangeMultiplier) && RangeMultiplier >= 1f
            && float.IsFinite(ChaseMultiplier) && ChaseMultiplier >= 1f;
    }

    public readonly struct SentinelAlertSource
    {
        public readonly ObjectiveId Id;
        public readonly Vector3 Position;
        public readonly bool Pending;
        public SentinelAlertSource(ObjectiveId id, Vector3 position, bool pending)
        { Id = id; Position = position; Pending = pending; }
    }

    /// <summary>D-059: histéresis por estabilizador y un solo vencimiento por Centinela, compartidos Offline/host.</summary>
    public sealed class SentinelAlertRules
    {
        private readonly SentinelAlertSettings _settings;
        private readonly ObjectiveId[] _assigned;
        private readonly bool[] _nearby;
        private readonly ulong[] _revisions;
        private ulong _tick, _sampleTick;
        private bool _near, _hasStep;
        public ulong PulseExpiresTick { get; private set; }
        public bool IsAlert => _settings.Enabled && (_near || _tick < PulseExpiresTick);
        public float RangeMultiplier => IsAlert ? _settings.RangeMultiplier : 1f;
        public float ChaseMultiplier => IsAlert ? _settings.ChaseMultiplier : 1f;

        public SentinelAlertRules(SentinelAlertSettings settings, ObjectiveId[] assigned)
        {
            if (!settings.IsValid) throw new ArgumentException("Perfil de alerta inválido.", nameof(settings));
            if (assigned == null) throw new ArgumentNullException(nameof(assigned));
            _settings = settings; _assigned = (ObjectiveId[])assigned.Clone();
            _nearby = new bool[assigned.Length]; _revisions = new ulong[assigned.Length];
            for (int i = 0; i < assigned.Length; ++i)
                if (!assigned[i].IsValid || Array.IndexOf(assigned, assigned[i]) != i)
                    throw new ArgumentException("Estabilizadores asignados inválidos o repetidos.", nameof(assigned));
        }

        /// <summary>Una muestra por paso; falta de fuente, activación o salida > ExitRadius cancelan su cercanía.</summary>
        public void Step(Vector3 position, SentinelAlertSource[] sources, in SimulationStep step)
        {
            if (step.DeltaTime <= 0f || step.Tick < _tick || (_hasStep && step.Tick <= _sampleTick)) return;
            _tick = _sampleTick = step.Tick; _hasStep = true; _near = false;
            for (int i = 0; i < _assigned.Length; ++i)
            {
                bool near = false;
                if (_settings.Enabled && sources != null)
                    foreach (var source in sources)
                        if (source.Id == _assigned[i])
                        {
                            near = source.Pending && Within(position, source.Position,
                                _nearby[i] ? _settings.ExitRadius : _settings.EnterRadius);
                            break;
                        }
                _nearby[i] = near; _near |= near;
            }
        }

        /// <summary>Solo pendiente→activado autoritativo; una revisión repetida no renueva ni convoca otra búsqueda.</summary>
        public bool TryPulse(in ObjectiveStateChanged change, Vector3 position, Vector3 stabilizer,
            in SimulationStep step)
        {
            int index = Array.IndexOf(_assigned, change.Current.Id);
            if (!_settings.Enabled || index < 0 || step.DeltaTime <= 0f || change.Tick != step.Tick
                || step.Tick < _tick || change.Previous.Id != change.Current.Id
                || change.Previous.IsActivated || !change.Current.IsActivated
                || change.Revision <= _revisions[index]) return false;
            _revisions[index] = change.Revision;
            _tick = step.Tick;
            // Al activar deja de ser pendiente incluso si el pulso no alcanza al Centinela.
            _nearby[index] = false; _near = Array.IndexOf(_nearby, true) >= 0;
            if (!Within(position, stabilizer, _settings.PulseRadius)) return false;
            double ticks = (double)_settings.PulseSeconds / step.DeltaTime;
            ulong duration = checked((ulong)Math.Max(1d, Math.Ceiling(ticks - Math.Max(1d, ticks) * 1e-7d)));
            PulseExpiresTick = Math.Max(PulseExpiresTick, checked(step.Tick + duration));
            return true;
        }

        /// <summary>
        /// D-062: pulso de emboscada sin estabilizador, en la posición de la parte. Solo la autoridad, en la transición
        /// efectiva; no consume revisiones de objetivos ni altera la cercanía de los estabilizadores asignados.
        /// </summary>
        public bool TryPulseAt(in SimulationStep step)
        {
            if (!_settings.Enabled || step.DeltaTime <= 0f || step.Tick < _tick) return false;
            _tick = step.Tick;
            double ticks = (double)_settings.PulseSeconds / step.DeltaTime;
            ulong duration = checked((ulong)Math.Max(1d, Math.Ceiling(ticks - Math.Max(1d, ticks) * 1e-7d)));
            PulseExpiresTick = Math.Max(PulseExpiresTick, checked(step.Tick + duration));
            return true;
        }

        /// <summary>Restauración, R completo o cambio de autoridad: no reproduce pulsos históricos.</summary>
        public void Clear()
        {
            PulseExpiresTick = _tick = _sampleTick = 0; _near = _hasStep = false;
            Array.Clear(_nearby, 0, _nearby.Length); Array.Clear(_revisions, 0, _revisions.Length);
        }

        private static bool Within(Vector3 a, Vector3 b, float radius)
        {
            if (!float.IsFinite(a.x) || !float.IsFinite(a.y) || !float.IsFinite(a.z)
                || !float.IsFinite(b.x) || !float.IsFinite(b.y) || !float.IsFinite(b.z)) return false;
            double x = (double)a.x - b.x, z = (double)a.z - b.z;
            return x * x + z * z <= (double)radius * radius;
        }
    }
}
