using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class D058ProgressionTests
    {
        [Test]
        public void ReorderedBossPhotosCannotReassembleEquipmentRestoredWithoutThePermission()
        {
            var scope = D058EnergyTestData.Scope(CampaignSystems.BossPermissions | CampaignSystems.Energy | CampaignSystems.Equipment);
            var replica = new BossProgressionReplica(BossUnlockRulesTests.Catalog());
            scope.BindPermissions(replica);
            using (var equipment = new EquipmentRules(scope, D058EquipmentTestData.Catalog(), new WeaponProfile(.8f),
                LevelId.N1, D058EquipmentTestData.Photo(WeaponPartState.Collected)))
            {
                var cursor = new BossGrantMessageCursor();
                Assert.That(replica.Apply(58, 1, 0, 0, 1, default), Is.True);
                cursor.Observe(replica.Progression);
                Assert.That(replica.Apply(58, 1, 1, (AbilityPermissionMask)3, 2, new EntityId(101)), Is.True);
                Assert.That(equipment.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.KineticGravity));
                Assert.That(cursor.Observe(replica.Progression), Is.Not.Empty);

                scope.InvalidateWorld(2);
                equipment.Restore(D058EquipmentTestData.Photo(WeaponPartState.Collected));
                Assert.That(replica.Apply(58, 2, 0, 0, 1, default), Is.True);
                Assert.That(cursor.Observe(replica.Progression), Is.Empty);
                scope.ResumeAfterRestore();
                equipment.ObservePlayer(new PlayerId(1), 1, 1, true);
                var restored = equipment.Snapshot;
                Assert.That(replica.Apply(58, 1, 1, (AbilityPermissionMask)3, 999, new EntityId(101)), Is.False);
                D058TransversalTestData.SameInventory(D058EquipmentTestData.Catalog(), equipment.Snapshot, restored);
                Assert.That(equipment.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.None));
                Assert.That(cursor.Observe(replica.Progression), Is.Empty);

                Assert.That(replica.Apply(58, 2, 1, (AbilityPermissionMask)3, 2, new EntityId(101)), Is.True);
                Assert.That(equipment.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.KineticGravity));
                Assert.That(cursor.Observe(replica.Progression), Is.Not.Empty);
                var assembled = equipment.Snapshot;
                Assert.That(replica.Apply(58, 2, 1, (AbilityPermissionMask)3, 2, new EntityId(101)), Is.True);
                Assert.That(equipment.Snapshot, Is.SameAs(assembled));
                Assert.That(cursor.Observe(replica.Progression), Is.Empty);
            }
            scope.Close();
        }

        [Test]
        public void RepeatedAuthorityRestoresConvergeOnALateReplicaWithoutHistoricalGrantMessages()
        {
            var catalog = BossUnlockRulesTests.Catalog();
            var authority = new BossUnlockRules(catalog, 58, 1);
            var replica = new BossProgressionReplica(catalog);
            var cursor = new BossGrantMessageCursor();
            for (ulong epoch = 2; epoch <= 11; ++epoch)
            {
                var previous = authority.Progression;
                authority.Restore(epoch, 1);
                var photo = authority.Progression;
                Assert.That(replica.Apply(58, epoch, photo.DefeatedMask, photo.Permissions.Granted,
                    photo.Permissions.Revision, photo.Permissions.Origin), Is.True);
                Assert.That(cursor.Observe(replica.Progression), Is.Empty);
                Assert.That(replica.Apply(58, previous.WorldEpoch, previous.DefeatedMask, previous.Permissions.Granted,
                    previous.Permissions.Revision, previous.Permissions.Origin), Is.False);
                Assert.That(authority.AcceptNeutralization(LevelId.N2,
                    new SentinelNeutralized(new EntityId(202), NeutralizationCause.Fall, 1), 58, epoch - 1), Is.False);
                Assert.That(replica.Progression.DefeatedMask, Is.EqualTo(1));
                Assert.That(replica.Permissions.Granted, Is.EqualTo((AbilityPermissionMask)3));
            }
        }
    }
}
