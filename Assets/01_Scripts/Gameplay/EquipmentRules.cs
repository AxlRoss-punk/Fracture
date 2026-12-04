using System;
using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    /// <summary>Autoridad común Offline/host. Las intenciones nunca contienen arma ni precio.</summary>
    public sealed class EquipmentRules : IWeaponInventorySource, IAbilityCostResolver, IDisposable
    {
        private sealed class Actor
        {
            public WeaponSelectionRules Selection;
            public ulong InteractionGeneration, CommandSequence, IntentSequence;
            public bool Active;
        }
        private readonly CampaignRuntimePorts _scope;
        private readonly WeaponRecipeCatalog _catalog;
        private readonly WeaponProfile _profile;
        private readonly LevelId _level;
        private readonly Dictionary<PlayerId, Actor> _actors = new Dictionary<PlayerId, Actor>();
        private WeaponInventoryRules _inventory;
        private bool _disposed;
        public WeaponInventorySnapshot Snapshot => _inventory.Snapshot;
        public ulong WorldEpoch => _inventory.WorldEpoch;
        public event Action<WeaponInventorySnapshot> SnapshotChanged;
        public EquipmentRules(CampaignRuntimePorts scope, WeaponRecipeCatalog catalog, WeaponProfile profile,
            LevelId level, WeaponInventorySnapshot inherited = null)
        {
            if (scope == null || scope.Profile.Ruleset != CampaignRuleset.D058
                || !scope.Profile.Uses(CampaignSystems.Equipment | CampaignSystems.Energy | CampaignSystems.BossPermissions)
                || catalog == null || profile.Signature == 0) throw new ArgumentException("Equipment requiere B1, B2 y datos válidos.");
            _scope = scope; _catalog = catalog; _profile = profile; _level = level;
            Replace(inherited ?? WeaponInventoryRules.CreateInitial(catalog));
            scope.PermissionsChanged += PermissionsChanged;
        }
        private void Replace(WeaponInventorySnapshot snapshot)
        {
            var next = new WeaponInventoryRules(_catalog, _level, _scope.RunId, _scope.WorldEpoch, snapshot);
            if (_inventory != null) _inventory.SnapshotChanged -= Publish;
            _inventory = next; _actors.Clear(); _inventory.SnapshotChanged += Publish;
            if (_scope.AdmissionOpen) _inventory.ObservePermissions(_scope.Permissions);
            Publish(_inventory.Snapshot);
        }
        private void Publish(WeaponInventorySnapshot state) => SnapshotChanged?.Invoke(state);
        private void PermissionsChanged(AbilityPermissionSnapshot permissions)
        {
            if (_disposed || !_scope.AdmissionOpen || _scope.WorldEpoch != _inventory.WorldEpoch) return;
            _inventory.ObservePermissions(permissions);
            foreach (var actor in _actors.Values)
                if (!WeaponSelectionRules.IsUsable(actor.Selection.Selection, Snapshot, permissions))
                    actor.Selection.TrySelect(AbilityKind.None, Snapshot, permissions);
        }
        /// <summary>Solo el conductor llama al comenzar/reanudar un paso. Una época nueva retira todos los escritores anteriores.</summary>
        public void ObservePlayer(PlayerId player, ulong generation, ulong interactionGeneration, bool active)
        {
            if (_disposed || !_scope.AdmissionOpen) return;
            if (!player.IsValid || generation == 0 || interactionGeneration == 0) throw new ArgumentException("Generaciones personales inválidas.");
            if (_inventory.WorldEpoch != _scope.WorldEpoch) Replace(Snapshot);
            if (!_actors.TryGetValue(player, out var actor) || actor.Selection.Selection.Generation != generation)
            {
                if (actor != null && generation < actor.Selection.Selection.Generation) return;
                if (actor == null && _actors.Count >= _scope.Profile.PlayerCapacity) throw new ArgumentException("Demasiados jugadores.");
                actor = new Actor { Selection = new WeaponSelectionRules(player, generation) };
                _actors[player] = actor;
            }
            actor.InteractionGeneration = interactionGeneration; actor.Active = active;
            _inventory.ObservePlayer(player, interactionGeneration, active);
            PermissionsChanged(_scope.Permissions);
        }
        public void RemovePlayer(PlayerId player) { _actors.Remove(player); _inventory.RemovePlayer(player); }
        public bool AcceptsGrenade(in CampaignActionContext context) => Accepts(context, out _);
        public void ApplyGrenade(WeaponInventorySnapshot snapshot)
        {
            if (_disposed || !_scope.AdmissionOpen || _inventory.WorldEpoch != _scope.WorldEpoch)
                throw new InvalidOperationException("Mutación B6 fuera de su ámbito.");
            _inventory.ApplyGrenade(snapshot);
        }
        public IWeaponSelectionSource SelectionFor(PlayerId player)
            => _actors.TryGetValue(player, out var actor) ? actor.Selection : null;
        /// <summary>B4 prepara la selección base con la época cerrada, antes de publicar/reabrir.</summary>
        public IWeaponSelectionSource RestorePlayer(PlayerId player, ulong generation, ulong interactionGeneration)
        {
            if (_disposed || _scope.AdmissionOpen || _inventory.WorldEpoch != _scope.WorldEpoch
                || !player.IsValid || generation == 0 || interactionGeneration == 0)
                throw new InvalidOperationException("La selección segura necesita inventario restaurado y admisión cerrada.");
            var actor = new Actor { Selection = new WeaponSelectionRules(player, generation), InteractionGeneration = interactionGeneration };
            _actors[player] = actor; _inventory.ObservePlayer(player, interactionGeneration, false); return actor.Selection;
        }
        public bool TrySelect(in CampaignActionContext context, AbilityKind ability, MagneticPolarity polarity,
            ulong intentSequence = 0, bool toggle = false)
        {
            if (!Accepts(context, out var actor) || context.Command.Sequence <= actor.CommandSequence) return false;
            actor.CommandSequence = context.Command.Sequence;
            if (intentSequence < actor.IntentSequence) return false;
            bool fresh = intentSequence > actor.IntentSequence;
            var current = actor.Selection.Selection;
            ability = ability == AbilityKind.BaseShot ? AbilityKind.None : ability;
            polarity = ability == AbilityKind.Magnetism ? polarity : MagneticPolarity.None;
            bool changed = current.Ability != ability || current.Polarity != polarity;
            if (fresh) actor.IntentSequence = intentSequence; // También consumir intenciones rechazadas.
            if (changed || (fresh && !toggle))
                if (!actor.Selection.TrySelect(ability, Snapshot, _scope.Permissions, polarity)) return false;
            if (fresh && toggle) return actor.Selection.TryToggle(Snapshot, _scope.Permissions);
            return true;
        }
        private bool Accepts(in CampaignActionContext context, out Actor actor)
        {
            actor = null;
            return !_disposed && _inventory.WorldEpoch == _scope.WorldEpoch
                && _actors.TryGetValue(context.Command.Player, out actor) && actor.Active
                && _scope.Accepts(context, context.Command.Player, actor.Selection.Selection.Generation,
                    context.Target, context.TargetGeneration);
        }
        public WeaponPickupResult Collect(in CampaignActionContext context)
        {
            if (_disposed || _inventory.WorldEpoch != _scope.WorldEpoch
                || !_actors.TryGetValue(context.Command.Player, out var actor)
                || !_scope.Accepts(context, context.Command.Player, actor.InteractionGeneration, context.Target, context.TargetGeneration))
                return WeaponPickupResult.Obsolete;
            return _inventory.TryCollect(context);
        }
        public bool TryCost(in CampaignActionContext context, AbilityKind ability, float baseCost, out float cost)
        {
            cost = 0;
            if (!Accepts(context, out var actor) || actor.Selection.Selection.Ability != ability) return false;
            return _profile.TryCost(baseCost, actor.Selection.Selection, Snapshot, _scope.Permissions, out cost);
        }
        public void Restore(WeaponInventorySnapshot snapshot)
        {
            if (_disposed || _scope.AdmissionOpen || _scope.WorldEpoch <= _inventory.WorldEpoch)
                throw new InvalidOperationException("Restaurar equipo exige admisión cerrada y época nueva.");
            WeaponInventoryValidation.Require(_catalog, snapshot); Replace(snapshot);
        }
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true; _scope.PermissionsChanged -= PermissionsChanged;
            _inventory.SnapshotChanged -= Publish;
        }
    }
}
