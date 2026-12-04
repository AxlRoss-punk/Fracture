using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Physics
{
    public readonly struct WindBodySample
    {
        public readonly int Id;
        public readonly ulong Epoch;
        public readonly Vector3 Velocity;
        public readonly float Mass;
        public readonly bool Captured;
        public WindBodySample(int id, ulong epoch, Vector3 velocity, float mass, bool captured = false)
        {
            if (id <= 0 || epoch == 0 || !WindSettings.Finite(velocity) || !WindSettings.Positive(mass))
                throw new ArgumentException("Muestra de viento inválida.");
            Id = id; Epoch = epoch; Velocity = velocity; Mass = mass; Captured = captured;
        }
        public bool IsValid => Id > 0 && Epoch > 0 && WindSettings.Finite(Velocity) && WindSettings.Positive(Mass);
    }

    public readonly struct WindMotion
    {
        public readonly int Id;
        public readonly ulong TargetEpoch;
        public readonly Vector3 Acceleration, Velocity;
        public WindMotion(int id, ulong targetEpoch, Vector3 acceleration, Vector3 velocity)
        { Id = id; TargetEpoch = targetEpoch; Acceleration = acceleration; Velocity = velocity; }
    }

    /// <summary>Un lote cerrado y una integración por paso. Sin PhysX, objetos Unity ni reloj de pared.</summary>
    public sealed class WindRules
    {
        public IActionBudget Budget { get; set; }
        private readonly WindSettings _settings;
        private readonly List<WindCurrentSnapshot> _currents = new List<WindCurrentSnapshot>();
        private readonly Dictionary<int, ulong> _generations = new Dictionary<int, ulong>();
        private readonly Dictionary<int, ulong> _sequences = new Dictionary<int, ulong>();
        private readonly Dictionary<int, ulong> _ready = new Dictionary<int, ulong>();
        private bool _hasTick;
        private ulong _tick, _effect;
        private float _delta;
        public ulong Epoch { get; private set; }
        public WindCurrentSnapshot[] Currents => _currents.ToArray();

        /// <summary>B6: corriente normal con dueño y cupos existentes; no cobra energía ni altera cooldown.</summary>
        public bool TryGrenadeCurrent(int player, int target, ulong targetEpoch, Vector3 direction, ulong tick, float delta)
        {
            if (player <= 0 || target <= 0 || targetEpoch == 0 || !TryDirection(direction, out direction) || !WindSettings.Positive(delta)) return false;
            _currents.RemoveAll(c => tick >= c.EndTick);
            int used = 0; foreach (var c in _currents) if (c.Player == player) ++used;
            if (used >= _settings.CurrentsPerPlayer || _currents.Count >= _settings.TeamCapacity) return false;
            ulong duration = WindSettings.SecondsToTicks(_settings.Duration, delta);
            if (tick > ulong.MaxValue - duration || _effect == ulong.MaxValue) return false;
            _currents.Add(new WindCurrentSnapshot(++_effect, Epoch, player, target, targetEpoch, direction, tick, tick + duration));
            return true;
        }
        public WindRules(WindSettings settings, ulong epoch = 1)
        {
            _settings = new WindSettings(settings.Range, settings.MaxMass, settings.Acceleration, settings.Duration,
                settings.Cooldown, settings.MaxAcceleration, settings.MaxHorizontalSpeed,
                settings.CurrentsPerPlayer, settings.TeamCapacity, settings.SelectionBinding);
            if (epoch == 0) throw new ArgumentException("Época inválida.");
            Epoch = epoch;
        }
        public void SetPlayerGeneration(int player, ulong generation)
        {
            if (player <= 0 || generation == 0) throw new ArgumentException("Jugador o vida inválidos.");
            if (_generations.TryGetValue(player, out var old) && generation < old)
                throw new ArgumentException("La vida no puede retroceder.");
            // Derribo/reentrada no borra recargas, deduplicación ni corrientes aceptadas.
            _generations[player] = generation;
        }
        public void CancelBody(int id) => _currents.RemoveAll(c => c.Target == id);
        /// <summary>Resultante vigente de este mismo paso, identidad y generación; también tras una cancelación.</summary>
        public bool TryGetAcceleration(int target, ulong targetEpoch, ulong tick, out Vector3 acceleration)
        {
            acceleration = Vector3.zero;
            if (!_hasTick || tick != _tick || target <= 0 || targetEpoch == 0) return false;
            bool active = Resultant(target, targetEpoch, tick, out double x, out double z);
            acceleration = new Vector3((float)x, 0, (float)z);
            return active;
        }
        private bool Resultant(int target, ulong targetEpoch, ulong tick, out double x, out double z)
        {
            x = z = 0;
            bool active = false;
            foreach (var current in _currents)
                if (current.Epoch == Epoch && current.Target == target && current.TargetEpoch == targetEpoch
                    && tick >= current.StartTick && tick < current.EndTick)
                {
                    x += current.Direction.x * (double)_settings.Acceleration;
                    z += current.Direction.z * (double)_settings.Acceleration; active = true;
                }
            ClampHorizontal(ref x, ref z, _settings.MaxAcceleration);
            return active;
        }
        public void Reset(ulong epoch)
        {
            if (epoch <= Epoch) throw new ArgumentException("El reinicio requiere una época nueva.");
            Epoch = epoch; _currents.Clear(); _ready.Clear(); _sequences.Clear(); _generations.Clear();
            _hasTick = false; _tick = _effect = 0; _delta = 0;
        }
        public WindPlayerSnapshot PlayerState(int player)
            => new WindPlayerSnapshot(player, Epoch, _tick, _ready.TryGetValue(player, out var ready) ? ready : 0,
                _delta, _settings.Cooldown, _currents.Count, _settings.TeamCapacity);

        /// <summary>Un dato inválido no consume el paso. El delta debe permanecer fijo dentro de la época.</summary>
        public bool Step(ulong tick, float delta, IList<WindCommand> commands, IList<WindBodySample> bodies,
            List<WindResolution> results, List<WindMotion> motions, bool resetting = false)
        {
            if (commands == null || bodies == null || results == null || motions == null) throw new ArgumentNullException();
            results.Clear(); motions.Clear();
            if ((_hasTick && tick <= _tick) || !WindSettings.Positive(delta) || (_hasTick && delta != _delta)) return false;
            ulong duration, cooldown;
            try { duration = WindSettings.SecondsToTicks(_settings.Duration, delta); cooldown = WindSettings.SecondsToTicks(_settings.Cooldown, delta); }
            catch (ArgumentException) { return false; }
            if (tick > ulong.MaxValue - Math.Max(duration, cooldown)) return false;
            var samples = new SortedDictionary<int, WindBodySample>();
            foreach (var b in bodies)
            {
                if (!b.IsValid || samples.ContainsKey(b.Id)) return false;
                samples.Add(b.Id, b);
            }
            var ordered = new List<WindCommand>(commands);
            ordered.Sort(Compare);
            _tick = tick; _delta = delta; _hasTick = true;
            _currents.RemoveAll(c => tick >= c.EndTick || !samples.TryGetValue(c.Target, out var b)
                || b.Epoch != c.TargetEpoch || b.Captured || b.Mass > _settings.MaxMass);
            if (resetting) _currents.Clear();
            foreach (var c in ordered)
            {
                WindReason reason = Resolve(c, samples, duration, cooldown, resetting);
                results.Add(new WindResolution(c, reason));
            }
            foreach (var pair in samples)
            {
                var b = pair.Value;
                // La captura y la integración consultan la misma resultante, conservando la suma en double.
                if (!Resultant(b.Id, b.Epoch, tick, out double accelerationX, out double accelerationZ)) continue;
                var acceleration = new Vector3((float)accelerationX, 0, (float)accelerationZ);
                // Δv = a·Δt; la masa solo decide elegibilidad. Conservar ascenso/caída y velocidad al vencer.
                double velocityX = b.Velocity.x + accelerationX * delta;
                double velocityZ = b.Velocity.z + accelerationZ * delta;
                ClampHorizontal(ref velocityX, ref velocityZ, _settings.MaxHorizontalSpeed);
                motions.Add(new WindMotion(b.Id, b.Epoch, acceleration, new Vector3((float)velocityX, b.Velocity.y, (float)velocityZ)));
            }
            return true;
        }
        private WindReason Resolve(WindCommand c, SortedDictionary<int, WindBodySample> samples,
            ulong duration, ulong cooldown, bool resetting)
        {
            if (c.Player <= 0 || c.Sequence == 0) return WindReason.Invalid;
            if (c.Epoch != Epoch || !_generations.TryGetValue(c.Player, out var generation)
                || c.PlayerGeneration != generation) return WindReason.Obsolete;
            if (_sequences.TryGetValue(c.Player, out var last) && c.Sequence <= last) return WindReason.Duplicate;
            _sequences[c.Player] = c.Sequence;
            if (resetting) return WindReason.ResetInProgress;
            if (c.QueryReason != WindReason.Accepted) return c.QueryReason;
            if (c.Target <= 0 || c.TargetEpoch == 0) return WindReason.Invalid;
            if (!samples.TryGetValue(c.Target, out var body)) return WindReason.NotAffectable;
            if (body.Epoch != c.TargetEpoch) return WindReason.Obsolete;
            if (body.Captured) return WindReason.Captured;
            if (body.Mass > _settings.MaxMass) return WindReason.ExcessiveMass;
            if (!TryDirection(c.Direction, out var direction)) return WindReason.InvalidDirection;
            if (_ready.TryGetValue(c.Player, out var ready) && _tick < ready) return WindReason.Cooldown;
            int used = 0;
            foreach (var current in _currents) if (current.Player == c.Player) ++used;
            if (used >= _settings.CurrentsPerPlayer) return WindReason.PlayerLimit;
            if (_currents.Count >= _settings.TeamCapacity) return WindReason.TeamLimit;
            ActionBudgetReservation reservation = default;
            if (Budget != null && (!c.Context.IsValid || c.Context.Command.Player.Value != (ulong)c.Player)) return WindReason.Invalid;
            if (Budget != null && !Budget.TryReserve(c.Context, AbilityKind.Wind, out reservation)) return WindReason.InsufficientResource;
            if (Budget != null && (!reservation.IsValid || !reservation.Context.Equals(c.Context)))
            { Budget.Cancel(reservation); return WindReason.Invalid; }
            bool accepted = false;
            try
            {
                _currents.Add(new WindCurrentSnapshot(checked(++_effect), Epoch, c.Player, c.Target,
                    c.TargetEpoch, direction, _tick, _tick + duration));
                _ready[c.Player] = _tick + cooldown;
                Budget?.Commit(reservation); accepted = true;
            }
            finally { if (!accepted) Budget?.Cancel(reservation); }
            return WindReason.Accepted;
        }
        public static bool TryDirection(Vector3 aim, out Vector3 direction)
        {
            direction = Vector3.zero;
            if (!WindSettings.Finite(aim)) return false;
            var horizontal = new Vector3(aim.x, 0, aim.z);
            // Tolerancia numérica, no parámetro de balance.
            if (horizontal.sqrMagnitude < 0.000001f) return false;
            direction = horizontal.normalized; return true;
        }
        private static void ClampHorizontal(ref double x, ref double z, double maximum)
        {
            double magnitude = Math.Sqrt(x * x + z * z);
            if (magnitude <= maximum) return;
            x *= maximum / magnitude; z *= maximum / magnitude;
        }
        private static int Compare(WindCommand a, WindCommand b)
        {
            int order = a.Player.CompareTo(b.Player);
            if (order == 0) order = a.Sequence.CompareTo(b.Sequence);
            if (order == 0) order = a.Epoch.CompareTo(b.Epoch);
            if (order == 0) order = a.PlayerGeneration.CompareTo(b.PlayerGeneration);
            if (order == 0) order = a.QueryReason.CompareTo(b.QueryReason);
            if (order == 0) order = a.Target.CompareTo(b.Target);
            if (order == 0) order = a.TargetEpoch.CompareTo(b.TargetEpoch);
            if (order == 0) order = a.Direction.x.CompareTo(b.Direction.x);
            if (order == 0) order = a.Direction.y.CompareTo(b.Direction.y);
            return order == 0 ? a.Direction.z.CompareTo(b.Direction.z) : order;
        }
    }
}
