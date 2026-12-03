using System;
using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.Missions
{
    public readonly struct SaveStationRequest
    {
        public ulong RunId { get; }
        public ulong WorldEpoch { get; }
        public ulong StationId { get; }
        public CommandId Command { get; }
        public bool IsValid => RunId != 0 && WorldEpoch != 0 && StationId != 0 && Command.IsValid;
        internal SaveStationRequest(in CampaignActionContext context, ulong station)
        { RunId = context.RunId; WorldEpoch = context.WorldEpoch; StationId = station; Command = context.Command; }
    }

    /// <summary>Una instancia por estación/época. Tiempo, rayo y distancia proceden de la autoridad.
    /// No lee teclado/reloj, no teletransporta y no confirma el guardado. Se emite una intención por pulsación.</summary>
    public sealed class SaveStationRules
    {
        private readonly ulong _run, _epoch, _station, _generation;
        private readonly EntityId _target;
        private readonly double _holdSeconds;
        private readonly float _range;
        private readonly Dictionary<PlayerId, Hold> _players = new Dictionary<PlayerId, Hold>();
        private sealed class Hold
        {
            public ulong Generation, Sequence;
            public double Started, LastTime;
            public bool Holding, Emitted;
        }
        public SaveStationRules(ulong runId, ulong epoch, ulong stationId, EntityId target, ulong targetGeneration,
            double holdSeconds, float range)
        {
            if (runId == 0 || epoch == 0 || stationId == 0 || !target.IsValid || targetGeneration == 0
                || !double.IsFinite(holdSeconds) || holdSeconds <= 0 || !float.IsFinite(range) || range <= 0)
                throw new ArgumentException("Estación o política de activación inválida.");
            _run = runId; _epoch = epoch; _station = stationId; _target = target; _generation = targetGeneration;
            _holdSeconds = holdSeconds; _range = range;
        }
        public bool Advance(in CampaignActionContext context, PlayerId player, ulong playerGeneration,
            double simulationTime, bool held, bool active, float distance, bool lineOfSight,
            out SaveStationRequest request)
        {
            request = default;
            if (!context.IsValid || context.RunId != _run || context.WorldEpoch != _epoch
                || context.Command.Player != player || context.Command.Generation != playerGeneration
                || !double.IsFinite(simulationTime) || simulationTime < 0) return false;
            if (!_players.TryGetValue(player, out var hold) || hold.Generation != playerGeneration)
            {
                if (_players.Count >= 2 && !_players.ContainsKey(player)) return false;
                hold = new Hold { Generation = playerGeneration }; _players[player] = hold;
            }
            if (context.Command.Sequence <= hold.Sequence || simulationTime < hold.LastTime) return false;
            hold.Sequence = context.Command.Sequence; hold.LastTime = simulationTime;
            if (context.Target != _target || context.TargetGeneration != _generation
                || !held || !active || !float.IsFinite(distance) || distance < 0 || distance > _range || !lineOfSight)
            { hold.Holding = false; hold.Emitted = false; return false; }
            if (!hold.Holding) { hold.Started = simulationTime; hold.Holding = true; }
            if (hold.Emitted || simulationTime - hold.Started < _holdSeconds) return false;
            hold.Emitted = true; request = new SaveStationRequest(context, _station); return true;
        }
        public void ForgetPlayer(PlayerId player) => _players.Remove(player);
        public float Progress(PlayerId player) => _players.TryGetValue(player, out var hold) && hold.Holding
            ? (float)Math.Min(1, Math.Max(0, (hold.LastTime - hold.Started) / _holdSeconds)) : 0;
    }
}
