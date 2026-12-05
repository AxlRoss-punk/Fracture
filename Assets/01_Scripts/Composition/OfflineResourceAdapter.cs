using System;
using System.Collections.Generic;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using Fracture.UI;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Offline
{
    /// <summary>El driver entrega reloj y fase; este adaptador no tiene Update ni FixedUpdate.</summary>
    [DisallowMultipleComponent]
    public sealed class OfflineResourceAdapter : MonoBehaviour
    {
        [SerializeField] private EnergyHudView _hud;
        private static EnergyCarry _carry = new EnergyCarry();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCarry() => _carry = new EnergyCarry();
        private OfflineSimulationDriver _driver;
        private EnergySceneConfig _config;
        private EnergySettings _settings;
        private LevelId _level;
        private EnergyPickup[] _capsules;
        private BreakableProp[] _props;
        private EntityId[] _propIds;
        private EnergyObjectDefinition[] _catalog;
        private readonly Dictionary<SentinelController, Action<SentinelNeutralized>> _subscriptions = new Dictionary<SentinelController, Action<SentinelNeutralized>>();
        public EnergyRules Energy { get; private set; }
        public AbilityEconomyRules Budget { get; private set; }
        public EnergyPickupRules World { get; private set; }
        public void Initialize(OfflineSimulationDriver driver)
        {
            if (driver.Features == null || !driver.Features.Profile.Uses(CampaignSystems.Energy)) return;
            _driver = driver; _config = EnergySceneConfig.FindFor(gameObject.scene);
            if (!_config) throw new ArgumentException("Falta EnergySceneConfig para D058/Energy.");
            _capsules = _config.CapturePickups(); _catalog = _config.Catalog.Capture();
            var ids = new List<EntityId>(); foreach (var row in _catalog) if (row.Kind == EnergyObjectKind.Breakable) ids.Add(row.Id);
            _propIds = ids.ToArray(); _props = BreakableSceneConfig.CaptureFor(gameObject.scene, _propIds);
            var scope = driver.Features; var settings = _settings = _config.Settings; _level = _config.Catalog.Level;
            var bossConfig = Fracture.Missions.BossUnlockSceneConfig.FindFor(gameObject.scene);
            if (bossConfig && bossConfig.Level != _level) throw new ArgumentException("El catálogo de recargas pertenece a otro nivel.");
            _carry.Enter(scope.RunId); var inherited = _carry.GetPersonal(1, settings); var world = _carry.GetWorld(_level);
            Energy = new EnergyRules(driver.Abilities.State.Player, driver.Abilities.Generation, settings, inherited.Energy);
            Energy.Restore(inherited.Energy, inherited.Delay, driver.SimulationTime);
            Budget = new AbilityEconomyRules(scope, settings); Budget.Register(Energy); scope.BindBudget(Budget);
            World = new EnergyPickupRules(scope, settings, _catalog, world.Snapshot, world.Rewarded); World.Register(Energy, driver.Shield);
            scope.BindResources(Energy.Player, Energy); World.Changed += Present;
            scope.WorldInvalidated += OnInvalidated;
            BindWorld(); Present(World.Snapshot);
            if (_hud) _hud.Bind(Energy, settings, () => _driver.SimulationTime, driver.Features,
                ability => Budget.TryCost(scope.Context(new CommandId(Energy.Player, 1, Energy.Generation)), ability, out var cost) ? cost : (float?)null);
        }
        private void BindWorld()
        {
            var scope = _driver.Features;
            foreach (var capsule in _capsules) capsule.Bind(_settings.Capsule, c => World.Collect(c));
            for (int i = 0; i < _props.Length; ++i) _props[i].Bind(_propIds[i], scope.WorldEpoch,
                c => World.BreakFromShot(c), (id, epoch, impulse) => World.BreakFromImpact(id, epoch, impulse), _settings.BreakImpulse);
            foreach (var sentinel in _driver.CaptureSentinels())
            {
                if (!sentinel || _subscriptions.ContainsKey(sentinel)) continue;
                ulong epoch = scope.WorldEpoch;
                Action<SentinelNeutralized> handler = e =>
                {
                    World.RewardNeutralization(e.Sentinel, epoch);
                    _carry.Observe(_level, World);
                };
                sentinel.Neutralized += handler; _subscriptions.Add(sentinel, handler);
            }
        }
        public void BeginStep(in SimulationStep step, bool active, bool regenerate, AbilityKind selected)
        {
            if (Energy == null) return;
            Budget.SetTime(step.Time);
            var selection = _driver.Equipment?.SelectionFor(Energy.Player)?.Selection;
            Energy.Observe(_driver.Abilities.Generation, active, weapon: selection?.Weapon ?? WeaponKind.Base,
                ability: selection.HasValue ? (selection.Value.Ability == AbilityKind.None ? AbilityKind.BaseShot : selection.Value.Ability) : selected,
                health: _driver.Health?.Snapshot.Health ?? (_driver.Life?.State == PlayerLifeState.Downed ? 0 : 1));
            Energy.Advance(step.Time, regenerate);
            foreach (var prop in _props) prop.ConsumeImpact();
        }
        public void EndStep(bool active)
        {
            if (Energy == null) return;
            var selection = _driver.Equipment?.SelectionFor(Energy.Player)?.Selection;
            Energy.Observe(_driver.Abilities.Generation, active, weapon: selection?.Weapon ?? Energy.Resources.Weapon,
                ability: selection.HasValue ? (selection.Value.Ability == AbilityKind.None ? AbilityKind.BaseShot : selection.Value.Ability) : Energy.Resources.Ability,
                health: _driver.Health?.Snapshot.Health ?? (_driver.Life?.State == PlayerLifeState.Downed ? 0 : 1));
            _carry.Observe(1, Energy.Resources, _driver.SimulationTime); _carry.Observe(_level, World);
        }
        private void Present(EnergyWorldSnapshot state)
        {
            foreach (var capsule in _capsules) capsule.Present(EnergyPickupRules.IsAvailable(_catalog, state, capsule.ActionTargetId));
            for (int i = 0; i < _props.Length; ++i) _props[i].Present(EnergyPickupRules.IsBroken(_catalog, state, _propIds[i]));
        }
        public void RestoreResources(float energy, double delay, EnergyWorldSnapshot world, EntityId[] rewarded, double now)
        {
            if (Energy == null || _driver.Features.AdmissionOpen) throw new InvalidOperationException("Restaurar recursos requiere admisión cerrada.");
            Budget.SetTime(now); Energy.Restore(energy, delay, now); World.Restore(world, rewarded);
            _carry.Observe(1, Energy.Resources, now); _carry.Observe(_level, World);
        }
        public void RestoreRoleReserve(float host, float companion)
        {
            if (Energy == null || _driver.Features.AdmissionOpen) throw new InvalidOperationException("Restaurar roles requiere admisión cerrada.");
            _carry.RestoreRoles(host, companion);
        }
        private void OnInvalidated(ulong epoch)
        { UnbindWorld(); BindWorld(); }
        private void UnbindWorld()
        {
            foreach (var pair in _subscriptions) if (pair.Key) pair.Key.Neutralized -= pair.Value;
            _subscriptions.Clear();
            if (_capsules != null) foreach (var capsule in _capsules) if (capsule) capsule.Bind(0, null);
            if (_props != null) foreach (var prop in _props) if (prop) prop.Bind(default, 0, null, null);
        }
        private void OnDestroy()
        {
            if (_hud) _hud.Unbind();
            UnbindWorld();
            if (_driver && _driver.Features != null) _driver.Features.WorldInvalidated -= OnInvalidated;
            if (World != null) World.Changed -= Present;
        }
    }
}
