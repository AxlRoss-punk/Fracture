using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Physics
{
    /// <summary>Adaptador Unity compartido: rayos, muestras y escritura del resultado puro. No tiene Update.</summary>
    public sealed class MagnetismSimulation : IDisposable
    {
        private sealed class Entry
        {
            public MagnetismBody Body;
            public Vector3 Position;
            public Quaternion Rotation;
        }
        private readonly MagnetismSceneConfig _config;
        private readonly Func<WindBody, ulong, WindCaptureSample> _readWind;
        private readonly SortedDictionary<int, Entry> _bodies = new SortedDictionary<int, Entry>();
        private sealed class SentinelEntry
        {
            public ISentinelAdhesionTarget Target;
            public Component Owner;
            public Action<AdhesionRelease> Cancel;
        }
        private readonly SortedDictionary<int, SentinelEntry> _sentinels = new SortedDictionary<int, SentinelEntry>();
        private SimulationStep _lastStep;
        private bool _hasStep;
        private readonly List<MagneticCommand> _pending = new List<MagneticCommand>();
        private readonly List<MagneticResolution> _results = new List<MagneticResolution>();
        private readonly List<MagneticBodySample> _samples = new List<MagneticBodySample>();
        private readonly List<MagneticMotion> _motions = new List<MagneticMotion>();
        public bool RecoveryPending { get; private set; }
        public MagnetismRules Rules { get; }
        public bool IsAvailable => _config && _config.IsConfigured;
        public event Action<MagneticResolution> Resolved;
        public event Action<MagnetismState> StateChanged;
        public MagnetismSimulation(MagnetismSceneConfig config, Func<WindBody, ulong, WindCaptureSample> readWind = null)
        {
            if (!config || !config.IsConfigured) throw new ArgumentException("Escena sin magnetismo configurado.");
            _config = config; _readWind = readWind;
            Rules = new MagnetismRules(config.Data.Settings, config.CaptureRequiresAlteredGravity,
                config.CaptureRequiresWind ? config.WindCaptureData.Settings : (WindCaptureSettings?)null,
                config.LatchAccessUntilMissionRestart);
            Rules.AccessValidated += config.ValidateAccess;
        }
        public void Register(int id, MagnetismBody body, bool runnerOwned = false)
        {
            if (id <= 0 || _sentinels.ContainsKey(id) || !body || (!runnerOwned && body.gameObject.scene != _config.gameObject.scene))
                throw new ArgumentException("Registro magnético inválido.");
            if (_bodies.TryGetValue(id, out var existing))
            { if (existing.Body == body) return; throw new ArgumentException("ID magnético repetido."); }
            foreach (var entry in _bodies.Values) if (entry.Body == body) throw new ArgumentException("Cuerpo repetido.");
            _bodies.Add(id, new Entry { Body = body, Position = body.Body.position, Rotation = body.Body.rotation });
        }
        public void RegisterSentinel(int id, ISentinelAdhesionTarget target, bool runnerOwned = false)
        {
            if (!_config.SentinelAdhesionEnabled) return;
            var owner = target as Component;
            if (id <= 0 || !owner || !target.AdhesionBody || _bodies.ContainsKey(id)
                || (!runnerOwned && owner.gameObject.scene != _config.gameObject.scene))
                throw new ArgumentException("Registro de Centinela inválido.");
            if (_sentinels.TryGetValue(id, out var old))
            { if (ReferenceEquals(old.Target, target)) return; throw new ArgumentException("ID de Centinela repetido."); }
            foreach (var entry in _sentinels.Values)
                if (ReferenceEquals(entry.Target, target)) throw new ArgumentException("Centinela repetido.");
            Rules.RegisterSentinel(id, target.AdhesionSeconds, target.AdhesionImmunitySeconds);
            Action<AdhesionRelease> cancel = reason =>
            {
                Rules.CancelAdhesion(id, reason); // Libera el cupo en el mismo callback, también tras Simulate del Centinela.
                if (IsAvailable) Present();
            };
            _sentinels.Add(id, new SentinelEntry { Owner = owner, Target = target, Cancel = cancel });
            target.AdhesionInterrupted += cancel;
        }
        public void UnregisterSentinel(int id)
        {
            if (_sentinels.TryGetValue(id, out var entry))
            {
                entry.Target.AdhesionInterrupted -= entry.Cancel;
                if (entry.Owner) entry.Target.ApplyAdhesion(MagneticPolarity.None, 0, _lastStep);
            }
            _sentinels.Remove(id); Rules.UnregisterSentinel(id);
        }
        public void Unregister(int id)
        {
            if (_bodies.TryGetValue(id, out var entry) && entry.Body)
            {
                entry.Body.GetComponent<WindBody>()?.EndReturn();
                entry.Body.Release(); entry.Body.RestoreSpeedLimit(); entry.Body.Present(MagneticPolarity.None, false);
            }
            _bodies.Remove(id); Rules.Forget(id);
        }
        public bool TryQuery(Vector3 origin, Vector3 forward, out int id, out MagneticReason reason)
            => TryQuery(origin, forward, out id, out reason, out _);

        /// <summary>El resaltado consume el mismo primer impacto y registro que la carga, sin mutar estado.</summary>
        public bool TryQuery(Vector3 origin, Vector3 forward, out int id, out MagneticReason reason, out Component target)
        {
            id = 0; reason = MagneticReason.Unavailable; target = null;
            if (!_config || !_config.IsConfigured) return false;
            if (float.IsNaN(origin.sqrMagnitude) || float.IsInfinity(origin.sqrMagnitude)
                || float.IsNaN(forward.sqrMagnitude) || float.IsInfinity(forward.sqrMagnitude)
                || forward.sqrMagnitude < 0.0001f) { reason = MagneticReason.Invalid; return false; }
            int rayLayers = _config.RayLayers;
            // D-025/D-048: el cuerpo neutralizado tampoco tapa los disparos magnéticos a piezas detrás.
            foreach (var entry in _sentinels.Values)
                if (entry.Owner) rayLayers &= ~(1 << entry.Target.NeutralizedBodyLayer);
            if (!UnityEngine.Physics.Raycast(origin, forward, out var hit, Mathf.Infinity,
                rayLayers, QueryTriggerInteraction.Ignore)) { reason = MagneticReason.NoTarget; return false; }
            var body = hit.rigidbody ? hit.rigidbody.GetComponent<MagnetismBody>() : null;
            int candidate = 0;
            Component owner = null;
            if (_config.SentinelAdhesionEnabled && hit.rigidbody)
                foreach (var pair in _sentinels)
                    if (pair.Value.Owner && pair.Value.Target.AdhesionBody == hit.rigidbody
                        && pair.Value.Target.IsAdhesionAvailable)
                    { candidate = pair.Key; owner = pair.Value.Owner; break; }
            if (candidate == 0 && body)
                foreach (var pair in _bodies)
                    if (pair.Value.Body == body && body.IsAvailable)
                    { candidate = pair.Key; owner = body; break; }
            reason = MagnetismTargetRules.Evaluate(hit.distance, _config.Data.Settings.Range, body != null, candidate > 0);
            if (reason != MagneticReason.Accepted) return false;
            id = candidate; target = owner;
            return true;
        }
        public void Enqueue(MagneticCommand command) => _pending.Add(command);

        public bool ApplyGrenade(MagnetismBody body, MagneticPolarity sign)
        {
            if (!IsAvailable || RecoveryPending || !body || !body.IsAvailable) return false;
            foreach (var pair in _bodies) if (pair.Value.Body == body)
            { bool accepted = Rules.TryGrenadeCharge(pair.Key, sign); if (accepted) Present(); return accepted; }
            return false;
        }

        /// <summary>Compatibilidad del banco sin requisito de gravedad. N2 exige el paso completo.</summary>
        public void Step(ulong tick, float delta)
        {
            if (_config && _config.CaptureRequiresAlteredGravity)
                throw new InvalidOperationException("La captura con gravedad requiere SimulationStep y su tiempo autoritativo.");
            Step(new SimulationStep(tick, delta, 0d));
        }

        /// <summary>La autoridad ya avanzó la gravedad con este mismo paso antes de muestrear.</summary>
        public void Step(in SimulationStep step)
        {
            if (!WindSettings.Positive(step.DeltaTime) || (_hasStep && step.Tick <= _lastStep.Tick)) return;
            _hasStep = true; _lastStep = step;
            if (!_config || !_config.IsConfigured) { Reset(); return; }
            Rules.AdvanceAdhesions(step.Tick, step.DeltaTime);
            var available = new HashSet<int>();
            foreach (var pair in _sentinels)
                if (_config.SentinelAdhesionEnabled && pair.Value.Owner && pair.Value.Target.IsAdhesionAvailable)
                    available.Add(pair.Key);
                else Rules.CancelAdhesion(pair.Key);
            foreach (var pair in _bodies)
                if (pair.Value.Body && pair.Value.Body.IsAvailable) available.Add(pair.Key);
                else Rules.Forget(pair.Key);
            if (RecoveryPending) available.Clear();
            Rules.ResolveBatch(step.Tick, _pending, available, _results);
            _pending.Clear();
            ApplyAdhesions(step);
            bool reset = false;
            foreach (var result in _results)
                if (result.Reason == MagneticReason.Accepted && result.Command.Action == MagneticAction.Reset) reset = true;
            if (reset) RestorePoses();
            else if (RecoveryPending) TryRestorePoses();
            // Liberar primero las piezas cuya carga se retiró/cambió, antes de capturar velocidades.
            foreach (var pair in _bodies)
                if (pair.Value.Body && pair.Value.Body.IsLatched && Rules.State.LatchedBody != pair.Key) pair.Value.Body.Release();
            _samples.Clear();
            var captureCandidates = new HashSet<int>();
            UnityEngine.Physics.SyncTransforms();
            foreach (var pair in _bodies)
            {
                var body = pair.Value.Body;
                if (!body || !body.IsAvailable || RecoveryPending) continue;
                var windBody = body.GetComponent<WindBody>();
                WindCaptureSample wind = _config.CaptureRequiresWind && windBody && _readWind != null
                    ? _readWind(windBody, step.Tick) : default;
                _samples.Add(new MagneticBodySample(pair.Key, body.Body.position,
                    body.Body.isKinematic ? Vector3.zero : body.Body.linearVelocity, body.Body.mass,
                    body.GetComponent<ManipulableBody>().GravityState, step.Time,
                    body.Id, windBody ? windBody.Epoch : 0, wind));
                if (Rules.Polarity(pair.Key) != MagneticPolarity.None && Rules.Polarity(pair.Key) != _config.Anchor.Polarity
                    && MagnetismPoseSafety.IsFree(body.transform, _config.Anchor.transform.position, body.Body.rotation))
                    captureCandidates.Add(pair.Key);
            }
            if (Rules.Step(step.Tick, step.DeltaTime, _samples, _config.Anchor.transform.position, _config.Anchor.Polarity, _motions, captureCandidates))
                foreach (var motion in _motions)
                {
                    var body = _bodies[motion.Id].Body;
                    body.LimitSpeed(_config.Data.Settings.MaxSpeed);
                    body.ApplyMotion(motion.Velocity, Rules.State.LatchedBody == motion.Id, _config.Anchor.transform.position);
                }
            Present();
            foreach (var result in _results) Resolved?.Invoke(result);
        }
        private void Present()
        {
            foreach (var pair in _bodies)
                if (pair.Value.Body)
                {
                    var sign = Rules.Polarity(pair.Key);
                    if (sign == MagneticPolarity.None) pair.Value.Body.RestoreSpeedLimit();
                    pair.Value.Body.Present(sign, Rules.State.LatchedBody == pair.Key);
                }
            if (_config && _config.Mechanism) _config.Mechanism.Present(Rules.State.MechanismActive);
            var state = Rules.State;
            StateChanged?.Invoke(new MagnetismState(state.Positive, state.Negative, state.Capacity, state.LatchedBody,
                RecoveryPending, _config && _config.Mechanism && _config.Mechanism.ClosePending,
                state.AccessEnabled, Rules.CaptureRejectedForWind));
        }
        public void Reset()
        {
            _pending.Clear(); Rules.ResetMission();
            ApplyAdhesions(_lastStep);
            RestorePoses(); Present();
        }
        public bool IsCaptured(MagnetismBody body, MagneticPolarity sign)
        {
            foreach (var p in _bodies) if (p.Value.Body == body)
                return Rules.State.LatchedBody == p.Key && Rules.Polarity(p.Key) == sign;
            return false;
        }
        public bool CanRestoreCapture(MagnetismBody body, Pose pose)
        {
            if (!_config || Vector3.Distance(pose.position, _config.Anchor.transform.position) > 0.001f) return false;
            foreach (var e in _bodies.Values) if (e.Body == body)
                return MagnetismPoseSafety.IsFree(body.transform, pose.position, pose.rotation);
            return false;
        }
        public void RestoreCapture(MagnetismBody body, MagneticPolarity sign, Pose pose)
        {
            if (!CanRestoreCapture(body, pose)) throw new ArgumentException("Pieza/pose de captura desconocida u ocupada.");
            _pending.Clear();
            foreach (var pair in _bodies)
                if (pair.Value.Body == body)
                {
                    body.Release(); body.GetComponent<ManipulableBody>().RestoreGravity();
                    body.Body.position = pose.position; body.Body.rotation = pose.rotation;
                    body.transform.SetPositionAndRotation(pose.position, pose.rotation);
                    if (!body.Body.isKinematic) { body.Body.linearVelocity = Vector3.zero; body.Body.angularVelocity = Vector3.zero; }
                    Rules.RestoreCapture(pair.Key, sign); body.ApplyMotion(Vector3.zero, true, pose.position);
                    RecoveryPending = false; Present(); return;
                }
        }
        private void ApplyAdhesions(in SimulationStep step)
        {
            foreach (var pair in _sentinels)
                if (pair.Value.Owner)
                {
                    var state = Rules.Adhesion(pair.Key);
                    pair.Value.Target.ApplyAdhesion(state.Polarity, state.ExpiresTick, step);
                }
        }
        private void RestorePoses()
        {
            // Las cargas y la captura se liberan ya; la recuperación espera si alguien ocupa una pose.
            foreach (var entry in _bodies.Values)
                if (entry.Body) { entry.Body.GetComponent<WindBody>()?.BeginReturn(); entry.Body.Release(); }
            RecoveryPending = true;
            TryRestorePoses();
        }
        private void TryRestorePoses()
        {
            var resetting = new HashSet<Rigidbody>();
            foreach (var entry in _bodies.Values) if (entry.Body) resetting.Add(entry.Body.Body);
            UnityEngine.Physics.SyncTransforms();
            foreach (var entry in _bodies.Values)
                if (entry.Body && !MagnetismPoseSafety.IsFree(entry.Body.transform, entry.Position, entry.Rotation, resetting)) return;
            foreach (var entry in _bodies.Values)
            {
                if (!entry.Body) continue;
                entry.Body.Release();
                entry.Body.GetComponent<ManipulableBody>().RestoreGravity();
                var body = entry.Body.Body;
                body.position = entry.Position; body.rotation = entry.Rotation;
                body.transform.SetPositionAndRotation(entry.Position, entry.Rotation);
                if (!body.isKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
                entry.Body.GetComponent<WindBody>()?.EndReturn();
            }
            UnityEngine.Physics.SyncTransforms();
            RecoveryPending = false;
        }
        public void Dispose()
        {
            Rules.AccessValidated -= _config.ValidateAccess;
            _pending.Clear(); Rules.ResetMission();
            ApplyAdhesions(_lastStep);
            foreach (var entry in _sentinels.Values) entry.Target.AdhesionInterrupted -= entry.Cancel;
            _sentinels.Clear();
            foreach (var entry in _bodies.Values)
                if (entry.Body)
                {
                    entry.Body.GetComponent<WindBody>()?.EndReturn();
                    entry.Body.Release(); entry.Body.RestoreSpeedLimit(); entry.Body.Present(MagneticPolarity.None, false);
                }
            if (_config && _config.Mechanism) _config.Mechanism.Present(false);
            _bodies.Clear();
        }
    }
}
