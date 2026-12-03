using System;
using Fracture.Contracts;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class WeaponPartPickup : MonoBehaviour, IPressInteractable, ICampaignActionTarget
    {
        [SerializeField] private WeaponRecipeData _catalog;
        [SerializeField] private ulong _partId;
        [SerializeField] private GameObject _visible;
        private Func<CampaignActionContext, WeaponPickupResult> _collect;
        private bool _available;
        public EntityId ActionTargetId => new EntityId(_partId);
        public ulong ActionTargetGeneration { get; private set; }
        public ObjectiveId Id => DeviceAssemblySnapshot.InteractionId(_partId);
        public string DisplayName => "Parte " + _partId;
        public bool IsConfigured(WeaponRecipeData data, LevelId level)
        {
            var recipe = data.CreateCatalog().FindPart(_partId);
            var collider = _visible ? _visible.GetComponentInChildren<Collider>(true) : null;
            return _catalog == data && recipe != null && recipe.Level == level
                && _visible != gameObject && _visible && _visible.transform.IsChildOf(transform)
                && collider && !collider.isTrigger;
        }
        public void Bind(Func<CampaignActionContext, WeaponPickupResult> collect) => _collect = collect;
        public void Present(WeaponPartSnapshot part, bool admitted)
        {
            if (part.Id != _partId) throw new ArgumentException("Foto de otra parte.");
            ActionTargetGeneration = part.Generation;
            _available = admitted && part.State == WeaponPartState.Available;
            if (_visible) _visible.SetActive(_available);
        }
        public ObjectiveSnapshot GetState(PlayerId player) => new ObjectiveSnapshot(Id, !_available, _available ? 0 : 1);
        public InteractionResult TryInteract(in ValidatedInteraction interaction)
        {
            if (!isActiveAndEnabled || !_available || !interaction.Held || _collect == null
                || interaction.Context.Target != ActionTargetId || interaction.Context.TargetGeneration != ActionTargetGeneration
                || interaction.Context.Command.Player != interaction.Player || interaction.Context.Command.Generation != interaction.Generation)
                return new InteractionResult(Id, InteractionReason.Obsolete);
            var result = _collect(interaction.Context);
            return new InteractionResult(Id, result == WeaponPickupResult.Accepted ? InteractionReason.Activated
                : result == WeaponPickupResult.Obsolete ? InteractionReason.Obsolete
                : result == WeaponPickupResult.Inactive ? InteractionReason.InactivePlayer : InteractionReason.Invalid);
        }
        public void CancelInteraction(PlayerId player, ulong generation) { }
    }
}
