using System;
using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Conducido por NetResourceWorld/NetMissionState; no añade simulación ni RPC de inventario.</summary>
    [DisallowMultipleComponent]
    public sealed class NetEquipmentAdapter : NetworkBehaviour, IWeaponInventorySource
    {
        [Networked] public ulong EquipmentRun { get; set; }
        [Networked] public ulong EquipmentEpoch { get; set; }
        [Networked] public ulong EquipmentRevision { get; set; }
        [Networked, Capacity(WeaponInventoryCodec.EncodedSize)] public NetworkArray<byte> InventoryBytes => default;
        private NetMissionState _owner;
        private CampaignRuntimePorts _scope;
        private EquipmentSceneConfig _config;
        private WeaponPartPickup[] _parts;
        private EquipmentCarry _carry;
        internal EquipmentCarry Carry => _carry;
        private WeaponInventoryReplica _replica;
        private readonly HashSet<PlayerId> _players = new HashSet<PlayerId>();
        public EquipmentRules Rules { get; private set; }
        public WeaponRecipeCatalog Catalog { get; private set; }
        public WeaponInventorySnapshot Snapshot { get; private set; }
        public event Action<WeaponInventorySnapshot> SnapshotChanged;
        internal void Initialize(NetMissionState owner, EquipmentCarry carry)
        {
            if (_scope != null) return;
            _owner = owner; _scope = owner.Features; _carry = carry;
            var scene = NetMissionWorld.Instance.gameObject.scene;
            _config = EquipmentSceneConfig.FindFor(scene);
            if (!_config) throw new ArgumentException("Falta EquipmentSceneConfig para D058/Equipment.");
            _parts = _config.CaptureParts(_scope.Profile); Catalog = _config.Catalog;
            var boss = BossUnlockSceneConfig.FindFor(scene);
            if (!boss || boss.Level != _config.Level) throw new ArgumentException("Nivel de partes distinto al de B1.");
            if (HasStateAuthority)
            {
                if (!(_scope.Budget is AbilityEconomyRules budget)) throw new ArgumentException("Equipment requiere el presupuesto B2.");
                carry.Enter(_scope.RunId); Rules = new EquipmentRules(_scope, Catalog, _config.Profile, _config.Level, carry.Snapshot);
                budget.CostResolver = Rules; Rules.SnapshotChanged += Publish;
                foreach (var part in _parts) part.Bind(c => Rules.Collect(c));
                Publish(Rules.Snapshot);
            }
            else
            {
                _replica = new WeaponInventoryReplica(Catalog, _scope.RunId);
                foreach (var part in _parts) part.Bind(null);
                Present(WeaponInventoryRules.CreateInitial(Catalog), false);
            }
            _scope.WorldInvalidated += Invalidated;
        }
        internal bool ObservePlayers(List<NetPlayer> players)
        {
            if (Rules == null) return false;
            var remaining = new HashSet<PlayerId>(_players);
            foreach (var player in players) remaining.Remove(new PlayerId(checked((ulong)player.Object.InputAuthority.PlayerId)));
            foreach (var id in remaining) { Rules.RemovePlayer(id); _players.Remove(id); }
            foreach (var player in players)
            {
                var abilities = player.GetComponent<NetAbilities>(); var view = player.GetComponent<NetPlayerEquipment>();
                if (!abilities || !view || !view.isActiveAndEnabled)
                { _owner.RejectResourceConfiguration("Avatar_Red D058/Equipment sin NetPlayerEquipment activo."); return false; }
                var id = new PlayerId(checked((ulong)player.Object.InputAuthority.PlayerId));
                Rules.ObservePlayer(id, abilities.ActionGeneration, abilities.InteractionGeneration,
                    abilities.ResourceActive && !_owner.Completed);
                var source = Rules.SelectionFor(id);
                if (source == null) return false;
                view.Bind(source, _scope); _players.Add(id);
            }
            Publish(Rules.Snapshot); return true;
        }
        internal bool Select(NetAbilities abilities, in NetPlayerInput input)
        {
            if (Rules == null || !input.TrySelection(out var ability)) return false;
            var id = new PlayerId(checked((ulong)abilities.Object.InputAuthority.PlayerId));
            var context = new CampaignActionContext(input.RunId, input.WorldEpoch,
                new CommandId(id, checked((ulong)Runner.Tick.Raw + 1), abilities.ActionGeneration));
            var polarity = input.Buttons.IsSet(NetPlayerInput.ButtonMagneticNegative) ? MagneticPolarity.Negative : MagneticPolarity.Positive;
            return Rules.TrySelect(context, ability, polarity, input.EquipmentSequence, input.ToggleWeapon);
        }
        internal void EndStep()
        {
            if (Rules == null || !_scope.AdmissionOpen) return;
            var players = new List<NetPlayer>();
            foreach (var player in NetPlayer.All)
                if (player && player.Runner == Runner && player.Object && player.Object.IsValid) players.Add(player);
            players.Sort((a, b) => a.Object.InputAuthority.PlayerId.CompareTo(b.Object.InputAuthority.PlayerId));
            ObservePlayers(players);
        }
        public void RestoreEquipment(WeaponInventorySnapshot snapshot)
        { if (!HasStateAuthority || Rules == null) throw new InvalidOperationException("Solo el host restaura equipo."); Rules.Restore(snapshot); }
        internal void PublishRestoredPlayers(List<NetPlayer> players)
        {
            if (!HasStateAuthority || _scope.AdmissionOpen || Rules.WorldEpoch != _scope.WorldEpoch)
                throw new InvalidOperationException("Publicación de equipo fuera de restauración.");
            foreach (var player in players)
            {
                var abilities = player.GetComponent<NetAbilities>();
                var id = new PlayerId(checked((ulong)player.Object.InputAuthority.PlayerId));
                var source = Rules.RestorePlayer(id, abilities.ActionGeneration, abilities.InteractionGeneration);
                player.GetComponent<NetPlayerEquipment>().BindRestored(source, _scope); _players.Add(id);
            }
            PublishCore(Rules.Snapshot, false);
        }
        private void Publish(WeaponInventorySnapshot snapshot)
        {
            if (!_scope.AdmissionOpen || Rules.WorldEpoch != _scope.WorldEpoch) { _carry.Observe(snapshot); return; }
            PublishCore(snapshot, true);
        }
        private void PublishCore(WeaponInventorySnapshot snapshot, bool admitted)
        {
            if (ReferenceEquals(Snapshot, snapshot) && EquipmentRun == _scope.RunId && EquipmentEpoch == _scope.WorldEpoch)
            { if (_presentedAdmission != admitted) Present(snapshot, admitted); return; }
            byte[] bytes = WeaponInventoryCodec.Encode(Catalog, snapshot);
            for (int i = 0; i < bytes.Length; ++i) InventoryBytes.Set(i, bytes[i]);
            EquipmentRun = _scope.RunId; EquipmentEpoch = _scope.WorldEpoch; EquipmentRevision = snapshot.EquipmentRevision;
            _carry.Observe(snapshot); Present(snapshot, admitted);
        }
        private bool _presentedAdmission;
        private void Present(WeaponInventorySnapshot snapshot, bool admitted)
        {
            _presentedAdmission = admitted;
            Snapshot = snapshot;
            var rows = snapshot.Parts;
            if (_scope.Profile.Uses(CampaignSystems.Grenades))
            {
                GrenadeSceneConfig.FindFor(NetMissionWorld.Instance.gameObject.scene)?.PresentParts(snapshot, _parts,
                    admitted && (HasStateAuthority || (_owner.Grenades && _owner.Grenades.GrenadeEpoch == EquipmentEpoch && _owner.Grenades.PartsRevision == snapshot.EquipmentRevision)),
                    HasStateAuthority ? (ushort?)null : _owner.Grenades ? _owner.Grenades.AvailableParts : (ushort)0);
                SnapshotChanged?.Invoke(snapshot); return;
            }
            foreach (var part in _parts) foreach (var row in rows)
                if (row.Id == part.ActionTargetId.Value) part.Present(row, admitted);
            SnapshotChanged?.Invoke(snapshot);
        }
        public override void Render()
        {
            if (_scope == null || HasStateAuthority || !_owner.ProfileCompatible || !_scope.AdmissionOpen
                || EquipmentRun != _scope.RunId || EquipmentEpoch != _scope.WorldEpoch
                || (_replica.Snapshot != null && _replica.WorldEpoch == EquipmentEpoch
                    && _replica.Snapshot.EquipmentRevision >= EquipmentRevision)) return;
            var bytes = new byte[WeaponInventoryCodec.EncodedSize];
            for (int i = 0; i < bytes.Length; ++i) bytes[i] = InventoryBytes[i];
            if (!WeaponInventoryCodec.TryDecode(Catalog, bytes, out var snapshot) || snapshot.EquipmentRevision != EquipmentRevision
                || !_replica.TryApply(EquipmentRun, EquipmentEpoch, snapshot))
            { _owner.RejectResourceConfiguration("Inventario incompatible con el anfitrión."); return; }
            Present(snapshot, true);
        }
        private void Invalidated(ulong epoch) { if (Snapshot != null) Present(Snapshot, false); }
        internal void Shutdown()
        {
            if (_scope == null) return;
            _scope.WorldInvalidated -= Invalidated;
            if (_scope.Budget is AbilityEconomyRules budget && ReferenceEquals(budget.CostResolver, Rules)) budget.CostResolver = null;
            if (Rules != null) { _carry.Observe(Rules.Snapshot); Rules.SnapshotChanged -= Publish; Rules.Dispose(); Rules = null; }
            if (_parts != null) foreach (var part in _parts) if (part) part.Bind(null);
            _scope = null; _players.Clear();
        }
        public override void Despawned(NetworkRunner runner, bool hasState) => Shutdown();
    }
}
