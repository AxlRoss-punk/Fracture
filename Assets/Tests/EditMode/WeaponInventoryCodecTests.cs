using System;
using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class WeaponInventoryCodecTests
    {
        [TestCase(WeaponPartState.Available, false)] [TestCase(WeaponPartState.Collected, false)]
        [TestCase(WeaponPartState.Installed, false)] [TestCase(WeaponPartState.Collected, true)]
        public void RoundTripPreservesEveryFieldAndIsCanonical(WeaponPartState state, bool grenade)
        {
            var catalog = D058EquipmentTestData.Catalog();
            var photo = D058EquipmentTestData.Photo(state, 18, 7, grenade, 956);
            byte[] bytes = WeaponInventoryCodec.Encode(catalog, photo);
            Assert.That(bytes.Length, Is.EqualTo(WeaponInventoryCodec.EncodedSize));
            Assert.That(WeaponInventoryCodec.TryDecode(catalog, bytes, out var decoded), Is.True);
            Assert.That(decoded.EquipmentRevision, Is.EqualTo(18)); Assert.That(decoded.Weapons, Is.EqualTo(photo.Weapons));
            Assert.That(decoded.GrenadePrepared, Is.EqualTo(grenade)); Assert.That(decoded.GrenadeAbility, Is.EqualTo(photo.GrenadeAbility));
            Assert.That(decoded.GrenadeGeneration, Is.EqualTo(photo.GrenadeGeneration));
            Assert.That(decoded.Parts.Select(p => (p.Id, p.Generation, p.State, p.LocationId)),
                Is.EqualTo(photo.Parts.Select(p => (p.Id, p.Generation, p.State, p.LocationId))));
            Assert.That(WeaponInventoryCodec.Encode(catalog, decoded), Is.EqualTo(bytes));
            var reversed = photo.Parts; Array.Reverse(reversed);
            var reordered = new WeaponInventorySnapshot(18, photo.Weapons, reversed, grenade, photo.GrenadeAbility, photo.GrenadeGeneration);
            Assert.That(WeaponInventoryCodec.Encode(catalog, reordered), Is.EqualTo(bytes));
        }
        [Test]
        public void CodecRejectsNullTruncatedExtendedUnknownVersionAndNonCanonicalBoolean()
        {
            var catalog = D058EquipmentTestData.Catalog();
            byte[] bytes = WeaponInventoryCodec.Encode(catalog, WeaponInventoryRules.CreateInitial(catalog));
            Assert.That(WeaponInventoryCodec.TryDecode(catalog, null, out _), Is.False);
            Assert.That(WeaponInventoryCodec.TryDecode(catalog, bytes.Take(bytes.Length - 1).ToArray(), out _), Is.False);
            Assert.That(WeaponInventoryCodec.TryDecode(catalog, bytes.Concat(new byte[1]).ToArray(), out _), Is.False);
            bytes[0] = 99; Assert.That(WeaponInventoryCodec.TryDecode(catalog, bytes, out _), Is.False);
            bytes[0] = 1; bytes[10] = 2; Assert.That(WeaponInventoryCodec.TryDecode(catalog, bytes, out _), Is.False);
        }
        [TestCase(9, 8)] [TestCase(11, 99)] [TestCase(20, 8)] [TestCase(37, 99)]
        public void CodecRejectsUnknownWeaponsAbilityCapacityAndPartState(int offset, byte value)
        {
            var catalog = D058EquipmentTestData.Catalog();
            byte[] bytes = WeaponInventoryCodec.Encode(catalog, WeaponInventoryRules.CreateInitial(catalog)); bytes[offset] = value;
            Assert.That(WeaponInventoryCodec.TryDecode(catalog, bytes, out var decoded), Is.False);
            Assert.That(decoded, Is.Null);
        }
        [Test]
        public void CodecRejectsDuplicateIdentityAndZeroGeneration()
        {
            var catalog = D058EquipmentTestData.Catalog();
            byte[] bytes = WeaponInventoryCodec.Encode(catalog, WeaponInventoryRules.CreateInitial(catalog));
            Array.Copy(bytes, 21, bytes, 46, 8);
            Assert.That(WeaponInventoryCodec.TryDecode(catalog, bytes, out _), Is.False);
            bytes = WeaponInventoryCodec.Encode(catalog, WeaponInventoryRules.CreateInitial(catalog));
            Array.Clear(bytes, 29, 8); Assert.That(WeaponInventoryCodec.TryDecode(catalog, bytes, out _), Is.False);
        }
        [Test]
        public void DomainRejectsPartialSnapshotsInstalledPartsWithoutWeaponAndOrphanReservations()
        {
            var catalog = D058EquipmentTestData.Catalog();
            var parts = WeaponInventoryRules.CreateInitial(catalog).Parts;
            Assert.That(WeaponInventoryValidation.IsValid(catalog,
                new WeaponInventorySnapshot(1, InstalledWeapons.None, parts.Take(8).ToArray())), Is.False);
            parts[0] = new WeaponPartSnapshot(1001, 1, WeaponPartState.Installed);
            Assert.That(WeaponInventoryValidation.IsValid(catalog, new WeaponInventorySnapshot(1, InstalledWeapons.None, parts)), Is.False);
            parts[0] = new WeaponPartSnapshot(1001, 1, WeaponPartState.ReservedForGrenade);
            var orphan = new WeaponInventorySnapshot(1, InstalledWeapons.None, parts);
            Assert.Throws<ArgumentException>(() => WeaponInventoryCodec.Encode(catalog, orphan));
            var wrongCharge = new WeaponInventorySnapshot(1, InstalledWeapons.None,
                D058EquipmentTestData.Photo(WeaponPartState.Collected, grenade: true).Parts, true, AbilityKind.Wind, 1);
            Assert.That(WeaponInventoryValidation.IsValid(catalog, wrongCharge), Is.False);
        }
        [Test]
        public void SnapshotCopiesInputAndOutputArrays()
        {
            var catalog = D058EquipmentTestData.Catalog(); var parts = WeaponInventoryRules.CreateInitial(catalog).Parts;
            var photo = new WeaponInventorySnapshot(0, InstalledWeapons.None, parts);
            parts[0] = default; var copy = photo.Parts; copy[1] = default;
            Assert.That(WeaponInventoryValidation.IsValid(catalog, photo), Is.True);
        }
        [Test]
        public void ReplicaPublishesChangesWithSameObtainedCountButDifferentStatesAndLocations()
        {
            var replica = new WeaponInventoryReplica(D058EquipmentTestData.Catalog(), 10); int events = 0;
            replica.SnapshotChanged += _ => ++events;
            var collected = D058EquipmentTestData.Photo(WeaponPartState.Collected, 1);
            var reserved = D058EquipmentTestData.Photo(WeaponPartState.Collected, 2, grenade: true);
            Assert.That(replica.TryApply(10, 20, collected), Is.True);
            Assert.That(replica.TryApply(10, 20, reserved), Is.True);
            Assert.That(replica.Snapshot.GrenadePrepared, Is.True);
            Assert.That(replica.TryApply(10, 20, D058EquipmentTestData.Photo(WeaponPartState.Collected, 3, location: 99)), Is.True);
            Assert.That(replica.Snapshot.Parts[0].LocationId, Is.EqualTo(99)); Assert.That(events, Is.EqualTo(3));
        }
        [Test]
        public void ReplicaRejectsOldRunEpochRevisionAndGenerationButAcceptsNewEpochRestore()
        {
            var replica = new WeaponInventoryReplica(D058EquipmentTestData.Catalog(), 10);
            var latest = D058EquipmentTestData.Photo(WeaponPartState.Collected, 5, 2);
            Assert.That(replica.TryApply(10, 20, latest), Is.True);
            Assert.That(replica.TryApply(11, 21, latest), Is.False);
            Assert.That(replica.TryApply(10, 19, D058EquipmentTestData.Photo(WeaponPartState.Collected, 6, 2)), Is.False);
            Assert.That(replica.TryApply(10, 20, latest), Is.False);
            Assert.That(replica.TryApply(10, 20, D058EquipmentTestData.Photo(WeaponPartState.Collected, 4, 2)), Is.False);
            Assert.That(replica.TryApply(10, 20, D058EquipmentTestData.Photo(WeaponPartState.Collected, 6, 1)), Is.False);
            Assert.That(replica.TryApply(10, 21, D058EquipmentTestData.Photo(WeaponPartState.Available, 0)), Is.True);
        }
        [Test]
        public void ReplicaDoesNotLosePermanentWeaponWithinSameEpoch()
        {
            var replica = new WeaponInventoryReplica(D058EquipmentTestData.Catalog(), 10);
            Assert.That(replica.TryApply(10, 20, D058EquipmentTestData.Photo(WeaponPartState.Installed, 1)), Is.True);
            Assert.That(replica.TryApply(10, 20, D058EquipmentTestData.Photo(WeaponPartState.Collected, 2)), Is.False);
            Assert.That(replica.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.KineticGravity));
        }
    }
}
