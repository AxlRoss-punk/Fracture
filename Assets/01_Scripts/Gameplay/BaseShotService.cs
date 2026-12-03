using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    /// <summary>Disparo gratuito y sin daño. Consume cada secuencia incluso durante recarga.</summary>
    public sealed class BaseShotService
    {
        private readonly CampaignRuntimePorts _scope;
        private readonly IBaseShotWorld _world;
        private readonly BaseShotSettings _settings;
        private readonly PlayerId _player;
        private ulong _generation, _sequence, _epoch, _lastTick;
        private bool _hasStep;
        private double _readyAt, _lastTime;
        public event Action<BaseShotResult, Vector3> Resolved;
        public BaseShotService(CampaignRuntimePorts scope, PlayerId player, IBaseShotWorld world, BaseShotSettings settings)
        {
            if (scope == null || !player.IsValid || world == null || settings.Range <= 0f) throw new ArgumentException("Disparo base sin configurar.");
            _scope = scope; _player = player; _world = world; _settings = settings;
        }
        public BaseShotResult Fire(in CampaignActionContext context, ulong generation, bool active,
            Vector3 origin, Vector3 forward, in SimulationStep step)
        {
            BaseShotResult Reject(BaseShotReason reason) => new BaseShotResult(reason);
            if (!_scope.Profile.Uses(CampaignSystems.BossPermissions) || !active) return Reject(BaseShotReason.Inactive);
            if (!_scope.Accepts(context, _player, generation) || step.DeltaTime <= 0f) return Reject(BaseShotReason.Obsolete);
            if (_epoch != context.WorldEpoch) { _epoch = context.WorldEpoch; _generation = _sequence = 0; _readyAt = _lastTime = 0; _hasStep = false; }
            if (generation < _generation || step.Time < _lastTime || (_hasStep && step.Tick < _lastTick)) return Reject(BaseShotReason.Obsolete);
            if (generation != _generation) { _generation = generation; _sequence = 0; }
            if (context.Command.Sequence <= _sequence) return Reject(BaseShotReason.Obsolete);
            _sequence = context.Command.Sequence; _lastTime = step.Time; _lastTick = step.Tick; _hasStep = true;
            if (!Finite(origin) || !Finite(forward) || forward.sqrMagnitude < .5f) return Reject(BaseShotReason.Invalid);
            if (step.Time + 1e-6 < _readyAt) return Reject(BaseShotReason.Cooldown);
            _readyAt = step.Time + _settings.Interval;
            var result = _world.Fire(origin, forward.normalized, _settings, context, step);
            Resolved?.Invoke(result, origin); return result;
        }
        private static bool Finite(Vector3 v) => !float.IsNaN(v.sqrMagnitude) && !float.IsInfinity(v.sqrMagnitude);
    }
}
