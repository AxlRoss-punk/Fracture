using System;
using System.Linq;
using System.Security.Cryptography;
using Fracture.Contracts;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignSaveCodecTests
    {
        [Test]
        public void MismatchedLaunchIdentityDuplicateRolesAndDuplicateWorldIdsAreRejected()
        {
            var source = CampaignSaveTestData.Document().Station;
            Assert.Throws<ArgumentException>(() => new CampaignStationSnapshot(source.SaveId, source.CampaignId,
                source.ContentVersion, source.ProfileSignature, source.RunId, source.Revision, source.Level,
                source.StationId, source.RestoreProfileId, Guid.NewGuid(), source.Permissions, source.Inventory, source.Roles));
            Assert.Throws<ArgumentException>(() => new CampaignStationSnapshot(source.SaveId, source.CampaignId,
                source.ContentVersion, source.ProfileSignature, source.RunId, source.Revision, source.Level,
                source.StationId, source.RestoreProfileId, source.LaunchRunId, source.Permissions, source.Inventory,
                new[] { source.Roles[0], source.Roles[0] }));
            Assert.Throws<ArgumentException>(() => CampaignSaveTestData.Document(enemies: new ulong[] { 90, 90 }));
        }
        [Test]
        public void FullPersistentContentRoundTripsAndEncodingIsDeterministic()
        {
            var original = CampaignSaveTestData.Document(rich: true, revision: 9, lives: 1, epoch: 8);
            byte[] bytes = CampaignSaveCodec.Encode(original);
            Assert.That(CampaignSaveCodec.Decode(bytes, out var restored), Is.EqualTo(CampaignSaveReadStatus.Valid));
            Assert.That(CampaignSaveCodec.Encode(restored), Is.EqualTo(bytes));
            Assert.That(restored.Revision, Is.EqualTo(9)); Assert.That(restored.Run.Lives, Is.EqualTo(1));
            Assert.That(restored.Station.Revision, Is.EqualTo(1)); Assert.That(restored.Run.WorldEpoch, Is.EqualTo(8));
            Assert.That(restored.Station.LaunchRunId, Is.EqualTo(CampaignSaveTestData.RunGuid));
            Assert.That(CampaignActionContext.RunKey(restored.Station.LaunchRunId), Is.EqualTo(restored.Run.RunId));
            Assert.That(restored.Station.DefeatedBosses, Is.EqualTo(new ulong[] { 501 }));
            Assert.That(restored.Station.Objectives, Is.EqualTo(new ulong[] { 70, 71 }));
            Assert.That(restored.Station.NeutralizedEnemies, Is.EqualTo(new ulong[] { 90, 91 }));
            Assert.That(restored.Station.BrokenProps, Is.EqualTo(new ulong[] { 101 }));
            Assert.That(restored.Station.ConsumedCapsules, Is.EqualTo(new ulong[] { 110 }));
            Assert.That(restored.Station.ConsumedRewards, Is.EqualTo(new ulong[] { 120 }));
            Assert.That(restored.Station.Mechanisms[0].Matches(CampaignSaveTestData.Captured), Is.True);
            Assert.That(restored.Station.Inventory.Weapons, Is.EqualTo(InstalledWeapons.KineticGravity));
            Assert.That(restored.Station.Inventory.Parts.Length, Is.EqualTo(9));
            Assert.That(restored.Station.PartRecoveries.Length, Is.EqualTo(9));
            Assert.That(restored.Station.EnergyFor(CampaignPlayerRole.Host), Is.EqualTo(65));
            Assert.That(restored.Station.EnergyFor(CampaignPlayerRole.Companion), Is.EqualTo(42));
        }
        [Test]
        public void EverySingleByteCorruptionIsRejectedExceptRecognizableFutureHeaders()
        {
            byte[] bytes = CampaignSaveCodec.Encode(CampaignSaveTestData.Document(rich: true));
            for (int i = 0; i < bytes.Length; ++i)
            {
                byte[] corrupt = (byte[])bytes.Clone(); corrupt[i] ^= 0x40;
                var status = CampaignSaveCodec.Decode(corrupt, out var document);
                Assert.That(status, Is.Not.EqualTo(CampaignSaveReadStatus.Valid), "Byte " + i);
                Assert.That(document, Is.Null);
            }
        }
        [Test]
        public void TruncatedExtraAndOversizedRecordsAreRejected()
        {
            byte[] bytes = CampaignSaveCodec.Encode(CampaignSaveTestData.Document());
            for (int length = 0; length < bytes.Length; ++length)
                Assert.That(CampaignSaveCodec.Decode(bytes.Take(length).ToArray(), out _), Is.EqualTo(CampaignSaveReadStatus.Corrupt));
            Assert.That(CampaignSaveCodec.Decode(bytes.Concat(new byte[] { 0 }).ToArray(), out _), Is.EqualTo(CampaignSaveReadStatus.Corrupt));
            Assert.That(CampaignSaveCodec.Decode(new byte[CampaignSaveCodec.MaxRecordBytes + 1], out _), Is.EqualTo(CampaignSaveReadStatus.Corrupt));
            Assert.That(CampaignSaveCodec.Decode(null, out _), Is.EqualTo(CampaignSaveReadStatus.Missing));
        }
        [Test]
        public void FutureVersionIsProtectedEvenWithoutKnownPayloadOrHash()
        {
            byte[] bytes = CampaignSaveCodec.Encode(CampaignSaveTestData.Document());
            Array.Copy(BitConverter.GetBytes(3), 0, bytes, 4, 4);
            Assert.That(CampaignSaveCodec.Decode(bytes.Take(8).ToArray(), out _), Is.EqualTo(CampaignSaveReadStatus.FutureVersion));
            Assert.That(CampaignSaveCodec.Decode(bytes, out _), Is.EqualTo(CampaignSaveReadStatus.FutureVersion));
        }
        [Test]
        public void MalformedLengthWithCorrectHashStillFailsSafely()
        {
            byte[] bytes = CampaignSaveCodec.Encode(CampaignSaveTestData.Document());
            // Primera cadena del payload, después de revisión y contador vigente.
            Array.Copy(BitConverter.GetBytes(int.MaxValue), 0, bytes, 52, 4);
            using (var sha = SHA256.Create())
                Array.Copy(sha.ComputeHash(bytes, 0, bytes.Length - 32), 0, bytes, bytes.Length - 32, 32);
            Assert.That(CampaignSaveCodec.Decode(bytes, out _), Is.EqualTo(CampaignSaveReadStatus.Corrupt));
        }
        [Test]
        public void CollectionsAreDefensiveAndBridgeUsesNewConnectionsWithoutTemporaryEffects()
        {
            var photo = CampaignSaveTestData.Document(rich: true).Station;
            photo.Roles[0] = default; photo.Objectives[0] = 999; photo.PartRecoveries[0] = default;
            Assert.That(photo.Objectives[0], Is.EqualTo(70)); Assert.That(photo.PartRecoveries[0].PartId, Is.EqualTo(1001));
            var offline = photo.ToRestoreRecord(new PlayerId(77), 8, 100);
            Assert.That(offline.Players.Length, Is.EqualTo(1)); Assert.That(offline.Players[0].Energy, Is.EqualTo(65));
            Assert.That(offline.Players[0].Generation, Is.EqualTo(8)); Assert.That(offline.Players[0].Deadlines, Is.Empty);
            Assert.That(offline.Players[0].ProtectionUntil, Is.Zero); Assert.That(offline.Players[0].RegenerationAt, Is.Zero);
            var coop = photo.ToRestoreRecord(new PlayerId(77), 8, 100, new PlayerId(55), 9);
            Assert.That(coop.Players.Single(p => p.Player.Value == 55).Energy, Is.EqualTo(42));
            Assert.That(photo.EnergyFor(CampaignPlayerRole.Companion), Is.EqualTo(42));
            Assert.That(typeof(CampaignStationSnapshot).GetProperty("Lives"), Is.Null);
        }
        [Test]
        public void PreparedGrenadeAndRecoveryCyclesRoundTrip()
        {
            var parts = CampaignSaveTestData.Inventory().Parts;
            parts[0] = new WeaponPartSnapshot(parts[0].Id, 8, WeaponPartState.ReservedForGrenade);
            parts[1] = new WeaponPartSnapshot(parts[1].Id, 9, WeaponPartState.ReservedForGrenade);
            var recovery = CampaignSaveTestData.Document().Station.PartRecoveries;
            recovery[0] = new CampaignPartRecovery(parts[0].Id, 1, 7);
            var document = CampaignSaveTestData.Document(inventory: CampaignSaveTestData.Inventory(grenade: true, parts: parts),
                recoveries: recovery, permission: AbilityPermissionMask.Push | AbilityPermissionMask.Gravity, bosses: new ulong[] { 501 });
            Assert.That(CampaignSaveCodec.Decode(CampaignSaveCodec.Encode(document), out var decoded), Is.EqualTo(CampaignSaveReadStatus.Valid));
            Assert.That(decoded.Station.Inventory.GrenadePrepared, Is.True);
            Assert.That(decoded.Station.Inventory.GrenadeGeneration, Is.EqualTo(3));
            Assert.That(decoded.Station.PartRecoveries[0].AlternativeIndex, Is.EqualTo(1));
            Assert.That(decoded.Station.PartRecoveries[0].Cycle, Is.EqualTo(7));
        }
    }
}
