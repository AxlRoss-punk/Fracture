using System;
using System.Collections.Generic;

namespace Fracture.Contracts
{
    public enum WeaponKind { Base = 0, KineticGravity = 1, Magnetic = 2, Wind = 3 }
    [Flags] public enum InstalledWeapons { None = 0, KineticGravity = 1, Magnetic = 2, Wind = 4 }
    public enum WeaponPartState { Available, Collected, ReservedForGrenade, Installed }
    public readonly struct WeaponPartSnapshot
    {
        public ulong Id { get; }
        public ulong Generation { get; }
        public WeaponPartState State { get; }
        public ulong LocationId { get; }
        public WeaponPartSnapshot(ulong id, ulong generation, WeaponPartState state, ulong locationId = 0)
        {
            if (id == 0 || generation == 0 || !Enum.IsDefined(typeof(WeaponPartState), state))
                throw new ArgumentException("Parte sin identidad, generación o estado válido.");
            Id = id; Generation = generation; State = state; LocationId = locationId;
        }
    }
    /// <summary>Equipo común. No concede ni revoca permisos; EquipmentRevision cubre cambios sin variar el conteo.</summary>
    public sealed class WeaponInventorySnapshot
    {
        public const int PartCapacity = 9;
        public ulong EquipmentRevision { get; }
        public InstalledWeapons Weapons { get; }
        public bool GrenadePrepared { get; }
        public AbilityKind GrenadeAbility { get; }
        public ulong GrenadeGeneration { get; }
        private readonly WeaponPartSnapshot[] _parts;
        public WeaponPartSnapshot[] Parts => (WeaponPartSnapshot[])_parts.Clone();
        public WeaponInventorySnapshot(ulong revision, InstalledWeapons weapons, WeaponPartSnapshot[] parts,
            bool grenadePrepared = false, AbilityKind grenadeAbility = AbilityKind.None, ulong grenadeGeneration = 0)
        {
            if ((weapons & ~(InstalledWeapons)7) != 0 || parts == null || parts.Length > PartCapacity
                || !Enum.IsDefined(typeof(AbilityKind), grenadeAbility)
                || (grenadePrepared && (grenadeGeneration == 0 || grenadeAbility == AbilityKind.None)))
                throw new ArgumentException("Inventario incompatible con D-058.");
            _parts = (WeaponPartSnapshot[])parts.Clone();
            var ids = new HashSet<ulong>();
            foreach (var part in _parts) if (part.Id == 0 || part.Generation == 0 || !ids.Add(part.Id))
                throw new ArgumentException("Parte ausente o repetida.");
            Array.Sort(_parts, (a, b) => a.Id.CompareTo(b.Id));
            EquipmentRevision = revision; Weapons = weapons; GrenadePrepared = grenadePrepared;
            GrenadeAbility = grenadeAbility; GrenadeGeneration = grenadeGeneration;
        }
    }
}
