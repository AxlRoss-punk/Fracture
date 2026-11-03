using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Physics
{
    /// <summary>Una instancia por sesión, propiedad de la composición. Nunca reutiliza IDs.</summary>
    public sealed class ManipulationRegistry : IDisposable
    {
        private readonly Dictionary<ManipulableBody, EntityId> _ids =
            new Dictionary<ManipulableBody, EntityId>();
        private ulong _lastId;
        private bool _disposed;
        private bool _hasStep;
        private ulong _lastTick;
        private double _lastTime;
        public event Action<BodyRecovered> BodyRecovered;

        /// <summary>Un paso por tick, elegido exclusivamente por el conductor de autoridad.</summary>
        public void Simulate(in SimulationStep step)
            => Simulate(step, null);

        public void Simulate(in SimulationStep step, Bounds? playableBounds)
        {
            if (_disposed || step.DeltaTime <= 0f
                || (_hasStep && (step.Tick <= _lastTick || step.Time < _lastTime)))
                return;
            _hasStep = true;
            _lastTick = step.Tick;
            _lastTime = step.Time;
            // Una baja/alta desde un oyente no invalida la enumeración ni simula una entidad nueva.
            var bodies = new List<ManipulableBody>(_ids.Keys);
            var recoveries = new List<BodyRecovered>();
            if (playableBounds.HasValue)
                UnityEngine.Physics.SyncTransforms();
            foreach (ManipulableBody body in bodies)
            {
                if (!body || !body.BelongsTo(this))
                    continue;
                BodyRecovered recovered = default;
                bool restored = playableBounds.HasValue
                    && body.SimulateRecovery(playableBounds.Value, step, out recovered);
                if (restored)
                    recoveries.Add(recovered);
                else
                    body.Simulate(step);
            }
            foreach (BodyRecovered recovered in recoveries)
                BodyRecovered?.Invoke(recovered);
        }

        public void RestoreAll()
        {
            foreach (ManipulableBody body in _ids.Keys)
                if (body)
                    body.RestoreGravity();
        }

        public EntityId Register(ManipulableBody body)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ManipulationRegistry));
            if (!body)
                throw new ArgumentNullException(nameof(body));
            if (_ids.TryGetValue(body, out EntityId id))
                return id;
            if (body.IsRegistered && !body.BelongsTo(this))
                throw new InvalidOperationException("El cuerpo ya pertenece a otra sesión.");
            id = new EntityId(checked(++_lastId));
            _ids.Add(body, id);
            body.Bind(this, id);
            return id;
        }

        public void Unregister(ManipulableBody body)
        {
            if (ReferenceEquals(body, null) || !_ids.Remove(body))
                return;
            body.Bind(null, default);
        }

        public void Dispose()
        {
            foreach (ManipulableBody body in _ids.Keys)
                if (body)
                    body.Bind(null, default);
            _ids.Clear();
            _disposed = true;
        }
    }
}
