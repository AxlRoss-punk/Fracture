using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Missions
{
    /// <summary>D-046: único escritor puro. No conoce colliders, actores, assets, eventos físicos ni Fusion.</summary>
    public sealed class NexusRules
    {
        private readonly NexusSettings _data;
        private readonly float _delta;
        private readonly ulong _seal, _warning, _transition, _stun, _period, _lift, _screenWait, _screenRise;
        private readonly NexusActionSequence _counterweight = new NexusActionSequence(), _defence = new NexusActionSequence();
        private readonly Dictionary<NexusPiece, ulong> _encounters = new Dictionary<NexusPiece, ulong>();
        private readonly Grate[] _grates = { new Grate(), new Grate() };
        private NexusSnapshot _state;
        private ulong _phaseStart, _screenDeadline, _riseStart, _lastTick;
        private bool _stepped, _crossed, _railRight;
        private Vector3 _railTo;
        public NexusSnapshot Snapshot => _state;
        public bool CoolingReached { get; private set; }
        public bool StoppedReached { get; private set; }
        private sealed class Grate
        {
            public NexusPiece Candidate;
            public ulong Since, Last;
            public bool Holding, Sealed;
            public void Clear() { Candidate = default; Since = Last = 0; Holding = Sealed = false; }
        }
        public NexusRules(NexusSettings data, float delta, ulong epoch)
        {
            if (!data.IsValid || !NexusSettings.Finite(delta) || delta <= 0 || epoch == 0) throw new ArgumentException("Datos NEXUS inválidos.");
            _data = data; _delta = delta;
            _seal = T(data.SealSeconds); _warning = T(data.WarningSeconds); _transition = T(data.TransitionSeconds);
            _stun = T(data.StunSeconds); _period = T(data.ActionPeriod); _lift = T(data.LiftSeconds);
            _screenWait = T(data.ScreenWaitSeconds); _screenRise = T(data.ScreenRiseSeconds);
            Reset(epoch);
        }
        private ulong T(float seconds) => NexusSettings.Ticks(seconds, _delta);
        public void Reset(ulong epoch)
        {
            if (epoch == 0 || epoch < _state.Epoch || (_stepped && epoch == _state.Epoch))
                throw new ArgumentOutOfRangeException(nameof(epoch));
            _state = new NexusSnapshot { Epoch = epoch, Shield = true, EastShutter = NexusShutter.Closed, CounterweightPosition = _data.CounterweightRest };
            _phaseStart = _screenDeadline = _riseStart = _lastTick = 0;
            _stepped = _crossed = _railRight = false; CoolingReached = StoppedReached = false;
            foreach (var grate in _grates) grate.Clear();
            _encounters.Clear(); _counterweight.Cancel(); _defence.Cancel();
        }

        public bool Step(ulong tick, in NexusSafety safety, IReadOnlyList<NexusGrateSample> grates,
            IReadOnlyList<NexusImpactSample> impacts, Vector3? observedCounterweight = null, bool restarting = false)
        {
            CoolingReached = StoppedReached = false;
            if (restarting || (_stepped && tick <= _lastTick)) return false;
            if (_stepped && tick != _lastTick + 1)
                foreach (var grate in _grates) grate.Holding = false;
            _stepped = true; _lastTick = tick; _state.Tick = tick;
            if (observedCounterweight.HasValue && NexusSettings.VectorFinite(observedCounterweight.Value)
                && !(_state.Phase == NexusPhase.F2 && _counterweight.State == NexusAction.Executing))
                _state.CounterweightPosition = observedCounterweight.Value;
            if (_state.Rejection != NexusRejection.None && tick >= _state.RejectionUntil) _state.Rejection = NexusRejection.None;
            if (!_state.Started && safety.Access)
            {
                _state.Started = true; _phaseStart = tick;
                _counterweight.Reset(tick, _period, _warning, _lift, _period);
            }
            // Acciones hostiles antes de consumir contactos del paso anterior (C1).
            if (_state.Started) AdvanceHostilities(tick, safety);
            if (_state.Started && _state.Phase == NexusPhase.F1)
            {
                ObserveGrate(0, tick, grates); ObserveGrate(1, tick, grates);
                _state.WestSealed = _grates[0].Sealed; _state.EastSealed = _grates[1].Sealed;
                if (_state.WestSealed && _state.EastSealed)
                {
                    CoolingReached = true; _state.Phase = NexusPhase.Transition;
                    _state.Shield = false; _phaseStart = tick; _state.PhaseUntil = checked(tick + _transition);
                    _state.Screen = NexusScreen.Warning; _screenDeadline = checked(tick + _warning + _screenWait);
                    _counterweight.Cancel(); _state.CounterweightAction = NexusAction.Rest;
                }
            }
            else if (_state.Phase == NexusPhase.F2) ObserveImpacts(tick, impacts);
            // La pantalla avanza independientemente: ni su espera ni su subida retienen F2.
            if (_state.Phase == NexusPhase.Transition && tick >= _state.PhaseUntil)
            {
                _state.Phase = NexusPhase.F2; _phaseStart = tick; _state.PhaseUntil = 0;
                ulong railDuration = T(Vector3.Distance(_data.CounterweightRest, _data.RailEnd) / _data.RailSpeed);
                _counterweight.Reset(tick, _period, _warning, railDuration, _period);
            }
            _state.WestShutter = Shutter(0, tick, safety.WestOccupied);
            _state.EastShutter = Shutter(1, tick, safety.EastOccupied);
            _state.CounterweightAction = _counterweight.State; _state.ActionUntil = _counterweight.Until;
            _state.DefenceAction = _defence.State; _state.DefenceUntil = _defence.Until;
            _state.Version = checked(_state.Version + 1);
            return true;
        }

        private void AdvanceHostilities(ulong tick, in NexusSafety safety)
        {
            if (!_crossed && safety.CrossedGate)
            { _crossed = true; _defence.Reset(tick, _warning, _warning, 1); }
            if (_crossed && _defence.Advance(tick) && !safety.S2Neutralized) _state.DefenceActivated = true;
            if (_state.Phase == NexusPhase.F1 || _state.Phase == NexusPhase.F2)
            {
                bool began = _counterweight.Advance(tick);
                if (_state.Phase == NexusPhase.F2 && began)
                {
                    if (safety.RailOccupied) _counterweight.Skip(tick);
                    else
                    {
                        _railTo = _railRight ? _data.CounterweightRest : _data.RailEnd; _railRight = !_railRight;
                    }
                }
                if (_state.Phase == NexusPhase.F2 && _counterweight.State == NexusAction.Executing)
                {
                    // Comprobación continua adicional: tampoco empuja a quien entre después del aviso.
                    if (safety.RailOccupied) _counterweight.Skip(tick);
                    else _state.CounterweightPosition = Vector3.MoveTowards(_state.CounterweightPosition, _railTo, _data.RailSpeed * _delta);
                }
            }
            if (_state.Screen == NexusScreen.Warning && tick >= _screenDeadline - _screenWait)
            {
                if (!safety.ScreenOccupied) { _state.Screen = NexusScreen.Rising; _riseStart = tick; }
                else if (tick >= _screenDeadline) _state.Screen = NexusScreen.Cancelled;
            }
            if (_state.Screen == NexusScreen.Rising)
            {
                if (safety.ScreenOccupied) { _state.Screen = NexusScreen.Cancelled; _state.ScreenHeight = 0; }
                else
                {
                    _state.ScreenHeight = _data.ScreenHeight * Mathf.Clamp01((float)(tick - _riseStart) / _screenRise);
                    if (tick - _riseStart >= _screenRise) _state.Screen = NexusScreen.Up;
                }
            }
        }

        private NexusShutter Shutter(int index, ulong tick, bool occupied)
        {
            if (_grates[index].Sealed || _state.Phase != NexusPhase.F1) return NexusShutter.Open;
            if (!_state.Started) return index == 0 ? NexusShutter.Open : occupied ? NexusShutter.ClosePending : NexusShutter.Closed;
            ulong open = T(_data.ShutterOpenSeconds), closed = T(_data.ShutterClosedSeconds), cycle = open + closed;
            ulong halfCycle = T((_data.ShutterOpenSeconds + _data.ShutterClosedSeconds) / 2);
            // Semilla a mitad del ciclo: RE ya está cerrada al montar la misión; RO lleva
            // open-halfCycle abierta. Así ninguna primera maniobra recorta el aviso de 2 s.
            ulong position = (tick - _phaseStart + open - halfCycle + (index == 0 ? 0 : halfCycle)) % cycle;
            if (position < open - _warning) return NexusShutter.Open;
            if (position < open) return NexusShutter.Warning;
            return occupied ? NexusShutter.ClosePending : NexusShutter.Closed;
        }

        public static bool CanSeal(in NexusGrateSample sample, in NexusSettings data)
            => sample.Piece.IsValid && sample.Supported && NexusSettings.Finite(sample.Mass) && sample.Mass >= data.MinimumMass
                && NexusSettings.Finite(sample.BaseGap) && sample.BaseGap >= 0 && sample.BaseGap <= data.MaximumBaseGap
                && NexusSettings.Finite(sample.HorizontalSpeed) && sample.HorizontalSpeed >= 0 && sample.HorizontalSpeed <= data.MaximumHorizontalSpeed
                && Inside(sample.Center, data.GrateVolume);
        private static bool Inside(Vector3 p, Vector3 size) => NexusSettings.VectorFinite(p)
            && Mathf.Abs(p.x) <= size.x / 2 && Mathf.Abs(p.z) <= size.z / 2 && p.y >= 0 && p.y <= size.y;
        private void ObserveGrate(int index, ulong tick, IReadOnlyList<NexusGrateSample> samples)
        {
            Grate grate = _grates[index];
            if (grate.Sealed) return;
            NexusGrateSample? selected = null;
            if (tick > 0 && samples != null)
                foreach (var sample in samples)
                {
                    if (sample.Grate != index || sample.Epoch != _state.Epoch || sample.Phase != NexusPhase.F1 || sample.Tick != tick - 1) continue;
                    if (sample.Piece.IsValid && sample.Supported && NexusSettings.Finite(sample.Mass)
                        && sample.Mass < _data.MinimumMass && Inside(sample.Center, _data.GrateVolume)) Reject(NexusRejection.TooLight, tick);
                    if (!CanSeal(sample, _data)) continue;
                    if (!selected.HasValue || (grate.Holding && sample.Piece.Equals(grate.Candidate))) selected = sample;
                }
            if (!selected.HasValue) { grate.Holding = false; SetProgress(index, 0); return; }
            var current = selected.Value;
            if (!grate.Holding || !current.Piece.Equals(grate.Candidate) || current.Tick != grate.Last + 1)
            { grate.Holding = true; grate.Candidate = current.Piece; grate.Since = current.Tick; }
            grate.Last = current.Tick;
            ulong elapsed = current.Tick - grate.Since;
            grate.Sealed = elapsed >= _seal;
            SetProgress(index, Mathf.Clamp01((float)elapsed / _seal));
        }
        private void SetProgress(int index, float progress)
        { if (index == 0) _state.WestProgress = progress; else _state.EastProgress = progress; }

        public static bool ValidImpact(in NexusImpactSample sample, in NexusSettings data)
            => sample.Piece.IsValid && sample.Encounter != 0 && sample.Band
                && NexusSettings.Finite(sample.Mass) && sample.Mass >= data.MinimumMass
                && NexusSettings.Finite(sample.ContactHeight) && sample.ContactHeight >= data.BandMinimum && sample.ContactHeight <= data.BandMaximum
                && NexusSettings.Finite(sample.NormalSpeed) && sample.NormalSpeed >= data.MinimumImpactSpeed;

        private void ObserveImpacts(ulong tick, IReadOnlyList<NexusImpactSample> samples)
        {
            if (tick == 0 || samples == null) return;
            // Primero agrupar todos los colliders del encuentro: un contacto simultáneo en blindaje
            // no puede ocultar otro de la banda. Después se consume el encuentro, sea válido o rechazado.
            var seen = new HashSet<(NexusPiece, ulong)>();
            foreach (var sample in samples)
            {
                if (!sample.Piece.IsValid || sample.Encounter == 0 || sample.Epoch != _state.Epoch || sample.Phase != NexusPhase.F2
                    || sample.Tick != tick - 1 || (_encounters.TryGetValue(sample.Piece, out ulong last) && sample.Encounter <= last)
                    || !seen.Add((sample.Piece, sample.Encounter))) continue;
                bool valid = false;
                foreach (var contact in samples)
                    if (contact.Piece.Equals(sample.Piece) && contact.Encounter == sample.Encounter && contact.Epoch == _state.Epoch
                        && contact.Phase == NexusPhase.F2 && contact.Tick == tick - 1 && ValidImpact(contact, _data)) { valid = true; break; }
                _encounters[sample.Piece] = sample.Encounter;
                if (!valid) { Reject(NexusRejection.Armour, tick); continue; }
                _state.Impacts++; _state.StunnedUntil = checked(tick + _stun);
                if (_state.Impacts < _data.RequiredImpacts) continue;
                _state.Phase = NexusPhase.Stopped; _state.PhaseUntil = 0; StoppedReached = true;
                _counterweight.Cancel(); return; // El hito abre la salida; no produce victoria.
            }
        }
        private void Reject(NexusRejection reason, ulong tick)
        { _state.Rejection = reason; _state.RejectionUntil = checked(tick + T(_data.RejectionSeconds)); }
    }
}
