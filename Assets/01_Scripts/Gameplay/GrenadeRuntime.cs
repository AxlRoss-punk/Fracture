using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    /// <summary>Una autoridad B6 por ámbito; sin reloj propio, energía ni física de proxies.</summary>
    public sealed class GrenadeRuntime : ICampaignSaveTransientState
    {
        private readonly CampaignRuntimePorts _scope;
        private readonly EquipmentRules _equipment;
        private readonly WeaponRecipeCatalog _recipes;
        private readonly LevelId _level;
        private readonly GrenadeSettings _settings;
        private readonly PartRecoveryBank[] _banks;
        private readonly IGrenadePhysics _physics;
        private readonly Func<PlayerId, int> _segment;
        private readonly Func<ulong, bool> _gateOpen;
        private readonly Dictionary<ulong, CampaignPartRecovery> _recoveries = new Dictionary<ulong, CampaignPartRecovery>();
        private readonly Dictionary<PlayerId, (ulong Generation, ulong Sequence)> _sequences = new Dictionary<PlayerId, (ulong, ulong)>();
        private ulong _epoch;
        private ulong _lastTick;
        private bool _hasTick;
        private int _launchSegment;
        public GrenadeFlight Flight { get; private set; }
        public bool GrenadeInFlight => Flight.Active;
        private const string Hint = "Arma montada → F preparar granada; 1/2 elige carga en N1; G lanzar";
        private bool _awaitingRecollect;
        public string Message { get; private set; }
        public event Action Changed;
        public GrenadeRuntime(CampaignRuntimePorts scope, EquipmentRules equipment, WeaponRecipeCatalog recipes,
            LevelId level, GrenadeSettings settings, PartRecoveryBank[] banks, IGrenadePhysics physics,
            Func<PlayerId, int> segment, Func<ulong, bool> gateOpen, CampaignPartRecovery[] inherited = null)
        {
            _scope = scope; _equipment = equipment; _recipes = recipes; _level = level; _settings = settings;
            _banks = banks; _physics = physics; _segment = segment; _gateOpen = gateOpen; _epoch = scope.WorldEpoch;
            RestorePartRecoveries(inherited ?? InitialRecoveries(recipes));
            Message = IdleHint();
        }
        public static CampaignPartRecovery[] InitialRecoveries(WeaponRecipeCatalog catalog)
        {
            var rows = new List<CampaignPartRecovery>();
            for (int i = 0; i < catalog.Count; ++i) foreach (ulong part in catalog[i].Parts) rows.Add(new CampaignPartRecovery(part, 0, 0));
            return rows.ToArray();
        }
        public bool Act(in CampaignActionContext context, ulong expectedRevision, bool prepare, bool launch,
            AbilityKind choice, MagneticPolarity sign, Vector3 origin, Vector3 forward, in SimulationStep step)
        {
            if (!prepare && !launch) return false;
            var player = context.Command.Player;
            if (_scope.WorldEpoch != _epoch || !_equipment.AcceptsGrenade(context)) return false;
            if (_sequences.TryGetValue(player, out var last)
                && (context.Command.Generation < last.Generation || (context.Command.Generation == last.Generation && context.Command.Sequence <= last.Sequence))) return false;
            _sequences[player] = (context.Command.Generation, context.Command.Sequence);
            var state = _equipment.Snapshot;
            if (GrenadeInFlight || expectedRevision != state.EquipmentRevision) return false;
            if (prepare)
            {
                var next = GrenadeRecipeRules.Toggle(_recipes, _level, state, _scope.Permissions, choice, expectedRevision);
                if (ReferenceEquals(next, state)) { int missing = GrenadeRecipeRules.MissingParts(_recipes, _level, state); Message = missing > 0 ? LockedText(missing) : "Granada: sin permiso para esa carga"; Changed?.Invoke(); return false; }
                _equipment.ApplyGrenade(next); Message = next.GrenadePrepared ? "Granada común: " + next.GrenadeAbility + " · F desmontar · G lanzar" : "Granada desmontada";
                Changed?.Invoke(); return true;
            }
            if (!state.GrenadePrepared || !_scope.Permissions.Allows(state.GrenadeAbility)
                || !_physics.TryExit(origin, forward, out var exit))
            { Message = "Salida de granada bloqueada"; Changed?.Invoke(); return false; }
            _launchSegment = _segment(player);
            if (_launchSegment <= 0 || (sign != MagneticPolarity.Positive && sign != MagneticPolarity.Negative)) return false;
            Flight = new GrenadeFlight(state.GrenadeGeneration, player, state.GrenadeAbility, sign,
                exit, forward.normalized * _settings.Speed + Vector3.up * _settings.Lift, forward.normalized, step.Time + _settings.Fuse);
            Message = "Granada en vuelo"; Changed?.Invoke(); return true;
        }
        public void Step(in SimulationStep step)
        {
            if (_scope.WorldEpoch != _epoch || !_scope.AdmissionOpen || (_hasTick && step.Tick <= _lastTick)) return;
            _hasTick = true; _lastTick = step.Tick;
            if (!Flight.Active) { RefreshRecollectHint(); RefreshLockHint(); return; }
            Flight = _physics.Advance(Flight, step, out bool lost);
            if (lost || step.Time >= Flight.ExpiresAt)
            {
                string result = lost ? "Proyectil perdido" : _physics.Explode(Flight, step);
                Recover(Flight.Generation); Message = result + ". Recupera las dos partes para remontar el arma"; _awaitingRecollect = true;
            }
            Changed?.Invoke();
        }
        public bool Recover(ulong generation)
        {
            if (!Flight.Active || Flight.Generation != generation || _scope.WorldEpoch != _epoch) return false;
            int segment = _segment(Flight.Player); if (segment <= 0) segment = _launchSegment;
            var chosen = new List<PartRecoveryBank>(); var rows = new List<CampaignPartRecovery>();
            foreach (var part in _equipment.Snapshot.Parts)
            {
                if (part.State != WeaponPartState.ReservedForGrenade) continue;
                var previous = _recoveries[part.Id]; ulong cycle = checked(previous.Cycle + 1);
                int index = PartRecoveryRules.Select(_banks, part.Id, part.LocationId, cycle, segment, _gateOpen);
                if (index < 0) throw new InvalidOperationException("No hay banco seguro en el segmento accesible.");
                chosen.Add(_banks[index]); rows.Add(new CampaignPartRecovery(part.Id, AlternativeIndex(part.Id, index), cycle));
            }
            var recovered = PartRecoveryRules.Recover(_equipment.Snapshot, chosen.ToArray());
            foreach (var row in rows) _recoveries[row.PartId] = row;
            Flight = default; _equipment.ApplyGrenade(recovered); Changed?.Invoke(); return true;
        }
        public void EndLevel()
        {
            if (_scope.WorldEpoch != _epoch || !_scope.AdmissionOpen) return;
            if (Flight.Active) Recover(Flight.Generation);
            var state = _equipment.Snapshot;
            var next = GrenadeRecipeRules.Dismantle(_recipes, state, _scope.Permissions);
            if (!ReferenceEquals(state, next)) _equipment.ApplyGrenade(next);
            _awaitingRecollect = false; Message = "Granada cerrada al salir del nivel"; Changed?.Invoke();
        }
        /// <summary>Tras recoger de nuevo las partes y remontar el arma, el HUD vuelve a la ayuda de preparación.</summary>
        private void RefreshRecollectHint()
        {
            if (!_awaitingRecollect) return;
            var state = _equipment.Snapshot;
            if (state.GrenadePrepared || GrenadeRecipeRules.MissingParts(_recipes, _level, state) > 0) return;
            _awaitingRecollect = false; Message = Hint; Changed?.Invoke();
        }
        public static string LockedText(int missing) => "Granada: faltan " + missing + (missing == 1 ? " pieza" : " piezas");
        private string IdleHint()
        {
            int missing = GrenadeRecipeRules.MissingParts(_recipes, _level, _equipment.Snapshot);
            return missing > 0 ? LockedText(missing) : Hint;
        }
        /// <summary>D-067: mientras falten piezas, el HUD dice cuántas; al montarse el arma vuelve la ayuda.</summary>
        private void RefreshLockHint()
        {
            if (_awaitingRecollect || _equipment.Snapshot.GrenadePrepared) return;
            if (Message != Hint && !Message.StartsWith("Granada: faltan", StringComparison.Ordinal)) return;
            string next = IdleHint(); if (next == Message) return;
            Message = next; Changed?.Invoke();
        }
        private int AlternativeIndex(ulong part, int global)
        { int result = 0; for (int i = 0; i < global; ++i) if (_banks[i].Part == part) ++result; return result; }
        public CampaignPartRecovery[] CapturePartRecoveries()
        { var rows = new List<CampaignPartRecovery>(_recoveries.Values); rows.Sort((a,b) => a.PartId.CompareTo(b.PartId)); return rows.ToArray(); }
        public void RestorePartRecoveries(CampaignPartRecovery[] recoveries)
        {
            if (recoveries == null || recoveries.Length != 9) throw new ArgumentException("B6 requiere nueve ciclos de partes.");
            var next = new Dictionary<ulong, CampaignPartRecovery>();
            foreach (var r in recoveries)
            {
                int count = 0; foreach (var bank in _banks) if (bank.Part == r.PartId) ++count;
                if (_recipes.FindPart(r.PartId) == null || r.AlternativeIndex >= count || next.ContainsKey(r.PartId))
                    throw new ArgumentException("Banco persistente desconocido o repetido.");
                next.Add(r.PartId, r);
            }
            Flight = default; _epoch = _scope.WorldEpoch; _hasTick = false; _awaitingRecollect = false;
            _recoveries.Clear(); foreach (var row in next) _recoveries.Add(row.Key, row.Value);
            _sequences.Clear(); Changed?.Invoke();
        }
    }
}
