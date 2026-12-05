using System;
using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    /// <summary>Mundo de recargas común. El rayo y la evidencia ambiental los validan los adaptadores.</summary>
    public sealed class EnergyPickupRules
    {
        public const int Capacity = 32;
        private readonly CampaignRuntimePorts _scope;
        private readonly EnergySettings _settings;
        private readonly EnergyObjectDefinition[] _catalog;
        private readonly Dictionary<PlayerId, EnergyRules> _players = new Dictionary<PlayerId, EnergyRules>();
        private readonly Dictionary<PlayerId, PlayerShieldRules> _shields = new Dictionary<PlayerId, PlayerShieldRules>();
        private readonly Dictionary<PlayerId, CommandId> _sequences = new Dictionary<PlayerId, CommandId>();
        private readonly HashSet<EntityId> _rewarded = new HashSet<EntityId>();
        private ulong _broken, _collected, _revision;
        public EnergyWorldSnapshot Snapshot => new EnergyWorldSnapshot(_revision, _broken, _collected);
        public event Action<EnergyWorldSnapshot> Changed;
        public EnergyPickupRules(CampaignRuntimePorts scope, EnergySettings settings, EnergyObjectDefinition[] catalog,
            EnergyWorldSnapshot inherited = default, EntityId[] rewarded = null)
        {
            if (scope == null || !scope.Profile.Uses(CampaignSystems.Energy) || settings.Capacity <= 0) throw new ArgumentException("Falta Energy.");
            ValidateCatalog(catalog); _scope = scope; _settings = settings; _catalog = (EnergyObjectDefinition[])catalog.Clone();
            Array.Sort(_catalog, (a, b) => a.Id.Value.CompareTo(b.Id.Value));
            ApplySnapshot(inherited, rewarded);
        }
        public static void ValidateCatalog(EnergyObjectDefinition[] rows)
        {
            if (rows == null || rows.Length == 0 || rows.Length > Capacity) throw new ArgumentException("Catálogo de recargas vacío o fuera de capacidad.");
            var ids = new Dictionary<EntityId, EnergyObjectDefinition>();
            foreach (var row in rows)
            {
                if (!row.Id.IsValid || !Enum.IsDefined(typeof(EnergyObjectKind), row.Kind) || ids.ContainsKey(row.Id)
                    || (row.Kind == EnergyObjectKind.Breakable && row.ReleasedBy.IsValid)) throw new ArgumentException("Identidad de recarga inválida/repetida.");
                ids.Add(row.Id, row);
            }
            foreach (var row in rows)
            {
                if (row.ReleasedBy.IsValid && (!ids.TryGetValue(row.ReleasedBy, out var parent) || parent.Kind != EnergyObjectKind.Breakable))
                    throw new ArgumentException("Cápsula sin frágil válido.");
                if (row.Kind != EnergyObjectKind.Breakable) continue;
                int children = 0; foreach (var child in rows) if (child.ReleasedBy == row.Id) ++children;
                if (children != 1) throw new ArgumentException("Cada frágil necesita exactamente una cápsula.");
            }
        }
        public void Register(EnergyRules energy, PlayerShieldRules shield = null)
        { _players.Add(energy.Player, energy); if (shield != null) _shields.Add(energy.Player, shield); }
        public void Remove(PlayerId player) { _players.Remove(player); _shields.Remove(player); _sequences.Remove(player); }
        private int Index(EntityId id)
        { for (int i = 0; i < _catalog.Length; ++i) if (_catalog[i].Id == id) return i; return -1; }
        public bool IsBroken(EntityId id) => IsBroken(_catalog, Snapshot, id);
        public static bool IsBroken(EnergyObjectDefinition[] catalog, EnergyWorldSnapshot snapshot, EntityId id)
        {
            var sorted = (EnergyObjectDefinition[])catalog.Clone(); Array.Sort(sorted, (a, b) => a.Id.Value.CompareTo(b.Id.Value));
            for (int i = 0; i < sorted.Length; ++i) if (sorted[i].Id == id) return (snapshot.Broken & (1UL << i)) != 0;
            return false;
        }
        public static bool IsAvailable(EnergyObjectDefinition[] catalog, EnergyWorldSnapshot snapshot, EntityId id)
        {
            var sorted = (EnergyObjectDefinition[])catalog.Clone(); Array.Sort(sorted, (a, b) => a.Id.Value.CompareTo(b.Id.Value));
            for (int i = 0; i < sorted.Length; ++i)
                if (sorted[i].Id == id) return sorted[i].Kind == EnergyObjectKind.Capsule && (snapshot.Collected & (1UL << i)) == 0
                    && (!sorted[i].ReleasedBy.IsValid || IsBroken(sorted, snapshot, sorted[i].ReleasedBy));
            return false;
        }
        public InteractionReason Collect(in CampaignActionContext context)
        {
            var command = context.Command;
            if (!_players.TryGetValue(command.Player, out var energy) || !energy.Active) return InteractionReason.InactivePlayer;
            if (!_scope.Accepts(context, command.Player, energy.Generation, context.Target, 1)) return InteractionReason.Obsolete;
            if (_sequences.TryGetValue(command.Player, out var last) && (command.Generation < last.Generation
                || (command.Generation == last.Generation && command.Sequence <= last.Sequence))) return InteractionReason.Obsolete;
            _sequences[command.Player] = command;
            int index = Index(context.Target);
            if (index < 0 || !IsAvailable(_catalog, Snapshot, context.Target)) return InteractionReason.AlreadyCollected;
            _shields.TryGetValue(command.Player, out var shield);
            if (energy.Resources.Energy >= _settings.Capacity && !(shield?.CanRepair ?? false)) return InteractionReason.ResourceFull;
            // Reservar antes de los eventos de energía/escudo impide una segunda recogida reentrante.
            _collected |= 1UL << index;
            energy.Add(_settings.Capsule); shield?.RepairCapsule();
            Publish(); return InteractionReason.Activated;
        }
        public bool BreakFromShot(in CampaignActionContext context)
        {
            return _players.TryGetValue(context.Command.Player, out var energy) && energy.Active
                && _scope.Accepts(context, energy.Player, energy.Generation, context.Target, 1) && Break(context.Target);
        }
        public bool BreakFromImpact(EntityId id, ulong epoch, float impulse)
            => _scope.AdmissionOpen && epoch == _scope.WorldEpoch && float.IsFinite(impulse) && impulse >= _settings.BreakImpulse && Break(id);
        private bool Break(EntityId id)
        {
            int i = Index(id);
            if (i < 0 || _catalog[i].Kind != EnergyObjectKind.Breakable || (_broken & (1UL << i)) != 0) return false;
            _broken |= 1UL << i; Publish(); return true;
        }
        /// <summary>El evento del controlador acredita caída/impacto. Ausencias y disparo base no llegan aquí.</summary>
        public bool RewardNeutralization(EntityId actor, ulong epoch)
        {
            if (!actor.IsValid || !_scope.AdmissionOpen || epoch != _scope.WorldEpoch || !_rewarded.Add(actor)) return false;
            foreach (var player in _players.Values) player.AddReward(_settings.Neutralization);
            return true;
        }
        public EntityId[] RewardedActors => new List<EntityId>(_rewarded).ToArray();
        public void Restore(EnergyWorldSnapshot snapshot, EntityId[] rewarded)
        {
            if (_scope.AdmissionOpen) throw new InvalidOperationException("Restaurar recargas requiere admisión cerrada.");
            ApplySnapshot(snapshot, rewarded);
        }
        private void ApplySnapshot(EnergyWorldSnapshot snapshot, EntityId[] rewarded)
        {
            ValidateSnapshot(_catalog, snapshot);
            var actors = new HashSet<EntityId>();
            if (rewarded != null) foreach (var actor in rewarded) { if (!actor.IsValid || !actors.Add(actor)) throw new ArgumentException("Recompensa inválida."); }
            _broken = snapshot.Broken; _collected = snapshot.Collected; _sequences.Clear(); _rewarded.Clear();
            foreach (var actor in actors) _rewarded.Add(actor);
            Publish();
        }
        public static void ValidateSnapshot(EnergyObjectDefinition[] catalog, EnergyWorldSnapshot snapshot)
        {
            ValidateCatalog(catalog);
            var sorted = (EnergyObjectDefinition[])catalog.Clone(); Array.Sort(sorted, (a, b) => a.Id.Value.CompareTo(b.Id.Value));
            ulong valid = (1UL << sorted.Length) - 1;
            if (((snapshot.Broken | snapshot.Collected) & ~valid) != 0) throw new ArgumentException("Máscara de recargas inválida.");
            for (int i = 0; i < sorted.Length; ++i)
            {
                bool broken = (snapshot.Broken & (1UL << i)) != 0, collected = (snapshot.Collected & (1UL << i)) != 0;
                if ((broken && sorted[i].Kind != EnergyObjectKind.Breakable) || (collected && (sorted[i].Kind != EnergyObjectKind.Capsule
                    || (sorted[i].ReleasedBy.IsValid && !IsBroken(sorted, snapshot, sorted[i].ReleasedBy)))))
                    throw new ArgumentException("Estado energético incoherente.");
            }
        }
        private void Publish() { _revision = checked(_revision + 1); Changed?.Invoke(Snapshot); }
    }
}
