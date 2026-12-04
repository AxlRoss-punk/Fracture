using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Physics
{
    /// <summary>Puente autoritativo compartido. Sin Update/FixedUpdate y sin AddForce adicional.</summary>
    public sealed class WindSimulation : IDisposable
    {
        private sealed class Entry
        {
            public WindBody Body;
            public Action Cancel;
            public ulong Epoch;
        }
        private readonly struct Intent
        {
            public readonly WindCommand Command;
            public readonly Vector3 Origin, Forward;
            public Intent(WindCommand command, Vector3 origin, Vector3 forward)
            { Command = command; Origin = origin; Forward = forward; }
        }
        private readonly WindSceneConfig _config;
        private readonly WindSettings _settings;
        private readonly SortedDictionary<int, Entry> _bodies = new SortedDictionary<int, Entry>();
        private readonly List<Intent> _pending = new List<Intent>();
        private readonly List<WindResolution> _results = new List<WindResolution>();
        private readonly List<WindMotion> _motions = new List<WindMotion>();
        private bool _disposed;
        private ulong _bodyEpoch;
        public WindRules Rules { get; }
        public bool IsAvailable => !_disposed && _config && WindSceneConfig.FindFor(_config.gameObject.scene) == _config
            && _settings.Equals(_config.Data.Settings);
        public event Action<WindResolution> Resolved;
        public event Action StateChanged;
        public WindSimulation(WindSceneConfig config, ulong epoch = 1)
        {
            if (!config || WindSceneConfig.FindFor(config.gameObject.scene) != config)
                throw new ArgumentException("Escena sin configuración única de viento.");
            _config = config; _settings = config.Data.Settings; Rules = new WindRules(_settings, epoch);
        }
        public void Register(int id, WindBody body, bool runnerOwned = false)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(WindSimulation));
            if (id <= 0 || !body || (!runnerOwned && body.gameObject.scene != _config.gameObject.scene))
                throw new ArgumentException("Registro de viento inválido.");
            if (_bodies.TryGetValue(id, out var old))
            { if (old.Body == body) return; throw new ArgumentException("ID de viento repetido."); }
            foreach (var entry in _bodies.Values) if (entry.Body == body) throw new ArgumentException("Pieza de viento repetida.");
            var added = new Entry { Body = body, Epoch = checked(++_bodyEpoch) };
            added.Cancel = () => { added.Epoch = checked(++_bodyEpoch); Rules.CancelBody(id); StateChanged?.Invoke(); };
            _bodies.Add(id, added);
            body.Invalidated += added.Cancel;
        }
        public void Unregister(int id)
        {
            if (_bodies.TryGetValue(id, out var entry))
            {
                if (entry.Body) { entry.Body.Invalidated -= entry.Cancel; entry.Body.Invalidate(); }
                _bodies.Remove(id);
            }
            Rules.CancelBody(id); StateChanged?.Invoke();
        }
        public bool TryQuery(Vector3 origin, Vector3 forward, out int id, out ulong epoch, out WindReason reason)
        {
            id = 0; epoch = 0; reason = WindReason.Unavailable;
            if (!IsAvailable) return false;
            if (!WindSettings.Finite(origin)) { reason = WindReason.Invalid; return false; }
            if (!WindRules.TryDirection(forward, out _))
            { reason = WindReason.InvalidDirection; return false; }
            if (!UnityEngine.Physics.Raycast(origin, forward, out var hit, Mathf.Infinity,
                _config.RayLayers, QueryTriggerInteraction.Ignore)) { reason = WindReason.NoTarget; return false; }
            if (hit.distance > _settings.Range) { reason = WindReason.OutOfRange; return false; }
            var body = hit.rigidbody ? hit.rigidbody.GetComponent<WindBody>() : null;
            if (!body) { reason = hit.rigidbody ? WindReason.NotAffectable : WindReason.Blocked; return false; }
            foreach (var pair in _bodies)
                if (pair.Value.Body == body)
                {
                    if (body.IsCaptured) { reason = WindReason.Captured; return false; }
                    if (body.ReturnPending) { reason = WindReason.ResetInProgress; return false; }
                    if (!body.IsAvailable) { reason = WindReason.NotAffectable; return false; }
                    if (!WindSettings.Positive(body.Body.mass)) { reason = WindReason.Invalid; return false; }
                    if (body.Body.mass > _settings.MaxMass) { reason = WindReason.ExcessiveMass; return false; }
                    id = pair.Key; epoch = pair.Value.Epoch; reason = WindReason.Accepted; return true;
                }
            reason = WindReason.NotAffectable; return false;
        }
        public void Enqueue(int player, ulong sequence, ulong epoch, ulong generation, Vector3 origin, Vector3 forward,
            CampaignActionContext context = default)
        {
            if (_disposed) return;
            TryQuery(origin, forward, out int target, out ulong targetEpoch, out var reason);
            _pending.Add(new Intent(new WindCommand(player, sequence, epoch, generation,
                target, targetEpoch, forward, reason, context), origin, forward));
        }
        public bool Step(ulong tick, float delta)
        {
            if (!IsAvailable) { Dispose(); return false; }
            var commands = new List<WindCommand>();
            foreach (var intent in _pending)
            {
                var c = intent.Command;
                var reason = c.QueryReason;
                if (reason == WindReason.Accepted)
                {
                    TryQuery(intent.Origin, intent.Forward, out int target, out ulong epoch, out reason);
                    if (reason == WindReason.Accepted && (target != c.Target || epoch != c.TargetEpoch)) reason = WindReason.Obsolete;
                }
                commands.Add(new WindCommand(c.Player, c.Sequence, c.Epoch, c.PlayerGeneration,
                    c.Target, c.TargetEpoch, c.Direction, reason, c.Context));
            }
            var samples = new List<WindBodySample>();
            foreach (var pair in _bodies)
            {
                var body = pair.Value.Body;
                if (!body || !body.IsAvailable) { Rules.CancelBody(pair.Key); continue; }
                if (!WindSettings.Finite(body.Body.linearVelocity) || !WindSettings.Positive(body.Body.mass)) return false;
                samples.Add(new WindBodySample(pair.Key, pair.Value.Epoch, body.Body.linearVelocity, body.Body.mass));
            }
            if (!Rules.Step(tick, delta, commands, samples, _results, _motions)) return false;
            _pending.Clear();
            foreach (var motion in _motions)
            {
                var entry = _bodies[motion.Id];
                var body = entry.Body;
                if (!body || !body.IsAvailable || entry.Epoch != motion.TargetEpoch) continue;
                // Una única escritura de Δv ya integrado por las reglas, antes del paso magnético.
                body.Body.linearVelocity = motion.Velocity; body.Body.WakeUp();
            }
            StateChanged?.Invoke();
            foreach (var result in _results) Resolved?.Invoke(result);
            return true;
        }
        /// <summary>Revisión B6: el área de granada filtra por esto antes de limitar a un cuerpo.</summary>
        public bool AcceptsGrenade(WindBody body)
            => IsAvailable && body && body.IsAvailable && !body.IsCaptured && !body.ReturnPending && body.Body.mass <= _settings.MaxMass
                && Registered(body);
        private bool Registered(WindBody body)
        { foreach (var entry in _bodies.Values) if (entry.Body == body) return true; return false; }
        public bool ApplyGrenade(WindBody body, PlayerId player, Vector3 direction, in SimulationStep step)
        {
            if (!AcceptsGrenade(body) || player.Value > int.MaxValue) return false;
            foreach (var pair in _bodies) if (pair.Value.Body == body)
            {
                bool result = Rules.TryGrenadeCurrent((int)player.Value, pair.Key, pair.Value.Epoch, direction, step.Tick, step.DeltaTime);
                if (result) StateChanged?.Invoke(); return result;
            }
            return false;
        }
        public void Reset(ulong epoch)
        {
            Rules.Reset(epoch); _pending.Clear(); StateChanged?.Invoke();
        }
        public WindCaptureSample CaptureSample(WindBody body, ulong tick)
        {
            if (!IsAvailable || !body || !body.IsAvailable) return default;
            foreach (var pair in _bodies)
                if (pair.Value.Body == body && Rules.TryGetAcceleration(pair.Key, pair.Value.Epoch, tick, out var acceleration))
                    return new WindCaptureSample(body.Manipulable.Id, body.Epoch, tick, acceleration);
            return default;
        }
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true; _pending.Clear();
            foreach (var entry in _bodies.Values) if (entry.Body) entry.Body.Invalidated -= entry.Cancel;
            _bodies.Clear(); Rules.Reset(checked(Rules.Epoch + 1)); StateChanged?.Invoke();
        }
    }
}
