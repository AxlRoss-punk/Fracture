using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Physics
{
    public readonly struct MagneticCommand
    {
        public readonly int Player, Target;
        public readonly ulong Sequence;
        public readonly MagneticAction Action;
        public readonly MagneticPolarity Polarity;
        public readonly CampaignActionContext Context;
        public MagneticCommand(int player, ulong sequence, int target, MagneticAction action,
            MagneticPolarity polarity = MagneticPolarity.Positive, CampaignActionContext context = default)
        { Player = player; Sequence = sequence; Target = target; Action = action; Polarity = polarity; Context = context; }
    }

    public readonly struct MagneticResolution
    {
        public readonly MagneticCommand Command;
        public readonly MagneticReason Reason;
        public MagneticResolution(MagneticCommand command, MagneticReason reason)
        { Command = command; Reason = reason; }
    }

    public readonly struct MagneticBodySample
    {
        public readonly int Id;
        public readonly Vector3 Position, Velocity;
        public readonly float Mass;
        public readonly bool HasAlteredGravity;
        public readonly EntityId Entity;
        public readonly ulong Generation;
        public readonly WindCaptureSample Wind;
        public MagneticBodySample(int id, Vector3 position, Vector3 velocity, float mass,
            GravityEffectState gravity = default, double simulationTime = 0d,
            EntityId entity = default, ulong generation = 0, WindCaptureSample wind = default)
        {
            if (id <= 0 || !Finite(position) || !Finite(velocity) || mass <= 0f || float.IsInfinity(mass)
                || float.IsNaN(mass)) throw new ArgumentException("Muestra magnética inválida.");
            Id = id; Position = position; Velocity = velocity; Mass = mass;
            // IsActive puede preceder a la limpieza física del efecto: el límite temporal es estricto.
            HasAlteredGravity = gravity.IsActive && gravity.ExpiresAt > simulationTime;
            Entity = entity; Generation = generation; Wind = wind;
        }
        private static bool Finite(Vector3 v) => !float.IsNaN(v.sqrMagnitude) && !float.IsInfinity(v.sqrMagnitude);
    }

    public readonly struct MagneticMotion
    {
        public readonly int Id;
        public readonly Vector3 Force, Velocity;
        public MagneticMotion(int id, Vector3 force, Vector3 velocity)
        { Id = id; Force = force; Velocity = velocity; }
    }

    /// <summary>
    /// Una instancia por mundo/equipo. Orden estable de comandos y cuerpos; no consulta tiempo real,
    /// objetos Unity ni física. Determinista para las mismas muestras y ticks (PhysX no lo es entre pares).
    /// </summary>
    public sealed class MagnetismRules
    {
        public IActionBudget Budget { get; set; }
        private readonly MagnetismSettings _settings;
        private readonly bool _captureRequiresAlteredGravity;
        private readonly WindCaptureSettings? _windCapture;
        private readonly bool _latchAccess;
        private bool _accessEnabled;
        public bool CaptureRejectedForWind { get; private set; }
        public event Action<ulong> AccessValidated;
        private readonly SortedDictionary<int, MagneticPolarity> _charges = new SortedDictionary<int, MagneticPolarity>();
        private readonly Dictionary<int, ulong> _sequences = new Dictionary<int, ulong>();
        private readonly Dictionary<int, SentinelAdhesionRules> _sentinels = new Dictionary<int, SentinelAdhesionRules>();
        private float _adhesionDelta;
        private bool _hasAdhesionTick;
        private ulong _adhesionTick;
        private bool _hasTick, _hasBatch;
        private ulong _tick, _batchTick;
        private int _latched;
        public int PairsEvaluated { get; private set; }
        public MagnetismState State
        {
            get
            {
                int positive = 0, negative = 0;
                foreach (var entry in _charges)
                { if (entry.Value == MagneticPolarity.Positive) ++positive; else ++negative; }
                return new MagnetismState(positive, negative, _settings.ChargesPerSign, _latched,
                    accessEnabled: _accessEnabled, captureNeedsWind: CaptureRejectedForWind);
            }
        }
        public MagnetismRules(MagnetismSettings settings, bool captureRequiresAlteredGravity = false,
            WindCaptureSettings? windCapture = null, bool latchAccess = false)
        {
            // También rechaza default(MagnetismSettings).
            _settings = new MagnetismSettings(settings.Range, settings.Radius, settings.PairForce,
                settings.MaxForce, settings.MaxSpeed, settings.ChargesPerSign, settings.CaptureRadius, settings.CaptureSpeed);
            _captureRequiresAlteredGravity = captureRequiresAlteredGravity;
            if (windCapture.HasValue && !windCapture.Value.IsValid) throw new ArgumentException("Datos de captura inválidos.");
            if ((windCapture.HasValue && captureRequiresAlteredGravity) || (latchAccess && !windCapture.HasValue))
                throw new ArgumentException("N3 requiere viento y N2-R1 apagada; el enclavamiento requiere N3-R1.");
            _windCapture = windCapture; _latchAccess = latchAccess;
        }
        public MagneticPolarity Polarity(int id) => _charges.TryGetValue(id, out var sign) ? sign : MagneticPolarity.None;

        /// <summary>B6: la explosión ya fue aceptada por su autoridad. Conserva cupos y captura, sin energía ni actores.</summary>
        public bool TryGrenadeCharge(int id, MagneticPolarity sign)
        {
            if (id <= 0 || !IsSign(sign) || _sentinels.ContainsKey(id) || Polarity(id) == sign) return false;
            int used = sign == MagneticPolarity.Positive ? State.Positive : State.Negative;
            if (used >= _settings.ChargesPerSign) return false;
            // Revisión B6: igual que el disparo, cambiar de signo respeta el cupo del signo nuevo y suelta la pieza capturada.
            _charges[id] = sign; if (_latched == id) _latched = 0; return true;
        }

        public SentinelAdhesionRules Adhesion(int id) => _sentinels.TryGetValue(id, out var state) ? state : null;
        public void RegisterSentinel(int id, float seconds, float immunitySeconds)
        {
            if (id <= 0 || _sentinels.ContainsKey(id) || _charges.ContainsKey(id))
                throw new ArgumentException("ID de adhesión repetido/inválido.");
            _sentinels.Add(id, new SentinelAdhesionRules(seconds, immunitySeconds));
        }
        public void UnregisterSentinel(int id) { Forget(id); _sentinels.Remove(id); }
        public void CancelAdhesion(int id, AdhesionRelease reason = AdhesionRelease.Unavailable)
        {
            if (_sentinels.TryGetValue(id, out var state))
            { if (reason == AdhesionRelease.Neutralized) state.Neutralize(); else state.RequestRelease(); }
            Forget(id);
        }
        public void AdvanceAdhesions(ulong tick, float delta)
        {
            if (!WindSettings.Positive(delta)) throw new ArgumentException("Paso inválido.");
            if (_hasAdhesionTick && tick <= _adhesionTick) return;
            _hasAdhesionTick = true; _adhesionTick = tick;
            _adhesionDelta = delta;
            foreach (var pair in _sentinels)
            {
                pair.Value.Advance(tick, delta);
                if (!pair.Value.IsAdhered) Forget(pair.Key);
            }
        }

        public void Forget(int id)
        { _charges.Remove(id); if (_latched == id) _latched = 0; }

        /// <summary>Reinicio explícito: libera el mecanismo y las cargas, conserva deduplicación y reloj.</summary>
        public void Reset()
        {
            _charges.Clear(); _latched = 0;
            CaptureRejectedForWind = false;
            foreach (var state in _sentinels.Values) state.Reset();
        }
        /// <summary>Solo R completo/sesión nueva borra N3-R2. Backspace utiliza Reset.</summary>
        public void ResetMission() { Reset(); _accessEnabled = false; }
        /// <summary>Restauración lógica explícita, sin recompensas ni AccessValidated histórico.</summary>
        public void RestoreCapture(int body, MagneticPolarity sign)
        {
            if (body <= 0 || !IsSign(sign)) throw new ArgumentException("Captura canónica inválida.");
            ResetMission(); _charges[body] = sign; _latched = body; _accessEnabled = true;
        }

        /// <summary>El host llama una vez al cerrar el tick. Menor PlayerId gana la última plaza.
        /// Reinicio tiene prioridad sobre disparos del mismo tick; ningún disparo viejo recarga el mundo.</summary>
        public void ResolveBatch(ulong tick, IList<MagneticCommand> commands, ISet<int> availableBodies,
            List<MagneticResolution> results)
        {
            if (commands == null || availableBodies == null || results == null) throw new ArgumentNullException();
            results.Clear();
            var ordered = new List<MagneticCommand>(commands);
            ordered.Sort(CompareCommands);
            bool obsolete = _hasBatch && tick <= _batchTick;
            if (!obsolete) { _hasBatch = true; _batchTick = tick; }
            bool reset = false;
            foreach (var c in ordered)
                if (c.Action == MagneticAction.Reset && ValidIdentity(c)
                    && (!_sequences.TryGetValue(c.Player, out ulong last) || c.Sequence > last)) reset = true;
            foreach (var c in ordered)
            {
                MagneticReason reason;
                if (obsolete) reason = MagneticReason.Duplicate;
                else if (!ValidIdentity(c)) reason = MagneticReason.Invalid;
                else if (_sequences.TryGetValue(c.Player, out ulong last) && c.Sequence <= last) reason = MagneticReason.Duplicate;
                else
                {
                    _sequences[c.Player] = c.Sequence; // también consumir rechazos
                    if (reset && c.Action != MagneticAction.Reset) reason = MagneticReason.ResetInProgress;
                    else if (c.Action == MagneticAction.Reset) { Reset(); reason = MagneticReason.Accepted; }
                    else if (!availableBodies.Contains(c.Target)) reason = MagneticReason.NotMetal;
                    else reason = Apply(c, tick);
                }
                results.Add(new MagneticResolution(c, reason));
            }
        }

        private MagneticReason Apply(MagneticCommand command, ulong tick)
        {
            MagneticPolarity old = Polarity(command.Target);
            if (command.Action == MagneticAction.Remove)
            {
                if (old == MagneticPolarity.None) return MagneticReason.NotCharged;
                Adhesion(command.Target)?.Release(tick, _adhesionDelta);
                Forget(command.Target);
                return MagneticReason.Accepted;
            }
            if (command.Action != MagneticAction.Charge || !IsSign(command.Polarity)) return MagneticReason.Invalid;
            var adhesion = Adhesion(command.Target);
            if (adhesion != null)
            {
                var reason = adhesion.CanAdhere(tick);
                if (reason != MagneticReason.Accepted) return reason;
                if (!_hasAdhesionTick || _adhesionTick != tick) return MagneticReason.Unavailable;
            }
            if (old == command.Polarity) return MagneticReason.AlreadyCharged;
            int used = command.Polarity == MagneticPolarity.Positive ? State.Positive : State.Negative;
            if (used >= _settings.ChargesPerSign) return MagneticReason.ChargeLimit;
            ActionBudgetReservation reservation = default;
            if (Budget != null && (!command.Context.IsValid || command.Context.Command.Player.Value != (ulong)command.Player)) return MagneticReason.Invalid;
            if (Budget != null && !Budget.TryReserve(command.Context, AbilityKind.Magnetism, out reservation)) return MagneticReason.InsufficientResource;
            if (Budget != null && (!reservation.IsValid || !reservation.Context.Equals(command.Context)))
            { Budget.Cancel(reservation); return MagneticReason.Invalid; }
            bool accepted = false;
            try
            {
                adhesion?.Adhere(command.Polarity, tick, _adhesionDelta);
                _charges[command.Target] = command.Polarity;
                if (_latched == command.Target) _latched = 0; // cambiar signo suelta la pieza
                Budget?.Commit(reservation); accepted = true;
            }
            finally { if (!accepted) Budget?.Cancel(reservation); }
            return MagneticReason.Accepted;
        }

        /// <summary>Parejas i&lt;j más una pareja por cuerpo/anclaje. Devuelve velocidades finales acotadas.
        /// La gravedad, si se exige, solo valida el inicio; una captura válida persiste sin ella.</summary>
        public bool Step(ulong tick, float delta, IList<MagneticBodySample> bodies, Vector3 anchor,
            MagneticPolarity anchorSign, List<MagneticMotion> motions, ISet<int> captureCandidates = null)
        {
            if (motions == null || bodies == null) throw new ArgumentNullException();
            motions.Clear();
            if (_hasTick && tick <= _tick) return false;
            if (delta <= 0f || float.IsNaN(delta) || float.IsInfinity(delta) || !IsSign(anchorSign)
                || float.IsNaN(anchor.sqrMagnitude) || float.IsInfinity(anchor.sqrMagnitude)) return false;
            var sorted = new List<MagneticBodySample>(bodies);
            sorted.Sort((a, b) => a.Id.CompareTo(b.Id));
            var present = new HashSet<int>();
            foreach (var b in sorted) if (b.Id <= 0 || b.Mass <= 0 || !present.Add(b.Id))
                throw new ArgumentException("Cuerpos inválidos/repetidos.");
            _hasTick = true; _tick = tick; PairsEvaluated = 0; CaptureRejectedForWind = false;
            var missing = new List<int>();
            foreach (var c in _charges) if (!present.Contains(c.Key) && !_sentinels.ContainsKey(c.Key)) missing.Add(c.Key);
            foreach (int id in missing) Forget(id);
            if (_latched != 0 && !Opposite(Polarity(_latched), anchorSign)) _latched = 0;
            var forces = new Vector3[sorted.Count];
            for (int i = 0; i < sorted.Count; ++i)
            {
                var a = sorted[i];
                if (_sentinels.ContainsKey(a.Id)) continue; // Ni fuerzas ni receptor, incluso ante una muestra errónea.
                MagneticPolarity signA = Polarity(a.Id);
                if (!IsSign(signA)) continue;
                if (_latched == 0 && (captureCandidates == null || captureCandidates.Contains(a.Id)) && Opposite(signA, anchorSign)
                    && (!_captureRequiresAlteredGravity || a.HasAlteredGravity)
                    && Vector3.Distance(a.Position, anchor) <= _settings.CaptureRadius
                    && a.Velocity.magnitude <= _settings.CaptureSpeed)
                {
                    if (_windCapture.HasValue && !_windCapture.Value.Accepts(a, anchor, tick)) CaptureRejectedForWind = true;
                    else
                    {
                        _latched = a.Id; CaptureRejectedForWind = false;
                        if (_latchAccess && !_accessEnabled) { _accessEnabled = true; AccessValidated?.Invoke(tick); }
                    }
                }
                forces[i] += Pair(a.Position, signA, anchor, anchorSign);
                for (int j = i + 1; j < sorted.Count; ++j)
                {
                    if (_sentinels.ContainsKey(sorted[j].Id)) continue;
                    MagneticPolarity signB = Polarity(sorted[j].Id);
                    if (!IsSign(signB)) continue;
                    Vector3 force = Pair(a.Position, signA, sorted[j].Position, signB);
                    forces[i] += force;
                    forces[j] -= force;
                }
            }
            for (int i = 0; i < sorted.Count; ++i)
            {
                var body = sorted[i];
                if (_sentinels.ContainsKey(body.Id)) continue;
                if (!IsSign(Polarity(body.Id))) continue;
                Vector3 force = Vector3.ClampMagnitude(forces[i], _settings.MaxForce);
                Vector3 velocity = body.Id == _latched ? Vector3.zero
                    : Vector3.ClampMagnitude(body.Velocity + force / body.Mass * delta, _settings.MaxSpeed);
                motions.Add(new MagneticMotion(body.Id, force, velocity));
            }
            return true;
        }

        private Vector3 Pair(Vector3 a, MagneticPolarity signA, Vector3 b, MagneticPolarity signB)
        {
            Vector3 offset = b - a;
            float distance = offset.magnitude;
            if (distance >= _settings.Radius || distance < 0.0001f) return Vector3.zero;
            ++PairsEvaluated;
            float direction = signA == signB ? -1f : 1f;
            return offset / distance * (direction * _settings.PairForce * (1f - distance / _settings.Radius));
        }
        public static bool IsSign(MagneticPolarity sign) => sign == MagneticPolarity.Positive || sign == MagneticPolarity.Negative;
        private static bool Opposite(MagneticPolarity a, MagneticPolarity b) => IsSign(a) && IsSign(b) && a != b;
        private static bool ValidIdentity(MagneticCommand c) => c.Player > 0 && c.Sequence > 0;
        private static int CompareCommands(MagneticCommand a, MagneticCommand b)
        {
            int result = a.Player.CompareTo(b.Player);
            if (result == 0) result = a.Sequence.CompareTo(b.Sequence);
            if (result == 0) result = a.Action.CompareTo(b.Action);
            if (result == 0) result = a.Target.CompareTo(b.Target);
            return result != 0 ? result : a.Polarity.CompareTo(b.Polarity);
        }
    }
}
