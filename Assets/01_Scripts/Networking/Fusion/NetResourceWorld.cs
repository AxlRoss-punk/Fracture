using System;
using System.Collections.Generic;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using Fusion;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Adaptador del ámbito de NetMissionState. Cierra entradas D058/Energy antes de viento, magnetismo e IA.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-150)]
    public sealed class NetResourceWorld : NetworkBehaviour, IAfterTick
    {
        private sealed class Actor
        {
            public NetAbilities Abilities;
            public NetPlayerResources View;
            public EnergyRules Energy;
            public int Slot;
        }
        [Networked] public ulong ResourceEpoch { get; set; }
        [Networked] public ulong ResourceRevision { get; set; }
        [Networked] public ulong BrokenMask { get; set; }
        [Networked] public ulong CollectedMask { get; set; }
        private NetMissionState _owner;
        private CampaignRuntimePorts _scope;
        private EnergySceneConfig _config;
        private EnergySettings _settings;
        private LevelId _level;
        private EnergyObjectDefinition[] _catalog;
        private EnergyPickup[] _capsules;
        private BreakableProp[] _props;
        private EntityId[] _propIds;
        private EnergyCarry _carry;
        private EnergyWorldReplica _replica;
        private readonly Dictionary<PlayerId, Actor> _actors = new Dictionary<PlayerId, Actor>();
        private readonly Dictionary<SentinelController, Action<SentinelNeutralized>> _sentinels = new Dictionary<SentinelController, Action<SentinelNeutralized>>();
        private bool _rebind, _initialized;
        private ulong _shownEpoch, _shownRevision;
        public AbilityEconomyRules Budget { get; private set; }
        public EnergyPickupRules World { get; private set; }
        internal void Initialize(NetMissionState owner, EnergyCarry carry)
        {
            if (_initialized) return;
            _owner = owner; _scope = owner.Features; _carry = carry;
            var scene = NetMissionWorld.Instance.gameObject.scene;
            _config = EnergySceneConfig.FindFor(scene);
            if (!_config) throw new ArgumentException("Falta EnergySceneConfig para D058/Energy.");
            _capsules = _config.CapturePickups(); _catalog = _config.Catalog.Capture();
            _settings = _config.Settings; _level = _config.Catalog.Level;
            var bossConfig = Fracture.Missions.BossUnlockSceneConfig.FindFor(scene);
            if (bossConfig && bossConfig.Level != _level) throw new ArgumentException("El catálogo de recargas pertenece a otro nivel.");
            var ids = new List<EntityId>(); foreach (var row in _catalog) if (row.Kind == EnergyObjectKind.Breakable) ids.Add(row.Id);
            _propIds = ids.ToArray(); _props = BreakableSceneConfig.CaptureFor(scene, _propIds);
            if (HasStateAuthority)
            {
                _carry.Enter(_scope.RunId); var inherited = _carry.GetWorld(_level);
                Budget = new AbilityEconomyRules(_scope, _settings); _scope.BindBudget(Budget);
                World = new EnergyPickupRules(_scope, _settings, _catalog, inherited.Snapshot, inherited.Rewarded);
                World.Changed += Publish; _scope.WorldInvalidated += Invalidated;
                BindProps(); Publish(World.Snapshot);
            }
            else
            {
                _replica = new EnergyWorldReplica(_scope.RunId, _catalog);
                foreach (var capsule in _capsules) { capsule.Bind(_settings.Capsule, null); capsule.Present(false); }
                foreach (var prop in _props) prop.Bind(default, 0, null, null);
            }
            _initialized = true;
        }
        private void BindProps()
        {
            foreach (var capsule in _capsules) capsule.Bind(_settings.Capsule, c => World.Collect(c));
            for (int i = 0; i < _props.Length; ++i) _props[i].Bind(_propIds[i], _scope.WorldEpoch,
                c => World.BreakFromShot(c), (id, epoch, impulse) => World.BreakFromImpact(id, epoch, impulse), _settings.BreakImpulse);
        }
        private void SyncSentinels()
        {
            foreach (var sentinel in NetSentinel.All)
            {
                if (!sentinel || _sentinels.ContainsKey(sentinel) || sentinel.GetComponent<NetSentinel>().Runner != Runner) continue;
                ulong epoch = _scope.WorldEpoch;
                Action<SentinelNeutralized> handler = e =>
                {
                    if (!_scope.AdmissionOpen || epoch != _scope.WorldEpoch) return;
                    RemoveAbsent(Players());
                    World.RewardNeutralization(e.Sentinel, epoch); _carry.Observe(_level, World);
                };
                sentinel.Neutralized += handler; _sentinels.Add(sentinel, handler);
            }
        }
        private List<NetPlayer> Players()
        {
            var players = new List<NetPlayer>();
            foreach (var player in NetPlayer.All) if (player && player.Runner == Runner && player.Object && player.Object.IsValid) players.Add(player);
            players.Sort((a, b) => a.Object.InputAuthority.PlayerId.CompareTo(b.Object.InputAuthority.PlayerId)); return players;
        }
        public void AfterTick()
        {
            if (!_initialized || !HasStateAuthority || !Runner.IsForward) return;
            var step = new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime, (double)Runner.Tick.Raw * Runner.DeltaTime);
            var players = Players();
            if (_owner.HealthConfig)
            {
                try
                {
                    foreach (var player in players)
                    {
                        var life = player.GetComponent<NetLife>();
                        if (!life) throw new ArgumentException("Avatar Health sin NetLife.");
                        life.InitializeHealth(_owner.HealthConfig);
                        life.StepShield(step);
                    }
                }
                catch (Exception error) when (error is ArgumentException || error is InvalidOperationException)
                { _owner.RejectResourceConfiguration(error.Message); return; }
            }
            // R completo invalida todas las órdenes de este paso antes de conceder recursos o aplicar habilidades.
            foreach (var player in players) player.GetComponent<NetLife>()?.PrepareNexusRetry(step);
            if (!_scope.AdmissionOpen || NetMissionWorld.Instance.IsRestarting
                // BlocksGameplay no sale aquí: la restauración del host espera estos recursos enlazados (B8 humo N2/N3 2P).
                // Mientras bloquea, active=false congela la energía y la salida posterior impide usar habilidades.
                || (_owner.Saves && _owner.Saves.FullRestartRequested)
                || (FusionCampaignAdapter.ForRunner(Runner)?.RestartPending(step.Tick) ?? false)) return;
            if (_rebind) { ClearActors(); _rebind = false; BindProps(); }
            if (_scope.Profile.Uses(CampaignSystems.Equipment)
                && (!_owner.Equipment || !_owner.Equipment.ObservePlayers(players))) return;
            RemoveAbsent(players); Budget.SetTime(step.Time);
            foreach (var player in players)
            {
                var id = new PlayerId(checked((ulong)player.Object.InputAuthority.PlayerId));
                var abilities = player.GetComponent<NetAbilities>();
                var view = player.GetComponent<NetPlayerResources>();
                if (!abilities || !abilities.IsHostInitialized || !view || !view.isActiveAndEnabled)
                { _owner.RejectResourceConfiguration("Avatar D058/Energy sin NetAbilities o NetPlayerResources."); return; }
                if (!_actors.TryGetValue(id, out var actor))
                {
                    int slot = player.Object.InputAuthority == Runner.LocalPlayer ? 1 : 2;
                    var initial = _carry.GetPersonal(slot, _settings);
                    var energy = new EnergyRules(id, abilities.ActionGeneration, _settings, initial.Energy);
                    energy.Restore(initial.Energy, initial.Delay, step.Time);
                    actor = new Actor { Abilities = abilities, View = view, Energy = energy, Slot = slot };
                    _actors.Add(id, actor); Budget.Register(energy); World.Register(energy, player.GetComponent<NetLife>()?.ShieldRules); view.Bind(energy, _scope);
                }
                bool active = player.CampaignReady && !(player.GetComponent<NetLife>()?.IsDowned ?? false) && !_owner.Completed
                    && (!_owner.Saves || !_owner.Saves.BlocksGameplay);
                var selection = _owner.Equipment?.Rules?.SelectionFor(id)?.Selection;
                actor.Energy.Observe(abilities.ActionGeneration, active, weapon: selection?.Weapon ?? WeaponKind.Base,
                    ability: selection.HasValue ? (selection.Value.Ability == AbilityKind.None ? AbilityKind.BaseShot : selection.Value.Ability) : abilities.ResourceSelection,
                    health: player.GetComponent<NetLife>()?.HealthEnabled == true ? player.GetComponent<NetLife>().Health
                        : player.GetComponent<NetLife>()?.IsDowned == true ? 0 : 1);
                actor.Energy.Advance(step.Time, active);
            }
            if (_owner.Saves && _owner.Saves.BlocksGameplay) return;
            SyncSentinels(); foreach (var prop in _props) prop.ConsumeImpact();
            // El menor jugador decide primero una recogida disputada. E precede a Fire dentro de cada entrada.
            foreach (var player in players) player.GetComponent<NetAbilities>().ResolveResourceStep();
            _owner.Grenades?.Step(step);
        }
        /// <summary>NetMissionState lo llama después de resolver todas las vidas y la victoria.</summary>
        internal void EndStep()
        {
            if (!_initialized || !HasStateAuthority || _rebind) return;
            foreach (var actor in _actors.Values)
            {
                if (!actor.Abilities) continue;
                bool active = actor.Abilities.ResourceActive && !_owner.Completed && _scope.AdmissionOpen;
                var selection = _owner.Equipment?.Rules?.SelectionFor(actor.Energy.Player)?.Selection;
                actor.Energy.Observe(actor.Abilities.ActionGeneration, active, weapon: selection?.Weapon ?? WeaponKind.Base,
                    ability: selection.HasValue ? (selection.Value.Ability == AbilityKind.None ? AbilityKind.BaseShot : selection.Value.Ability) : actor.Abilities.ResourceSelection,
                    health: actor.Abilities.GetComponent<NetLife>()?.HealthEnabled == true ? actor.Abilities.GetComponent<NetLife>().Health
                        : actor.Abilities.GetComponent<NetLife>()?.IsDowned == true ? 0 : 1);
                var context = _scope.Context(new CommandId(actor.Energy.Player, 1, actor.Energy.Generation));
                actor.View.SelectedCost = Budget.TryCost(context, actor.Energy.Resources.Ability, out float cost) ? cost : 0;
                actor.View.Publish(actor.Energy.Resources);
                _carry.Observe(actor.Slot, actor.Energy.Resources, Budget.Time);
            }
            _carry.Observe(_level, World); Publish(World.Snapshot);
        }
        private void RemoveAbsent(List<NetPlayer> players)
        {
            var remove = new List<PlayerId>();
            foreach (var entry in _actors)
            {
                bool found = false;
                foreach (var player in players) if (player.GetComponent<NetAbilities>() == entry.Value.Abilities) { found = true; break; }
                if (!found) remove.Add(entry.Key);
            }
            foreach (var id in remove) Remove(id);
        }
        public void RestorePersonal(PlayerId player, float energy, double delay, double now)
        {
            if (!HasStateAuthority || _scope.AdmissionOpen || !_actors.TryGetValue(player, out var actor))
                throw new InvalidOperationException("Restaurar recursos personales requiere host, jugador y admisión cerrada.");
            Budget.SetTime(now); actor.Energy.Restore(energy, delay, now);
            _carry.Observe(actor.Slot, actor.Energy.Resources, now);
        }
        public void RestoreWorld(EnergyWorldSnapshot world, EntityId[] rewarded)
        {
            if (!HasStateAuthority || _scope.AdmissionOpen) throw new InvalidOperationException("Restaurar mundo requiere host y admisión cerrada.");
            World.Restore(world, rewarded); _carry.Observe(_level, World);
        }
        public CampaignRoleEnergy[] CaptureRoleEnergy()
        {
            float host = _carry.GetPersonal(1, _settings).Energy, companion = _carry.GetPersonal(2, _settings).Energy;
            foreach (var actor in _actors.Values)
                if (actor.Slot == 1) host = actor.Energy.Resources.Energy; else companion = actor.Energy.Resources.Energy;
            return new[] { new CampaignRoleEnergy(CampaignPlayerRole.Host, host), new CampaignRoleEnergy(CampaignPlayerRole.Companion, companion) };
        }
        public void RestoreRoleReserve(float host, float companion)
        {
            if (!HasStateAuthority || _scope.AdmissionOpen) throw new InvalidOperationException("Restaurar roles requiere host cerrado.");
            _carry.RestoreRoles(host, companion);
        }
        internal void PublishRestoredResources()
        {
            if (!HasStateAuthority || _scope.AdmissionOpen) throw new InvalidOperationException("Publicación fuera de restauración.");
            foreach (var actor in _actors.Values)
            {
                actor.Energy.Observe(actor.Abilities.ActionGeneration, false, weapon: WeaponKind.Base,
                    ability: AbilityKind.BaseShot, health: 1);
                actor.View.Publish(actor.Energy.Resources);
            }
            Publish(World.Snapshot);
        }
        private void Remove(PlayerId id)
        {
            var actor = _actors[id];
            _carry.Observe(actor.Slot, actor.Energy.Resources, Budget.Time);
            if (actor.View) actor.View.Release();
            if (_scope.AdmissionOpen) _scope.UnbindResources(id, actor.View);
            Budget.Remove(id); World.Remove(id); _actors.Remove(id);
        }
        private void ClearActors() { foreach (var id in new List<PlayerId>(_actors.Keys)) Remove(id); }
        private void Publish(EnergyWorldSnapshot snapshot)
        {
            ResourceEpoch = _scope.WorldEpoch; ResourceRevision = snapshot.Revision;
            BrokenMask = snapshot.Broken; CollectedMask = snapshot.Collected; Present(snapshot);
        }
        private void Present(EnergyWorldSnapshot snapshot)
        {
            foreach (var capsule in _capsules) capsule.Present(EnergyPickupRules.IsAvailable(_catalog, snapshot, capsule.ActionTargetId));
            for (int i = 0; i < _props.Length; ++i) _props[i].Present(EnergyPickupRules.IsBroken(_catalog, snapshot, _propIds[i]));
        }
        public override void Render()
        {
            if (!_initialized || HasStateAuthority || ResourceEpoch != _scope.WorldEpoch || !_scope.AdmissionOpen
                || _shownEpoch > ResourceEpoch || (_shownEpoch == ResourceEpoch && _shownRevision >= ResourceRevision)) return;
            var snapshot = new EnergyWorldSnapshot(ResourceRevision, BrokenMask, CollectedMask);
            if (!_replica.TryApply(_scope.RunId, ResourceEpoch, snapshot))
            { _owner.RejectResourceConfiguration("Estado de recargas incompatible con el anfitrión."); return; }
            _shownEpoch = ResourceEpoch; _shownRevision = ResourceRevision;
            Present(snapshot);
        }
        private void Invalidated(ulong epoch)
        {
            _rebind = true;
            foreach (var life in NetLife.All) if (life && life.Runner == Runner) life.ShieldRules?.Restore();
            var step = new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime, Runner.Tick.Raw * (double)Runner.DeltaTime);
            foreach (var sentinel in NetSentinel.All)
                if (sentinel && sentinel.GetComponent<NetSentinel>().Runner == Runner) sentinel.ResetBeam(step);
            foreach (var actor in _actors.Values)
            {
                actor.Energy.Observe(actor.Energy.Generation, false, weapon: actor.Energy.Resources.Weapon, ability: actor.Energy.Resources.Ability, health: actor.Energy.Resources.Health);
                _carry.Observe(actor.Slot, actor.Energy.Resources, Budget.Time);
            }
            foreach (var pair in _sentinels) if (pair.Key) pair.Key.Neutralized -= pair.Value;
            _sentinels.Clear();
        }
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (!_initialized) return;
            if (Budget != null) { ClearActors(); _carry.Observe(_level, World); World.Changed -= Publish; _scope.WorldInvalidated -= Invalidated; }
            foreach (var pair in _sentinels) if (pair.Key) pair.Key.Neutralized -= pair.Value;
            _sentinels.Clear();
            foreach (var capsule in _capsules) if (capsule) capsule.Bind(0, null);
            foreach (var prop in _props) if (prop) prop.Bind(default, 0, null, null);
            _initialized = false;
        }
    }
}
