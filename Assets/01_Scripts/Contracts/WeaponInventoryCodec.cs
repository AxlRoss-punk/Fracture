using System;
using System.IO;

namespace Fracture.Contracts
{
    /// <summary>Formato binario v1 acotado, little endian. Transporta la foto B0, sin E/S de archivos ni estado Save*.</summary>
    public static class WeaponInventoryCodec
    {
        public const byte Version = 1;
        public const int EncodedSize = 246;
        public static byte[] Encode(WeaponRecipeCatalog catalog, WeaponInventorySnapshot snapshot)
        {
            WeaponInventoryValidation.Require(catalog, snapshot);
            using (var stream = new MemoryStream(EncodedSize))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(Version); writer.Write(snapshot.EquipmentRevision); writer.Write((byte)snapshot.Weapons);
                writer.Write((byte)(snapshot.GrenadePrepared ? 1 : 0)); writer.Write((byte)snapshot.GrenadeAbility);
                writer.Write(snapshot.GrenadeGeneration); writer.Write((byte)WeaponInventorySnapshot.PartCapacity);
                foreach (var part in snapshot.Parts)
                { writer.Write(part.Id); writer.Write(part.Generation); writer.Write((byte)part.State); writer.Write(part.LocationId); }
                return stream.ToArray();
            }
        }
        public static bool TryDecode(WeaponRecipeCatalog catalog, byte[] bytes, out WeaponInventorySnapshot snapshot)
        {
            snapshot = null;
            if (catalog == null || bytes == null || bytes.Length != EncodedSize) return false;
            try
            {
                using (var stream = new MemoryStream(bytes, false))
                using (var reader = new BinaryReader(stream))
                {
                    if (reader.ReadByte() != Version) return false;
                    ulong revision = reader.ReadUInt64(); var weapons = (InstalledWeapons)reader.ReadByte();
                    byte prepared = reader.ReadByte(); var ability = (AbilityKind)reader.ReadByte();
                    ulong generation = reader.ReadUInt64();
                    if (prepared > 1 || reader.ReadByte() != WeaponInventorySnapshot.PartCapacity) return false;
                    var parts = new WeaponPartSnapshot[WeaponInventorySnapshot.PartCapacity];
                    for (int i = 0; i < parts.Length; ++i)
                        parts[i] = new WeaponPartSnapshot(reader.ReadUInt64(), reader.ReadUInt64(),
                            (WeaponPartState)reader.ReadByte(), reader.ReadUInt64());
                    var decoded = new WeaponInventorySnapshot(revision, weapons, parts, prepared == 1, ability, generation);
                    if (!WeaponInventoryValidation.IsValid(catalog, decoded)) return false;
                    snapshot = decoded; return true;
                }
            }
            catch (ArgumentException) { return false; }
            catch (IOException) { return false; }
        }
    }
}
