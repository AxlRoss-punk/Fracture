using System;
using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class WeaponInventoryRulesTests
    {
        [Test]
        public void CatalogHasNineStableUniqueIdsAndThreeRecipes()
        {
            var catalog = D058EquipmentTestData.Catalog();
            var ids = Enumerable.Range(0, catalog.Count).SelectMany(i => catalog[i].Parts).ToArray();
            Assert.That(ids, Is.EqualTo(new ulong[] { 1001, 1002, 1003, 2001, 2002, 2003, 3001, 3002, 3003 }));
            Assert.That(ids.Distinct().Count(), Is.EqualTo(9));
            Assert.Throws<ArgumentException>(() => new WeaponRecipeDefinition(WeaponKind.KineticGravity, LevelId.N1,
                new ulong[] { 1001, 1002, 1002 }));
            Assert.Throws<ArgumentException>(() => new WeaponRecipeDefinition(WeaponKind.Magnetic, LevelId.N1,
                new ulong[] { 1001, 1002, 1003 }));
            Assert.Throws<ArgumentException>(() => new WeaponRecipeCatalog(new[] { catalog[0], catalog[0], catalog[2] }));
            Assert.Throws<ArgumentException>(() => new WeaponRecipeCatalog(new[] { catalog[0], catalog[1] }));
        }
        [Test]
        public void CatalogSignatureIsCanonicalAndTablesAreCopied()
        {
            var first = D058EquipmentTestData.Catalog();
            var ids = new ulong[] { 3003, 3001, 3002 };
            var wind = new WeaponRecipeDefinition(WeaponKind.Wind, LevelId.N3, ids); ids[0] = 999;
            var rows = new[] { wind, first[1], first[0] };
            var second = new WeaponRecipeCatalog(rows); rows[0] = null; var returned = wind.Parts; returned[0] = 0;
            Assert.That(second.Signature, Is.EqualTo(first.Signature));
            Assert.That(wind.Parts, Is.EqualTo(new ulong[] { 3001, 3002, 3003 }));
        }
        [TestCase("123")] [TestCase("132")] [TestCase("213")]
        [TestCase("231")] [TestCase("312")] [TestCase("321")]
        public void AnyPickupOrderAssemblesEachWeaponOnce(string order)
        {
            foreach (var level in new[] { LevelId.N1, LevelId.N2, LevelId.N3 })
            {
                var rules = D058EquipmentTestData.Rules(level); rules.ObservePermissions(D058EquipmentTestData.Permissions());
                int events = 0; rules.SnapshotChanged += _ => ++events;
                ulong sequence = 0;
                foreach (char digit in order)
                {
                    ulong id = (ulong)((int)level * 1000 + digit - '0');
                    Assert.That(rules.TryCollect(D058EquipmentTestData.Context(id, ++sequence)), Is.EqualTo(WeaponPickupResult.Accepted));
                }
                Assert.That(rules.Snapshot.Weapons, Is.EqualTo(WeaponRecipeDefinition.Flag((WeaponKind)level)));
                Assert.That(rules.Snapshot.Parts.Count(p => p.State == WeaponPartState.Installed), Is.EqualTo(3));
                Assert.That(events, Is.EqualTo(3));
                Assert.That(rules.TryCollect(D058EquipmentTestData.Context((ulong)((int)level * 1000 + 1), 4)),
                    Is.EqualTo(WeaponPickupResult.Unavailable));
            }
        }
        [Test]
        public void IncompleteRecipeAndPartialPermissionNeverAssemble()
        {
            var rules = D058EquipmentTestData.Rules();
            rules.ObservePermissions(D058EquipmentTestData.Permissions());
            rules.TryCollect(D058EquipmentTestData.Context(1001)); rules.TryCollect(D058EquipmentTestData.Context(1002, 2));
            Assert.That(rules.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.None));
            rules = D058EquipmentTestData.Rules();
            rules.ObservePermissions(new AbilityPermissionSnapshot(AbilityPermissionMask.Push, 1));
            for (ulong i = 1; i <= 3; ++i) rules.TryCollect(D058EquipmentTestData.Context(1000 + i, i));
            Assert.That(rules.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.None));
            rules.ObservePermissions(D058EquipmentTestData.Permissions(2));
            Assert.That(rules.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.KineticGravity));
        }
        [Test]
        public void PickupDoesNotGrantPermissionAndLaterBossRewardAssembles()
        {
            var rules = D058EquipmentTestData.Rules();
            for (ulong i = 1; i <= 3; ++i) rules.TryCollect(D058EquipmentTestData.Context(1000 + i, i));
            Assert.That(rules.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.None));
            Assert.That(rules.Snapshot.Parts.Count(p => p.State == WeaponPartState.Collected), Is.EqualTo(3));
            rules.ObservePermissions(D058EquipmentTestData.Permissions());
            Assert.That(rules.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.KineticGravity));
            var installed = rules.Snapshot;
            rules.ObservePermissions(new AbilityPermissionSnapshot(AbilityPermissionMask.None, 2));
            Assert.That(rules.Snapshot, Is.SameAs(installed));
        }
        [Test]
        public void InitialPermissionPhotoCanHaveZeroRevisionAndOlderUpdatesAreIgnored()
        {
            var rules = D058EquipmentTestData.Rules();
            rules.ObservePermissions(D058EquipmentTestData.Permissions(0));
            for (ulong i = 1; i <= 3; ++i) rules.TryCollect(D058EquipmentTestData.Context(1000 + i, i));
            Assert.That(rules.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.KineticGravity));
            rules = D058EquipmentTestData.Rules();
            rules.ObservePermissions(new AbilityPermissionSnapshot(AbilityPermissionMask.None, 2));
            rules.ObservePermissions(D058EquipmentTestData.Permissions(1));
            for (ulong i = 1; i <= 3; ++i) rules.TryCollect(D058EquipmentTestData.Context(1000 + i, i));
            Assert.That(rules.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.None));
        }
        [Test]
        public void ReservedPartsCannotAssembleEvenWhenThirdPartIsCollected()
        {
            var photo = D058EquipmentTestData.Photo(WeaponPartState.Collected, grenade: true);
            var result = WeaponAssemblyRules.Assemble(D058EquipmentTestData.Catalog(), photo, D058EquipmentTestData.Permissions());
            Assert.That(result, Is.SameAs(photo));
            Assert.That(result.Parts.Count(p => p.State == WeaponPartState.ReservedForGrenade), Is.EqualTo(2));
        }
        [Test]
        public void ThirdPartCanBePickedUpWhileTwoPartsRemainReserved()
        {
            var rules = D058EquipmentTestData.Rules(inherited:
                D058EquipmentTestData.Photo(WeaponPartState.Available, grenade: true));
            rules.ObservePermissions(D058EquipmentTestData.Permissions());
            Assert.That(rules.TryCollect(D058EquipmentTestData.Context(1003)), Is.EqualTo(WeaponPickupResult.Accepted));
            Assert.That(rules.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.None));
            Assert.That(rules.Snapshot.GrenadePrepared, Is.True);
            Assert.That(rules.Snapshot.Parts.Single(p => p.Id == 1003).State, Is.EqualTo(WeaponPartState.Collected));
        }
        [Test]
        public void TransitionPreservesActualIncompleteAndInstalledEquipmentWithoutGrantingAnything()
        {
            var n1 = D058EquipmentTestData.Rules(); n1.TryCollect(D058EquipmentTestData.Context(1002));
            var n2 = D058EquipmentTestData.Rules(LevelId.N2, n1.Snapshot);
            Assert.That(n2.Snapshot, Is.SameAs(n1.Snapshot));
            Assert.That(n2.Snapshot.Parts.Single(p => p.Id == 1002).State, Is.EqualTo(WeaponPartState.Collected));
            Assert.That(n2.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.None));
            var n3 = D058EquipmentTestData.Rules(LevelId.N3, D058EquipmentTestData.AllInstalled());
            Assert.That(n3.Snapshot.Weapons, Is.EqualTo((InstalledWeapons)7));
            Assert.That(D058EquipmentTestData.Rules(LevelId.N3).Snapshot.Weapons, Is.EqualTo(InstalledWeapons.None));
        }
        [TestCase(9UL, 20UL, 1UL, 1UL)] [TestCase(10UL, 19UL, 1UL, 1UL)]
        [TestCase(10UL, 20UL, 2UL, 1UL)] [TestCase(10UL, 20UL, 1UL, 2UL)]
        public void ObsoleteRunEpochPlayerOrPartGenerationIsRejected(ulong run, ulong epoch, ulong playerGeneration, ulong partGeneration)
        {
            var rules = D058EquipmentTestData.Rules(); var before = rules.Snapshot;
            Assert.That(rules.TryCollect(D058EquipmentTestData.Context(1001, run: run, epoch: epoch,
                generation: playerGeneration, targetGeneration: partGeneration)), Is.EqualTo(WeaponPickupResult.Obsolete));
            Assert.That(rules.Snapshot, Is.SameAs(before));
        }
        [Test]
        public void RecoveredPartRejectsOldGeneration()
        {
            var rules = D058EquipmentTestData.Rules(inherited: D058EquipmentTestData.Photo(WeaponPartState.Available, generation: 2));
            Assert.That(rules.TryCollect(D058EquipmentTestData.Context(1001)), Is.EqualTo(WeaponPickupResult.Obsolete));
            Assert.That(rules.TryCollect(D058EquipmentTestData.Context(1001, targetGeneration: 2)), Is.EqualTo(WeaponPickupResult.Accepted));
        }
        [Test]
        public void TwoPlayersCannotCollectOneIdentityTwiceAndRegisteringDoesNotChangeCommonState()
        {
            var rules = D058EquipmentTestData.Rules(); var before = rules.Snapshot;
            rules.ObservePlayer(new PlayerId(2), 1, true); Assert.That(rules.Snapshot, Is.SameAs(before));
            int events = 0; rules.SnapshotChanged += _ => ++events;
            Assert.That(rules.TryCollect(D058EquipmentTestData.Context(1001)), Is.EqualTo(WeaponPickupResult.Accepted));
            Assert.That(rules.TryCollect(D058EquipmentTestData.Context(1001, player: 2)), Is.EqualTo(WeaponPickupResult.Unavailable));
            Assert.That(events, Is.EqualTo(1));
        }
        [Test]
        public void InactiveWrongLevelDuplicateSequenceAndOldPlayerGenerationAreRejected()
        {
            var rules = D058EquipmentTestData.Rules();
            rules.ObservePlayer(D058EquipmentTestData.Player, 1, false);
            Assert.That(rules.TryCollect(D058EquipmentTestData.Context(1001)), Is.EqualTo(WeaponPickupResult.Inactive));
            rules.ObservePlayer(D058EquipmentTestData.Player, 1, true);
            Assert.That(rules.TryCollect(D058EquipmentTestData.Context(2001)), Is.EqualTo(WeaponPickupResult.WrongLevel));
            Assert.That(rules.TryCollect(D058EquipmentTestData.Context(999)), Is.EqualTo(WeaponPickupResult.Invalid));
            Assert.That(rules.TryCollect(D058EquipmentTestData.Context(1001)), Is.EqualTo(WeaponPickupResult.Accepted));
            Assert.That(rules.TryCollect(D058EquipmentTestData.Context(1002)), Is.EqualTo(WeaponPickupResult.Obsolete));
            rules.ObservePlayer(D058EquipmentTestData.Player, 2, true);
            Assert.That(rules.TryCollect(D058EquipmentTestData.Context(1002, 2)), Is.EqualTo(WeaponPickupResult.Obsolete));
            Assert.That(rules.TryCollect(D058EquipmentTestData.Context(1002, generation: 2)), Is.EqualTo(WeaponPickupResult.Accepted));
        }
    }
}
