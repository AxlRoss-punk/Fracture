using System;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Foto personal persistente del host; una entrada tardía recibe el valor vigente.</summary>
    [DisallowMultipleComponent]
    public sealed class NetPlayerResources : NetworkBehaviour, IPlayerResourceSource, IEnergyActivitySource
    {
        [Networked] public ulong ResourceEpoch { get; set; }
        [Networked] public ulong ResourceRevision { get; set; }
        [Networked] public ulong ResourceGeneration { get; set; }
        [Networked] public float Energy { get; set; }
        [Networked] public float Health { get; set; }
        [Networked] public double RegenerationAt { get; set; }
        [Networked] public AbilityKind Selection { get; set; }
        [Networked] public WeaponKind Weapon { get; set; }
        [Networked] public float SelectedCost { get; set; }
        [Networked] public NetworkBool EnergyActive { get; set; }
        public bool IsEnergyActive { get; private set; }
        public event Action<bool> EnergyActivityChanged;
        private EnergyRules _source;
        private CampaignRuntimePorts _scope;
        private ulong _shownEpoch, _shownRevision;
        private bool _shown;
        public PlayerResourceSnapshot Resources { get; private set; }
        public event Action<PlayerResourceSnapshot> ResourcesChanged;
        internal void Bind(EnergyRules source, CampaignRuntimePorts scope)
        {
            Release(); _source = source; _scope = scope;
            _source.ResourcesChanged += Publish; Publish(source.Resources);
            scope.BindResources(source.Player, this);
        }
        internal void Publish(PlayerResourceSnapshot state)
        {
            if (!HasStateAuthority || _scope == null) return;
            ResourceEpoch = _scope.WorldEpoch; ResourceRevision = state.Revision;
            ResourceGeneration = state.Generation; Energy = state.Energy; Health = state.Health;
            RegenerationAt = state.RegenerationAt; Selection = state.Ability; Weapon = state.Weapon;
            SetActivity(_source != null && _source.Active); EnergyActive = IsEnergyActive;
            Resources = state; ResourcesChanged?.Invoke(state);
        }
        public override void Render()
        {
            if (HasStateAuthority) return;
            var mission = NetMissionState.Current;
            if (!mission || mission.Runner != Runner || !mission.ProfileCompatible || mission.Features == null
                || !mission.Features.Profile.Uses(CampaignSystems.Energy) || ResourceGeneration == 0
                || ResourceEpoch != mission.WorldEpoch || !mission.Features.AdmissionOpen) return;
            if (_shown && (_shownEpoch > ResourceEpoch || (_shownEpoch == ResourceEpoch && _shownRevision >= ResourceRevision))) return;
            var id = new PlayerId(checked((ulong)Object.InputAuthority.PlayerId));
            if (!float.IsFinite(Energy) || Energy < 0 || !float.IsFinite(Health) || Health < 0
                || !double.IsFinite(RegenerationAt) || RegenerationAt < 0) return;
            Resources = new PlayerResourceSnapshot(id, ResourceGeneration, ResourceRevision, Health, Energy, Weapon, Selection, RegenerationAt);
            SetActivity(EnergyActive);
            _shown = true; _shownEpoch = ResourceEpoch; _shownRevision = ResourceRevision;
            if (!ReferenceEquals(_scope, mission.Features))
            { Release(); _scope = mission.Features; _scope.BindResources(id, this); }
            ResourcesChanged?.Invoke(Resources);
        }
        internal void Release()
        {
            if (_source != null) _source.ResourcesChanged -= Publish;
            if (_scope != null && _scope.AdmissionOpen && Resources.Player.IsValid) _scope.UnbindResources(Resources.Player, this);
            _source = null; _scope = null;
        }
        private void SetActivity(bool active)
        { if (IsEnergyActive == active) return; IsEnergyActive = active; EnergyActivityChanged?.Invoke(active); }
        public override void Despawned(NetworkRunner runner, bool hasState) => Release();
    }
}
