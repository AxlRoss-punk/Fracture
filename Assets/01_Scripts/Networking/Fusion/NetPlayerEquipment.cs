using System;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    [DisallowMultipleComponent]
    public sealed class NetPlayerEquipment : NetworkBehaviour, IWeaponSelectionSource
    {
        [Networked] public ulong SelectionRun { get; set; }
        [Networked] public ulong SelectionEpoch { get; set; }
        [Networked] public ulong SelectionGeneration { get; set; }
        [Networked] public ulong SelectionRevision { get; set; }
        [Networked] public WeaponKind Weapon { get; set; }
        [Networked] public AbilityKind Ability { get; set; }
        [Networked] public MagneticPolarity Polarity { get; set; }
        public WeaponSelectionSnapshot Selection { get; private set; }
        public event Action<WeaponSelectionSnapshot> SelectionChanged;
        private IWeaponSelectionSource _source;
        private CampaignRuntimePorts _scope;
        private ulong _boundEpoch;
        private WeaponSelectionReplica _replica;
        internal void Bind(IWeaponSelectionSource source, CampaignRuntimePorts scope)
        {
            if (ReferenceEquals(_source, source) && _scope == scope && _boundEpoch == scope.WorldEpoch) return;
            Release(); _source = source; _scope = scope; _boundEpoch = scope.WorldEpoch;
            source.SelectionChanged += Publish; Publish(source.Selection);
        }
        // La época se captura al enlazar: un escritor retirado nunca publica bajo una época nueva.
        private void Publish(WeaponSelectionSnapshot state)
        {
            if (!HasStateAuthority || _scope == null || !_scope.AdmissionOpen || _boundEpoch != _scope.WorldEpoch) return;
            PublishCore(state);
        }
        internal void BindRestored(IWeaponSelectionSource source, CampaignRuntimePorts scope)
        {
            if (!HasStateAuthority || scope.AdmissionOpen) throw new InvalidOperationException("Publicación segura fuera de restauración.");
            Bind(source, scope); PublishCore(source.Selection);
        }
        private void PublishCore(WeaponSelectionSnapshot state)
        {
            SelectionRun = _scope.RunId; SelectionEpoch = _boundEpoch;
            SelectionGeneration = state.Generation; SelectionRevision = state.Revision;
            Weapon = state.Weapon; Ability = state.Ability; Polarity = state.Polarity;
            Selection = state; SelectionChanged?.Invoke(state);
        }
        public override void Render()
        {
            if (HasStateAuthority) return;
            var mission = NetMissionState.Current;
            if (!mission || mission.Runner != Runner || !mission.ProfileCompatible || mission.Features == null
                || !mission.Features.Profile.Uses(CampaignSystems.Equipment) || !mission.Features.AdmissionOpen
                || SelectionRun != mission.RunId || SelectionEpoch != mission.Features.WorldEpoch || SelectionGeneration == 0) return;
            var player = new PlayerId(checked((ulong)Object.InputAuthority.PlayerId));
            if (_replica == null) _replica = new WeaponSelectionReplica(mission.RunId, player);
            try
            {
                var state = new WeaponSelectionSnapshot(player, SelectionGeneration, SelectionRevision, Weapon, Ability, Polarity);
                if (_replica.TryApply(SelectionRun, SelectionEpoch, mission.Features.WorldEpoch, state))
                { Selection = state; SelectionChanged?.Invoke(state); }
            }
            catch (ArgumentException) { mission.RejectResourceConfiguration("Selección de equipo incompatible con el anfitrión."); }
        }
        internal void Release()
        { if (_source != null) _source.SelectionChanged -= Publish; _source = null; _scope = null; }
        public override void Despawned(NetworkRunner runner, bool hasState) { Release(); _replica = null; }
    }
}
