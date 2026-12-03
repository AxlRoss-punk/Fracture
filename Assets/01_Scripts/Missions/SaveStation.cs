using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Missions
{
    /// <summary>El servicio de interacción autoritativo entrega el primer sólido, distancia y continuidad de E.</summary>
    [DisallowMultipleComponent]
    public sealed class SaveStation : MonoBehaviour, IInteractable, ICampaignActionTarget
    {
        [SerializeField] private SaveStationData _data;
        private SaveStationRules _rules;
        private Func<bool> _admission;
        private readonly List<SaveStationRequest> _pending = new List<SaveStationRequest>();
        private readonly Dictionary<PlayerId, ulong> _lastSample = new Dictionary<PlayerId, ulong>();
        public SaveStationData Data => _data;
        public EntityId ActionTargetId => new EntityId(_data ? _data.StationId : 0);
        public ulong ActionTargetGeneration { get; private set; }
        public ObjectiveId Id => new ObjectiveId(ActionTargetId.Value);
        public string DisplayName => _data ? _data.StationName + " (guardar campaña)" : "Estación sin configurar";
        public void Bind(ulong run, ulong epoch, Func<bool> admission)
        {
            _data.Capture(); _pending.Clear(); _lastSample.Clear(); _admission = admission; ActionTargetGeneration = epoch;
            _rules = new SaveStationRules(run, epoch, _data.StationId, ActionTargetId, epoch, _data.HoldSeconds, _data.Range);
        }
        public SaveStationRequest[] Drain() { var requests = _pending.ToArray(); _pending.Clear(); return requests; }
        public void Release() { _rules = null; _pending.Clear(); _admission = null; }
        public ObjectiveSnapshot GetState(PlayerId player) => new ObjectiveSnapshot(Id, false, _rules?.Progress(player) ?? 0);
        public InteractionResult TryInteract(in ValidatedInteraction interaction)
        {
            if (!isActiveAndEnabled || _rules == null || _admission == null || !_admission())
                return new InteractionResult(Id, InteractionReason.Invalid);
            if (_lastSample.TryGetValue(interaction.Player, out ulong previous))
            {
                if (interaction.Step.Tick <= previous) return new InteractionResult(Id, InteractionReason.Obsolete);
                if (interaction.Step.Tick != previous + 1) _rules.ForgetPlayer(interaction.Player);
            }
            _lastSample[interaction.Player] = interaction.Step.Tick;
            if (_rules.Advance(interaction.Context, interaction.Player, interaction.Generation, interaction.Step.Time,
                interaction.Held, true, interaction.Distance, true, out var request)) _pending.Add(request);
            return new InteractionResult(Id, InteractionReason.InProgress, GetState(interaction.Player).Progress);
        }
        public void CancelInteraction(PlayerId player, ulong generation)
        { _rules?.ForgetPlayer(player); _lastSample.Remove(player); }
        public void ForgetAbsent(PlayerId[] present)
        {
            foreach (var player in new List<PlayerId>(_lastSample.Keys))
                if (Array.IndexOf(present, player) < 0) CancelInteraction(player, 0);
        }
    }
}
