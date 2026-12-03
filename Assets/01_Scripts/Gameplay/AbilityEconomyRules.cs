using System;
using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    /// <summary>Un presupuesto por ámbito, compartido por las cuatro rutas. Una secuencia nunca vuelve a reservar.</summary>
    public sealed class AbilityEconomyRules : IActionBudget
    {
        private sealed class Pending
        {
            public ActionBudgetReservation Reservation;
            public EnergyRules Energy;
            public float Cost;
            public double Time;
        }
        private readonly CampaignRuntimePorts _scope;
        private readonly EnergySettings _settings;
        private readonly Dictionary<PlayerId, EnergyRules> _players = new Dictionary<PlayerId, EnergyRules>();
        private readonly Dictionary<PlayerId, CommandId> _last = new Dictionary<PlayerId, CommandId>();
        private readonly Dictionary<ulong, Pending> _pending = new Dictionary<ulong, Pending>();
        private ulong _next;
        public double Time { get; private set; }
        public IAbilityCostResolver CostResolver { get; set; }
        public AbilityEconomyRules(CampaignRuntimePorts scope, EnergySettings settings)
        {
            if (scope == null || !scope.Profile.Uses(CampaignSystems.Energy) || settings.Capacity <= 0)
                throw new ArgumentException("La economía requiere D058/Energy.");
            _scope = scope; _settings = settings;
        }
        public void Register(EnergyRules energy)
        {
            if (energy == null || _players.ContainsKey(energy.Player)) throw new ArgumentException("Jugador repetido.");
            _players.Add(energy.Player, energy);
        }
        public void Remove(PlayerId player)
        {
            var cancel = new List<ulong>();
            foreach (var p in _pending) if (p.Value.Energy.Player == player) cancel.Add(p.Key);
            foreach (var key in cancel) { var p = _pending[key]; p.Energy.Finish(p.Cost, false, p.Time); _pending.Remove(key); }
            _players.Remove(player); _last.Remove(player);
        }
        public void SetTime(double now)
        {
            if (!double.IsFinite(now) || now < Time) throw new ArgumentException("Reloj antiguo.");
            Time = now;
        }
        public bool TryCost(in CampaignActionContext context, AbilityKind ability, out float cost)
        {
            cost = 0;
            if (!_settings.TryCost(ability, out var baseCost)) return false;
            if (ability == AbilityKind.BaseShot) return true;
            if (CostResolver == null)
            {
                if (_scope.Profile.Uses(CampaignSystems.Equipment)) return false;
                cost = baseCost; return true;
            }
            return CostResolver.TryCost(context, ability, baseCost, out cost) && float.IsFinite(cost) && cost > 0 && cost <= _settings.Capacity;
        }
        public bool TryReserve(in CampaignActionContext context, AbilityKind ability, out ActionBudgetReservation reservation)
        {
            reservation = default;
            var id = context.Command;
            if (!_players.TryGetValue(id.Player, out var energy) || !energy.Active
                || !_scope.Accepts(context, energy.Player, energy.Generation, context.Target, context.TargetGeneration)
                || (ability != AbilityKind.BaseShot && !_scope.Permissions.Allows(ability))) return false;
            if (_last.TryGetValue(id.Player, out var last) && (id.Generation < last.Generation
                || (id.Generation == last.Generation && id.Sequence <= last.Sequence))) return false;
            _last[id.Player] = id;
            if (!TryCost(context, ability, out float cost) || !energy.Reserve(cost)) return false;
            reservation = new ActionBudgetReservation(checked(++_next), context);
            _pending.Add(reservation.Id, new Pending { Reservation = reservation, Energy = energy, Cost = cost, Time = Time });
            return true;
        }
        public void Commit(in ActionBudgetReservation reservation) => Finish(reservation, true);
        public void Cancel(in ActionBudgetReservation reservation) => Finish(reservation, false);
        private void Finish(in ActionBudgetReservation reservation, bool commit)
        {
            if (!_pending.TryGetValue(reservation.Id, out var p) || !p.Reservation.Context.Equals(reservation.Context)) return;
            _pending.Remove(reservation.Id);
            bool current = _scope.Accepts(reservation.Context, p.Energy.Player, p.Energy.Generation,
                reservation.Context.Target, reservation.Context.TargetGeneration) && p.Energy.Active;
            p.Energy.Finish(p.Cost, commit && current, p.Time);
        }
        public void Invalidate(ulong runId, ulong worldEpoch)
        {
            foreach (var p in _pending.Values) p.Energy.Finish(p.Cost, false, p.Time);
            _pending.Clear(); _last.Clear();
        }
    }
}
