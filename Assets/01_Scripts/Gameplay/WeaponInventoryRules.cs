using System;
using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    public enum WeaponPickupResult { Accepted, Invalid, Obsolete, Inactive, WrongLevel, Unavailable }

    /// <summary>Un dominio por partida/época. El adaptador valida rayo, distancia y admisión antes de invocarlo.</summary>
    public sealed class WeaponInventoryRules : IWeaponInventorySource
    {
        private readonly WeaponRecipeCatalog _catalog;
        private readonly Dictionary<PlayerId, (ulong Generation, bool Active, ulong Sequence)> _players
            = new Dictionary<PlayerId, (ulong, bool, ulong)>();
        private AbilityPermissionSnapshot _permissions;
        private bool _hasPermissions;
        public ulong RunId { get; }
        public ulong WorldEpoch { get; }
        public LevelId Level { get; }
        public WeaponInventorySnapshot Snapshot { get; private set; }
        public event Action<WeaponInventorySnapshot> SnapshotChanged;
        public WeaponInventoryRules(WeaponRecipeCatalog catalog, LevelId level, ulong runId, ulong worldEpoch,
            WeaponInventorySnapshot inherited = null)
        {
            if (catalog == null || runId == 0 || worldEpoch == 0 || level < LevelId.N1 || level > LevelId.N3)
                throw new ArgumentException("Inventario sin ámbito D-058 válido.");
            _catalog = catalog; Level = level; RunId = runId; WorldEpoch = worldEpoch;
            // Entrar en N2/N3 nunca fabrica ni recoge partes anteriores.
            Snapshot = inherited ?? CreateInitial(catalog);
            WeaponInventoryValidation.Require(catalog, Snapshot);
            if (Snapshot.GrenadePrepared && catalog.Find(WeaponRecipeDefinition.ForAbility(Snapshot.GrenadeAbility)).Level != level)
                Snapshot = GrenadeRecipeRules.Dismantle(catalog, Snapshot, default);
        }
        public static WeaponInventorySnapshot CreateInitial(WeaponRecipeCatalog catalog)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            var parts = new List<WeaponPartSnapshot>();
            for (int i = 0; i < catalog.Count; ++i)
                foreach (ulong id in catalog[i].Parts) parts.Add(new WeaponPartSnapshot(id, 1, WeaponPartState.Available));
            return new WeaponInventorySnapshot(0, InstalledWeapons.None, parts.ToArray());
        }
        public void ObservePlayer(PlayerId player, ulong generation, bool active)
        {
            if (!player.IsValid || generation == 0) throw new ArgumentException("Jugador/generación inválidos.");
            if (_players.TryGetValue(player, out var previous))
            {
                if (generation < previous.Generation) return;
                _players[player] = (generation, active, generation == previous.Generation ? previous.Sequence : 0);
            }
            else
            {
                if (_players.Count >= 2) throw new ArgumentException("Inventario limitado a dos jugadores.");
                _players.Add(player, (generation, active, 0));
            }
        }
        public void RemovePlayer(PlayerId player) => _players.Remove(player);
        public void ApplyGrenade(WeaponInventorySnapshot snapshot)
        {
            WeaponInventoryValidation.Require(_catalog, snapshot);
            if (snapshot.EquipmentRevision <= Snapshot.EquipmentRevision) throw new ArgumentException("Revisión B6 obsoleta.");
            Snapshot = snapshot; SnapshotChanged?.Invoke(snapshot);
        }
        public void ObservePermissions(AbilityPermissionSnapshot permissions)
        {
            if (_hasPermissions && (permissions.Revision < _permissions.Revision
                || (permissions.Revision == _permissions.Revision && permissions.Granted != _permissions.Granted))) return;
            _permissions = permissions; _hasPermissions = true;
            var assembled = WeaponAssemblyRules.Assemble(_catalog, Snapshot, permissions);
            if (ReferenceEquals(assembled, Snapshot)) return;
            Snapshot = assembled; SnapshotChanged?.Invoke(Snapshot);
        }
        public WeaponPickupResult TryCollect(in CampaignActionContext context)
        {
            if (!context.IsValid || !context.Target.IsValid) return WeaponPickupResult.Invalid;
            if (context.RunId != RunId || context.WorldEpoch != WorldEpoch) return WeaponPickupResult.Obsolete;
            if (!_players.TryGetValue(context.Command.Player, out var player)) return WeaponPickupResult.Invalid;
            if (context.Command.Generation != player.Generation || context.Command.Sequence <= player.Sequence)
                return WeaponPickupResult.Obsolete;
            if (!player.Active) return WeaponPickupResult.Inactive;
            var recipe = _catalog.FindPart(context.Target.Value);
            if (recipe == null) return WeaponPickupResult.Invalid;
            if (recipe.Level != Level) return WeaponPickupResult.WrongLevel;
            ulong targetId = context.Target.Value;
            var parts = Snapshot.Parts; int index = Array.FindIndex(parts, p => p.Id == targetId);
            var part = parts[index];
            if (context.TargetGeneration != part.Generation) return WeaponPickupResult.Obsolete;
            if (part.State != WeaponPartState.Available) return WeaponPickupResult.Unavailable;
            // Reservar margen para la revisión de recogida y la de ensamblaje antes de mutar nada.
            if (Snapshot.EquipmentRevision >= ulong.MaxValue - 1) return WeaponPickupResult.Unavailable;
            parts[index] = new WeaponPartSnapshot(part.Id, part.Generation, WeaponPartState.Collected, part.LocationId);
            var collected = new WeaponInventorySnapshot(Snapshot.EquipmentRevision + 1, Snapshot.Weapons, parts,
                Snapshot.GrenadePrepared, Snapshot.GrenadeAbility, Snapshot.GrenadeGeneration);
            Snapshot = WeaponAssemblyRules.Assemble(_catalog, collected, _permissions);
            _players[context.Command.Player] = (player.Generation, player.Active, context.Command.Sequence);
            SnapshotChanged?.Invoke(Snapshot); return WeaponPickupResult.Accepted;
        }
    }
}
