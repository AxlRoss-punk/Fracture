using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Fracture.Contracts
{
    /// <summary>Formato binario v2 determinista: magic/version/longitud/payload/SHA-256.
    /// Integridad frente a corrupción accidental; no es autenticación contra edición deliberada.</summary>
    public static class CampaignSaveCodec
    {
        private const uint Magic = 0x32574346; // FCW2, little endian.
        public const int MaxRecordBytes = 1024 * 1024;
        private const int MaxStringBytes = 512;
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);

        public static byte[] Encode(CampaignSaveDocument document)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            byte[] payload;
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream, Utf8, true))
            {
                WriteDocument(writer, document); writer.Flush(); payload = stream.ToArray();
            }
            if (payload.Length > MaxRecordBytes - 44) throw new ArgumentException("Guardado demasiado grande.");
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream, Utf8, true))
            {
                writer.Write(Magic); writer.Write(CampaignSaveDocument.CurrentVersion); writer.Write(payload.Length);
                writer.Write(payload); writer.Flush();
                using (var hash = SHA256.Create()) writer.Write(hash.ComputeHash(stream.ToArray()));
                return stream.ToArray();
            }
        }

        public static CampaignSaveReadStatus Decode(byte[] bytes, out CampaignSaveDocument document)
        {
            document = null;
            if (bytes == null) return CampaignSaveReadStatus.Missing;
            // Una cabecera futura reconocible se protege incluso si esta versión no entiende su integridad.
            if (bytes.Length >= 8 && BitConverter.ToUInt32(bytes, 0) == Magic
                && BitConverter.ToInt32(bytes, 4) > CampaignSaveDocument.CurrentVersion)
                return CampaignSaveReadStatus.FutureVersion;
            if (bytes.Length < 44 || bytes.Length > MaxRecordBytes) return CampaignSaveReadStatus.Corrupt;
            try
            {
                using (var stream = new MemoryStream(bytes, false))
                using (var reader = new BinaryReader(stream, Utf8, true))
                {
                    if (reader.ReadUInt32() != Magic || reader.ReadInt32() != CampaignSaveDocument.CurrentVersion)
                        return CampaignSaveReadStatus.Corrupt;
                    int length = reader.ReadInt32();
                    if (length < 0 || length != bytes.Length - 44) return CampaignSaveReadStatus.Corrupt;
                    using (var hash = SHA256.Create())
                    {
                        byte[] expected = hash.ComputeHash(bytes, 0, bytes.Length - 32);
                        for (int i = 0; i < expected.Length; ++i)
                            if (bytes[bytes.Length - 32 + i] != expected[i]) return CampaignSaveReadStatus.Corrupt;
                    }
                    document = ReadDocument(reader);
                    if (stream.Position != bytes.Length - 32) { document = null; return CampaignSaveReadStatus.Corrupt; }
                    return CampaignSaveReadStatus.Valid;
                }
            }
            catch (Exception error) when (error is IOException || error is ArgumentException || error is OverflowException)
            { document = null; return CampaignSaveReadStatus.Corrupt; }
        }

        private static void WriteDocument(BinaryWriter w, CampaignSaveDocument d)
        {
            var s = d.Station;
            w.Write(d.Revision); w.Write(d.Run.RunId); w.Write(d.Run.WorldEpoch); w.Write(d.Run.Revision);
            w.Write(d.Run.Lives); w.Write((int)d.Run.Recovery); Text(w, d.Run.LastSaveId);
            Text(w, s.SaveId); Text(w, s.CampaignId); Text(w, s.ContentVersion); w.Write(s.ProfileSignature);
            w.Write(s.RunId); w.Write(s.Revision); w.Write((int)s.Level); w.Write(s.StationId); Text(w, s.RestoreProfileId);
            w.Write(s.ImportedFromV1); w.Write(s.CampaignCompleted); w.Write((int)s.ImportedLevel);
            w.Write(s.LaunchRunId.ToByteArray());
            w.Write((int)s.Permissions.Granted); w.Write(s.Permissions.Revision); w.Write(s.Permissions.Origin.Value);
            var inventory = s.Inventory;
            w.Write(inventory.EquipmentRevision); w.Write((int)inventory.Weapons); w.Write(inventory.GrenadePrepared);
            w.Write((int)inventory.GrenadeAbility); w.Write(inventory.GrenadeGeneration);
            var parts = inventory.Parts; w.Write(parts.Length);
            foreach (var part in parts)
            { w.Write(part.Id); w.Write(part.Generation); w.Write((int)part.State); w.Write(part.LocationId); }
            foreach (var role in s.Roles) { w.Write((int)role.Role); w.Write(role.Energy); }
            Ids(w, s.DefeatedBosses); Ids(w, s.Objectives); Ids(w, s.NeutralizedEnemies);
            Ids(w, s.BrokenProps); Ids(w, s.ConsumedCapsules); Ids(w, s.ConsumedRewards);
            var mechanisms = s.Mechanisms; w.Write(mechanisms.Length);
            foreach (var m in mechanisms)
            { w.Write(m.Id); w.Write(m.StateId); w.Write(m.ItemId); w.Write(m.Polarity); w.Write(m.PoseId); }
            var recoveries = s.PartRecoveries; w.Write(recoveries.Length);
            foreach (var p in recoveries) { w.Write(p.PartId); w.Write(p.AlternativeIndex); w.Write(p.Cycle); }
            // Extensión B5 opcional. Los documentos B4 sin entrada conservan sus bytes v2.
            if (d.LevelEntry != null)
            {
                w.Write(0x35454C46u); // FLE5
                var entry = d.LevelEntry;
                WriteDocument(w, new CampaignSaveDocument(d.Revision, entry, new CampaignRunSnapshot(d.Run.RunId,
                    d.Run.WorldEpoch, d.Run.Revision, d.Run.Lives, d.Run.Recovery, entry.SaveId)));
            }
        }

        private static CampaignSaveDocument ReadDocument(BinaryReader r, bool allowEntry = true)
        {
            ulong revision = r.ReadUInt64(), runId = r.ReadUInt64(), epoch = r.ReadUInt64(), runRevision = r.ReadUInt64();
            int lives = r.ReadInt32(); var phase = (CampaignRecoveryPhase)r.ReadInt32(); string lastSave = Text(r);
            string saveId = Text(r), campaign = Text(r), content = Text(r); ulong signature = r.ReadUInt64();
            ulong stationRun = r.ReadUInt64(), stationRevision = r.ReadUInt64(); var level = (LevelId)r.ReadInt32();
            ulong station = r.ReadUInt64(); string profile = Text(r); bool imported = Boolean(r), completed = Boolean(r);
            var importedLevel = (LevelId)r.ReadInt32();
            var launchRunId = new Guid(r.ReadBytes(16));
            var permissions = new AbilityPermissionSnapshot((AbilityPermissionMask)r.ReadInt32(), r.ReadUInt64(), new EntityId(r.ReadUInt64()));
            ulong inventoryRevision = r.ReadUInt64(); var weapons = (InstalledWeapons)r.ReadInt32(); bool grenade = Boolean(r);
            var ability = (AbilityKind)r.ReadInt32(); ulong generation = r.ReadUInt64();
            var parts = new WeaponPartSnapshot[Count(r, WeaponInventorySnapshot.PartCapacity)];
            for (int i = 0; i < parts.Length; ++i)
                parts[i] = new WeaponPartSnapshot(r.ReadUInt64(), r.ReadUInt64(), (WeaponPartState)r.ReadInt32(), r.ReadUInt64());
            var inventory = new WeaponInventorySnapshot(inventoryRevision, weapons, parts, grenade, ability, generation);
            var roles = new CampaignRoleEnergy[2];
            for (int i = 0; i < roles.Length; ++i) roles[i] = new CampaignRoleEnergy((CampaignPlayerRole)r.ReadInt32(), r.ReadSingle());
            ulong[] bosses = Ids(r), objectives = Ids(r), enemies = Ids(r), broken = Ids(r), capsules = Ids(r), rewards = Ids(r);
            var mechanisms = new CampaignMechanismState[Count(r)];
            for (int i = 0; i < mechanisms.Length; ++i)
                mechanisms[i] = new CampaignMechanismState(r.ReadUInt64(), r.ReadUInt64(), r.ReadUInt64(), r.ReadInt32(), r.ReadUInt64());
            var recoveries = new CampaignPartRecovery[Count(r, 9)];
            for (int i = 0; i < recoveries.Length; ++i)
                recoveries[i] = new CampaignPartRecovery(r.ReadUInt64(), r.ReadInt32(), r.ReadUInt64());
            var snapshot = new CampaignStationSnapshot(saveId, campaign, content, signature, stationRun, stationRevision,
                level, station, profile, launchRunId, permissions, inventory, roles, bosses, objectives, mechanisms, enemies,
                broken, capsules, rewards, recoveries, imported, completed, importedLevel);
            CampaignStationSnapshot entry = null;
            if (allowEntry && r.BaseStream.Position < r.BaseStream.Length - 32)
            {
                if (r.ReadUInt32() != 0x35454C46u) throw new ArgumentException("Extensión desconocida.");
                entry = ReadDocument(r, false).Station;
            }
            return new CampaignSaveDocument(revision, snapshot,
                new CampaignRunSnapshot(runId, epoch, runRevision, lives, phase, lastSave), entry);
        }

        private static void Text(BinaryWriter writer, string value)
        {
            byte[] bytes = Utf8.GetBytes(value);
            if (bytes.Length > MaxStringBytes) throw new ArgumentException("Identificador demasiado largo.");
            writer.Write(bytes.Length); writer.Write(bytes);
        }
        private static string Text(BinaryReader reader)
        {
            int count = Count(reader, MaxStringBytes); byte[] bytes = reader.ReadBytes(count);
            if (bytes.Length != count) throw new EndOfStreamException();
            return Utf8.GetString(bytes);
        }
        private static bool Boolean(BinaryReader reader)
        {
            byte value = reader.ReadByte();
            if (value > 1) throw new ArgumentException("Booleano inválido.");
            return value == 1;
        }
        private static int Count(BinaryReader reader, int max = 1024)
        {
            int count = reader.ReadInt32();
            if (count < 0 || count > max) throw new ArgumentException("Longitud persistente inválida.");
            return count;
        }
        private static void Ids(BinaryWriter writer, ulong[] ids)
        { writer.Write(ids.Length); foreach (ulong id in ids) writer.Write(id); }
        private static ulong[] Ids(BinaryReader reader)
        {
            var ids = new ulong[Count(reader)];
            for (int i = 0; i < ids.Length; ++i) ids[i] = reader.ReadUInt64();
            return ids;
        }
    }
}
