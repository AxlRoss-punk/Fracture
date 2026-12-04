using System;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.UI;
using UnityEngine;

namespace Fracture.Offline
{
    /// <summary>Sin reloj propio: el driver ordena selección, E y habilidades.</summary>
    [DisallowMultipleComponent]
    public sealed class OfflineEquipmentAdapter : MonoBehaviour
    {
        [SerializeField] private InventoryView _hud;
        private static EquipmentCarry _carry = new EquipmentCarry();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCarry() => _carry = new EquipmentCarry();
        private OfflineSimulationDriver _driver;
        private PlayerInputReader _input;
        private CampaignRuntimePorts _scope;
        private EquipmentSceneConfig _config;
        private WeaponPartPickup[] _parts;
        private IWeaponSelectionSource _shownSelection;
        private OfflineGrenadeAdapter _grenades;
        public EquipmentRules Rules { get; private set; }
        public void Initialize(OfflineSimulationDriver driver, PlayerInputReader input)
        {
            if (driver.Features == null || !driver.Features.Profile.Uses(CampaignSystems.Equipment)) return;
            _driver = driver; _input = input; _scope = driver.Features;
            _config = EquipmentSceneConfig.FindFor(gameObject.scene);
            if (!_config || driver.Interactions == null || !(_scope.Budget is AbilityEconomyRules))
                throw new ArgumentException("Equipment requiere configuración, interacción y presupuesto B2.");
            _parts = _config.CaptureParts(_scope.Profile);
            var boss = BossUnlockSceneConfig.FindFor(gameObject.scene);
            if (!boss || boss.Level != _config.Level) throw new ArgumentException("Nivel de partes distinto al de B1.");
            _carry.Enter(_scope.RunId);
            Rules = new EquipmentRules(_scope, _config.Catalog, _config.Profile, _config.Level, _carry.Snapshot);
            ((AbilityEconomyRules)_scope.Budget).CostResolver = Rules;
            Rules.SnapshotChanged += Present; _scope.WorldInvalidated += Invalidated;
            foreach (var part in _parts) part.Bind(c => Rules.Collect(c));
            input.ConfigureEquipment(true); input.InventoryToggled += ToggleInventory;
            if (_scope.Profile.Uses(CampaignSystems.Grenades))
            {
                _grenades = GetComponent<OfflineGrenadeAdapter>();
                if (!_grenades || !_grenades.isActiveAndEnabled) throw new ArgumentException("Falta OfflineGrenadeAdapter activo.");
                _grenades.Initialize(driver, input, _carry);
            }
            Present(Rules.Snapshot);
        }
        public void BeginStep(in PlayerInputFrame input, in SimulationStep step, bool active)
        {
            if (Rules == null) return;
            EndStep(active);
            var player = _driver.Abilities.State.Player;
            if (active) Rules.TrySelect(_scope.Context(new CommandId(player, checked(step.Tick + 1), _driver.Abilities.Generation)),
                input.SelectedAbility, input.MagneticPolarity, input.EquipmentSequence, input.ToggleWeapon);
        }
        public void EndStep(bool active)
        {
            if (Rules == null) return;
            var player = _driver.Abilities.State.Player;
            Rules.ObservePlayer(player, _driver.Abilities.Generation, _driver.Interactions.Generation, active);
            var source = Rules.SelectionFor(player);
            if (_hud && source != null && !ReferenceEquals(source, _shownSelection))
            { _shownSelection = source; _hud.Bind(_config.Catalog, Rules, source); }
            Present(Rules.Snapshot);
        }
        private void ToggleInventory() { if (_hud && Rules != null) _hud.Toggle(); }
        private void Present(WeaponInventorySnapshot snapshot)
        {
            _carry.Observe(snapshot);
            var rows = snapshot.Parts;
            if (_scope.Profile.Uses(CampaignSystems.Grenades))
            { GrenadeSceneConfig.FindFor(gameObject.scene)?.PresentParts(snapshot, _parts, _scope.AdmissionOpen); return; }
            foreach (var part in _parts)
                foreach (var row in rows)
                    if (row.Id == part.ActionTargetId.Value) part.Present(row, _scope.AdmissionOpen);
        }
        private void Invalidated(ulong epoch) { _shownSelection = null; if (_hud) _hud.Unbind(); Present(Rules.Snapshot); }
        public void RestoreEquipment(WeaponInventorySnapshot snapshot) { Rules.Restore(snapshot); _shownSelection = null; }
        public void RestoreSafeSelection()
        {
            var source = Rules.RestorePlayer(_driver.Abilities.State.Player, _driver.Abilities.Generation, _driver.Interactions.Generation);
            if (_hud) _hud.Bind(_config.Catalog, Rules, source); _shownSelection = source;
        }
        public void Shutdown()
        {
            if (_grenades) _grenades.Shutdown();
            if (_input) { _input.InventoryToggled -= ToggleInventory; _input.ConfigureEquipment(false); }
            if (_hud) _hud.Unbind();
            if (_scope != null)
            {
                _scope.WorldInvalidated -= Invalidated;
                if (_scope.Budget is AbilityEconomyRules budget && ReferenceEquals(budget.CostResolver, Rules)) budget.CostResolver = null;
            }
            if (_parts != null) foreach (var part in _parts) if (part) part.Bind(null);
            if (Rules != null) { Rules.SnapshotChanged -= Present; Rules.Dispose(); Rules = null; }
        }
        private void OnDestroy() => Shutdown();
    }
}
