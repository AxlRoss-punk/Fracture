using System;
using System.Collections.Generic;

namespace Fracture.Contracts
{
    public enum DeviceFeedbackKind { PieceCollected, Assembled, AbilityInstalled }

    /// <summary>Datos copiados del asset. Las identidades no dependen del orden de las tablas.</summary>
    public sealed class DevicePieceDefinition
    {
        public ulong Id { get; }
        public string Name { get; }
        public LevelId Level { get; }
        public bool Required { get; }
        public bool GrantOnPickup { get; }
        public bool InheritOnLaterLevels { get; }
        public string PickupMessage { get; }
        public string GrantMessage { get; }
        public string NextStepText { get; }
        public string LockedText { get; }
        private readonly AbilityKind[] _abilities;
        private readonly string[] _modules;
        public AbilityKind[] Abilities => (AbilityKind[])_abilities.Clone();
        public string[] Modules => (string[])_modules.Clone();

        public DevicePieceDefinition(ulong id, string name, LevelId level, bool required,
            AbilityKind[] abilities = null, string[] modules = null, bool inheritOnLaterLevels = true,
            string pickupMessage = "", string grantMessage = "", string nextStepText = "", string lockedText = "",
            bool grantOnPickup = false)
        {
            if (id == 0 || id > long.MaxValue || string.IsNullOrWhiteSpace(name) || level == LevelId.None)
                throw new ArgumentException("Pieza sin identidad estable, nombre o nivel.");
            Id = id; Name = name; Level = level; Required = required;
            GrantOnPickup = grantOnPickup;
            InheritOnLaterLevels = inheritOnLaterLevels;
            _abilities = abilities == null ? Array.Empty<AbilityKind>() : (AbilityKind[])abilities.Clone();
            _modules = modules == null ? Array.Empty<string>() : (string[])modules.Clone();
            foreach (var ability in _abilities)
                if (ability == AbilityKind.None) throw new ArgumentException("None no es una concesión.");
            foreach (var module in _modules)
                if (string.IsNullOrWhiteSpace(module)) throw new ArgumentException("Módulo sin ID.");
            PickupMessage = pickupMessage ?? ""; GrantMessage = grantMessage ?? ""; NextStepText = nextStepText ?? "";
            LockedText = lockedText ?? "";
        }
        public bool Grants(AbilityKind kind) => Array.IndexOf(_abilities, kind) >= 0;
        public bool GrantsModule(string id) => Array.IndexOf(_modules, id) >= 0;
    }

    public readonly struct DeviceLevelDefinition
    {
        public LevelId Id { get; }
        public LevelId Previous { get; }
        public DeviceLevelDefinition(LevelId id, LevelId previous = LevelId.None) { Id = id; Previous = previous; }
    }

    /// <summary>Catálogo inmutable y acotado, común a la autoridad y a sus réplicas.</summary>
    public sealed class DeviceAssemblyCatalog
    {
        public const int Capacity = 32;
        private readonly DevicePieceDefinition[] _pieces;
        private readonly DeviceLevelDefinition[] _levels;
        public int Count => _pieces.Length;
        public DevicePieceDefinition this[int index] => _pieces[index];
        public ulong Signature { get; }
        public DeviceAssemblyCatalog(DeviceLevelDefinition[] levels, DevicePieceDefinition[] pieces)
        {
            if (levels == null || levels.Length == 0 || pieces == null || pieces.Length > Capacity)
                throw new ArgumentException("Catálogo de dispositivo ausente o de más de 32 piezas.");
            _levels = (DeviceLevelDefinition[])levels.Clone();
            _pieces = (DevicePieceDefinition[])pieces.Clone();
            var ids = new HashSet<LevelId>();
            foreach (var level in _levels)
                if (level.Id == LevelId.None || !ids.Add(level.Id)) throw new ArgumentException("Nivel ausente o repetido.");
            foreach (var level in _levels)
            {
                var visited = new HashSet<LevelId> { level.Id };
                LevelId previous = level.Previous;
                while (previous != LevelId.None)
                {
                    if (!ids.Contains(previous) || !visited.Add(previous)) throw new ArgumentException("Herencia de niveles inválida.");
                    previous = FindLevel(previous).Previous;
                }
            }
            var pieceIds = new HashSet<ulong>();
            foreach (var piece in _pieces)
                if (piece == null || !ids.Contains(piece.Level) || !pieceIds.Add(piece.Id))
                    throw new ArgumentException("Pieza repetida o de un nivel desconocido.");
            // Orden canónico: reordenar una tabla no cambia el protocolo ni los avisos.
            Array.Sort(_pieces, (a, b) => a.Id.CompareTo(b.Id));
            Array.Sort(_levels, (a, b) => ((int)a.Id).CompareTo((int)b.Id));
            Signature = CalculateSignature();
        }
        public bool HasLevel(LevelId id) { foreach (var level in _levels) if (level.Id == id) return true; return false; }
        private DeviceLevelDefinition FindLevel(LevelId id)
        { foreach (var level in _levels) if (level.Id == id) return level; return default; }
        public DevicePieceDefinition Find(ulong id)
        { foreach (var piece in _pieces) if (piece.Id == id) return piece; return null; }
        public bool IsPrevious(LevelId candidate, LevelId current)
        {
            if (!HasLevel(current)) return false;
            LevelId previous = FindLevel(current).Previous;
            while (previous != LevelId.None)
            { if (previous == candidate) return true; previous = FindLevel(previous).Previous; }
            return false;
        }
        public ulong[] InitialPieces(LevelId level)
        {
            var result = new List<ulong>();
            foreach (var piece in _pieces)
                if (piece.InheritOnLaterLevels && IsPrevious(piece.Level, level)) result.Add(piece.Id);
            return result.ToArray();
        }
        private ulong CalculateSignature()
        {
            ulong hash = 14695981039346656037UL;
            Action<string> add = value => { foreach (char c in value) { hash ^= c; hash = unchecked(hash * 1099511628211UL); } hash ^= 0xff; hash = unchecked(hash * 1099511628211UL); };
            foreach (var level in _levels) { add(((int)level.Id).ToString(System.Globalization.CultureInfo.InvariantCulture)); add(((int)level.Previous).ToString(System.Globalization.CultureInfo.InvariantCulture)); }
            foreach (var piece in _pieces)
            {
                add(piece.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)); add(piece.Name);
                add(((int)piece.Level).ToString(System.Globalization.CultureInfo.InvariantCulture));
                add(piece.Required ? "required" : "optional"); add(piece.InheritOnLaterLevels ? "inherit" : "local");
                add(piece.GrantOnPickup ? "grant-on-pickup" : "grant-on-assembly");
                var abilities = piece.Abilities; Array.Sort(abilities);
                foreach (var kind in abilities) add(((int)kind).ToString(System.Globalization.CultureInfo.InvariantCulture));
                var modules = piece.Modules; Array.Sort(modules, StringComparer.Ordinal);
                foreach (var module in modules) add(module);
                add(piece.PickupMessage); add(piece.GrantMessage); add(piece.NextStepText); add(piece.LockedText);
            }
            return hash;
        }
    }

    public readonly struct DeviceAssemblySnapshot
    {
        public DeviceAssemblyCatalog Catalog { get; }
        public LevelId Level { get; }
        public ulong Epoch { get; }
        public bool BlockingEnabled { get; }
        private readonly ulong[] _accepted;
        public static DeviceAssemblySnapshot Unrestricted => default;
        public int Count => _accepted?.Length ?? 0;
        public ulong this[int index] => _accepted[index];
        public DeviceAssemblySnapshot(DeviceAssemblyCatalog catalog, LevelId level, ulong epoch, bool blockingEnabled, ulong[] accepted)
        {
            Catalog = catalog; Level = level; Epoch = epoch; BlockingEnabled = blockingEnabled;
            _accepted = accepted == null ? Array.Empty<ulong>() : (ulong[])accepted.Clone();
        }
        public bool HasPiece(ulong id) => id != 0 && (!BlockingEnabled || (_accepted != null && Array.IndexOf(_accepted, id) >= 0));
        public bool IsLevelAssembled(LevelId level)
        {
            if (!BlockingEnabled) return true;
            if (Catalog == null) return false;
            for (int i = 0; i < Catalog.Count; ++i)
                if (Catalog[i].Level == level && Catalog[i].Required && !HasPiece(Catalog[i].Id)) return false;
            return true;
        }
        public bool IsAssembled => IsLevelAssembled(Level);
        public bool IsGranted(DevicePieceDefinition piece) => piece != null && HasPiece(piece.Id)
            && (piece.GrantOnPickup || !piece.Required || IsLevelAssembled(piece.Level));
        public bool Allows(AbilityKind kind)
        {
            if (kind == AbilityKind.None) return false;
            if (!BlockingEnabled) return true;
            if (Catalog != null) for (int i = 0; i < Catalog.Count; ++i)
                if (Catalog[i].Grants(kind) && IsGranted(Catalog[i])) return true;
            return false;
        }
        /// <summary>Extensión para módulos/efectos: un adaptador consume un ID, sin ampliar la red.</summary>
        public bool HasModule(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            if (!BlockingEnabled) return true;
            if (Catalog != null) for (int i = 0; i < Catalog.Count; ++i)
                if (Catalog[i].GrantsModule(id) && IsGranted(Catalog[i])) return true;
            return false;
        }
        public DevicePieceDefinition FirstMissingRequired()
        {
            DevicePieceDefinition first = null;
            if (BlockingEnabled && Catalog != null) for (int i = 0; i < Catalog.Count; ++i)
            {
                var piece = Catalog[i];
                if (piece.Level != Level || !piece.Required || HasPiece(piece.Id)) continue;
                // Primero la herramienta que permite alcanzar el resto; los empates conservan el orden por ID.
                if (piece.GrantOnPickup) return piece;
                if (first == null) first = piece;
            }
            return first;
        }
        public static ObjectiveId InteractionId(ulong pieceId) => new ObjectiveId((1UL << 63) | pieceId);
        public static bool IsPieceObjective(ObjectiveId id) => (id.Value & (1UL << 63)) != 0;
    }

    public readonly struct DevicePickupIntent
    {
        public ulong PieceId { get; }
        public ulong Epoch { get; }
        public DevicePickupIntent(ulong pieceId, ulong epoch) { PieceId = pieceId; Epoch = epoch; }
    }
    public readonly struct DevicePickupRequest
    {
        public PlayerId Player { get; }
        public ulong Generation { get; }
        public DevicePickupIntent Intent { get; }
        public DevicePickupRequest(PlayerId player, ulong generation, DevicePickupIntent intent)
        { Player = player; Generation = generation; Intent = intent; }
    }
    public enum DevicePickupReason { Invalid, Accepted, Duplicate, Obsolete, Inactive, WrongLevel, Unavailable }
    public interface IDevicePieceInteractable : IInteractable
    {
        ulong PieceId { get; }
        ulong DeviceEpoch { get; }
    }
    public interface IDeviceAssemblyStateSource
    {
        DeviceAssemblySnapshot Snapshot { get; }
        event Action<DeviceAssemblySnapshot> SnapshotChanged;
    }
}
