using System;
using Fracture.Contracts;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class EnergyPickup : MonoBehaviour, IPressInteractable, ICampaignActionTarget
    {
        [SerializeField] private EnergyWorldData _catalog;
        [Tooltip("Referencia a un ID Capsule del SO; no es un índice de fila.")]
        [SerializeField] private ulong _catalogId;
        [SerializeField] private GameObject _visible;
        private Func<CampaignActionContext, InteractionReason> _collect;
        private float _amount;
        public float Amount => _amount;
        private EntityId _id;
        public EntityId ActionTargetId => _id;
        public ulong ActionTargetGeneration => 1;
        public ObjectiveId Id => new ObjectiveId(ActionTargetId.Value);
        public string DisplayName => "Cápsula +" + _amount.ToString("0");
        public bool IsConfigured(EnergyWorldData data)
        {
            var rows = data.Capture();
            bool found = false;
            foreach (var row in rows) if (row.Id.Value == _catalogId && row.Kind == EnergyObjectKind.Capsule) found = true;
            bool valid = _catalog == data && found
                && _visible && _visible != gameObject && _visible.transform.IsChildOf(transform)
                && _visible.GetComponentInChildren<Collider>(true) && !_visible.GetComponentInChildren<Collider>(true).isTrigger;
            if (valid) _id = new EntityId(_catalogId);
            return valid;
        }
        public void Bind(float amount, Func<CampaignActionContext, InteractionReason> collect)
        { _amount = amount; _collect = collect; }
        public void Present(bool available) { if (_visible) _visible.SetActive(available); }
        public ObjectiveSnapshot GetState(PlayerId player) => new ObjectiveSnapshot(Id, false, 0);
        public InteractionResult TryInteract(in ValidatedInteraction interaction)
        {
            if (!isActiveAndEnabled || !interaction.Held || _collect == null || interaction.Context.Target != ActionTargetId
                || interaction.Context.TargetGeneration != 1 || interaction.Context.Command.Player != interaction.Player
                || interaction.Context.Command.Generation != interaction.Generation) return new InteractionResult(Id, InteractionReason.Obsolete);
            return new InteractionResult(Id, _collect(interaction.Context));
        }
        public void CancelInteraction(PlayerId player, ulong generation) { }
    }
}
