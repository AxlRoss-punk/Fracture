using System;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class BossUnlockRulesTests
    {
        internal static BossUnlockEntry[] Catalog() => new[]
        {
            new BossUnlockEntry(LevelId.N1, new EntityId(101), 1, AbilityPermissionMask.Push | AbilityPermissionMask.Gravity),
            new BossUnlockEntry(LevelId.N2, new EntityId(202), 2, AbilityPermissionMask.Magnetism),
            new BossUnlockEntry(LevelId.N3, new EntityId(301), 4, AbilityPermissionMask.Wind)
        };
        private static SentinelNeutralized Impact(ulong id = 101) => new SentinelNeutralized(new EntityId(id), NeutralizationCause.Impact, 10, new EntityId(9));
        [Test] public void DuplicateNeutralizationGrantsOnceAndPartsCannotRevokeIt()
        {
            var rules = new BossUnlockRules(Catalog(), 1, 1); int notices = 0;
            rules.PermissionsChanged += _ => ++notices;
            Assert.That(rules.Permissions.Granted, Is.EqualTo(AbilityPermissionMask.None));
            Assert.That(rules.AcceptNeutralization(LevelId.N1, Impact(), 1, 1), Is.True);
            ulong revision = rules.Permissions.Revision;
            Assert.That(rules.AcceptNeutralization(LevelId.N1, Impact(), 1, 1), Is.False);
            Assert.That(rules.Permissions.Revision, Is.EqualTo(revision)); Assert.That(notices, Is.EqualTo(1));
            Assert.That(rules.Permissions.Allows(AbilityKind.Push) && rules.Permissions.Allows(AbilityKind.Gravity), Is.True);
            Assert.That(rules.Permissions.Allows(AbilityKind.Magnetism), Is.False);
        }
        [TestCase(999UL, 1UL, 1UL, LevelId.N1)]
        [TestCase(101UL, 2UL, 1UL, LevelId.N1)]
        [TestCase(101UL, 1UL, 2UL, LevelId.N1)]
        [TestCase(101UL, 1UL, 1UL, LevelId.N2)]
        public void WrongActorRunEpochOrLevelCannotGrant(ulong actor, ulong run, ulong epoch, LevelId level)
        { var rules = new BossUnlockRules(Catalog(), 1, 1); Assert.That(rules.AcceptNeutralization(level, Impact(actor), run, epoch), Is.False); Assert.That(rules.Progression.DefeatedMask, Is.Zero); }
        [Test] public void ImpactWithoutEnvironmentalBodyIsRejected()
        {
            var rules = new BossUnlockRules(Catalog(), 1, 1);
            Assert.That(rules.AcceptNeutralization(LevelId.N1, new SentinelNeutralized(new EntityId(101), NeutralizationCause.Impact, 1), 1, 1), Is.False);
            Assert.That(rules.AcceptNeutralization(LevelId.N1, new SentinelNeutralized(new EntityId(101), (NeutralizationCause)99, 1), 1, 1), Is.False);
            Assert.That(rules.AcceptNeutralization(LevelId.N1, new SentinelNeutralized(new EntityId(101), NeutralizationCause.Fall, 1), 1, 1), Is.True);
        }
        [Test] public void TeammateAndLateArrivalUseTheSamePermissionsWithoutRepeatingRewards()
        {
            var rules = new BossUnlockRules(Catalog(), 1, 1);
            var teammate = new CampaignRuntimePorts(D058TestData.Profile(), 1); teammate.BindPermissions(rules);
            var live = new BossGrantMessageCursor(); Assert.That(live.Observe(rules.Progression), Is.Empty);
            rules.AcceptNeutralization(LevelId.N1, Impact(), 1, 1);
            Assert.That(teammate.Permissions.Allows(AbilityKind.Gravity), Is.True);
            Assert.That(live.Observe(rules.Progression), Does.Contain("Empuje y Gravedad"));
            Assert.That(live.Observe(rules.Progression), Is.Empty);
            var late = new CampaignRuntimePorts(D058TestData.Profile(), 1); late.BindPermissions(rules);
            Assert.That(late.Permissions.Granted, Is.EqualTo(teammate.Permissions.Granted));
            Assert.That(new BossGrantMessageCursor().Observe(rules.Progression), Is.Empty);
        }
        [Test] public void RestoredBossRequiresFreshEvidenceAndRestorationIsSilent()
        {
            var rules = new BossUnlockRules(Catalog(), 1, 1); var cursor = new BossGrantMessageCursor();
            cursor.Observe(rules.Progression); rules.AcceptNeutralization(LevelId.N1, Impact(), 1, 1); cursor.Observe(rules.Progression);
            rules.Restore(2, 0);
            Assert.That(rules.Permissions.Granted, Is.EqualTo(AbilityPermissionMask.None)); Assert.That(cursor.Observe(rules.Progression), Is.Empty);
            Assert.That(rules.AcceptNeutralization(LevelId.N1, Impact(), 1, 1), Is.False);
            Assert.That(rules.AcceptNeutralization(LevelId.N1, Impact(), 1, 2), Is.True);
            Assert.That(cursor.Observe(rules.Progression), Is.Not.Empty);
        }
        [Test] public void GuardianGrantsMagnetismAndZ1SentinelGrantsWindButNexusDoesNot()
        {
            var rules = new BossUnlockRules(Catalog(), 1, 1, 1);
            Assert.That(rules.AcceptNeutralization(LevelId.N2, Impact(202), 1, 1), Is.True);
            Assert.That(rules.Permissions.Allows(AbilityKind.Magnetism), Is.True);
            Assert.That(rules.AcceptNeutralization(LevelId.N3, Impact(999), 1, 1), Is.False);
            Assert.That(rules.Permissions.Allows(AbilityKind.Wind), Is.False);
            Assert.That(rules.AcceptNeutralization(LevelId.N3, Impact(301), 1, 1), Is.True);
            Assert.That(rules.Progression.DefeatedMask, Is.EqualTo(7)); Assert.That(rules.Permissions.Granted, Is.EqualTo((AbilityPermissionMask)15));
        }
        [Test] public void SessionCarryPreservesActualUnlocksAndFullRestartUsesLevelEntry()
        {
            var carry = new BossProgressionCarry(); Assert.That(carry.Enter(1, LevelId.N1), Is.Zero);
            var rules = new BossUnlockRules(Catalog(), 1, 1); rules.AcceptNeutralization(LevelId.N1, Impact(), 1, 1); carry.Observe(rules.Progression);
            Assert.That(carry.Enter(1, LevelId.N2), Is.EqualTo(1));
            carry.Observe(new BossProgressionSnapshot(1, 2, 3, default));
            Assert.That(carry.Enter(1, LevelId.N2), Is.EqualTo(1));
            Assert.That(carry.Enter(2, LevelId.N3), Is.Zero); // Entrar en N3 no regala N1/N2.
        }
        [Test] public void ReplicaRejectsForgedPermissionsAndObsoleteSnapshots()
        {
            var replica = new BossProgressionReplica(Catalog());
            Assert.That(replica.Apply(1, 1, 1, (AbilityPermissionMask)15, 1, default), Is.False);
            Assert.That(replica.Apply(1, 1, 1, (AbilityPermissionMask)3, 2, new EntityId(101)), Is.True);
            Assert.That(replica.Apply(1, 1, 0, 0, 1, default), Is.False);
            Assert.That(replica.Apply(1, 1, 0, 0, 3, default), Is.False);
            Assert.That(replica.Apply(1, 2, 0, 0, 1, default), Is.True);
            Assert.That(replica.Apply(1, 1, 1, (AbilityPermissionMask)3, 4, default), Is.False);
        }
        [Test] public void IncompleteOrAlteredBossCatalogFailsClosed()
        {
            Assert.Throws<ArgumentException>(() => new BossUnlockRules(new BossUnlockEntry[0], 1, 1));
            var rows = Catalog(); rows[0] = new BossUnlockEntry(LevelId.N1, new EntityId(101), 1, AbilityPermissionMask.Wind);
            Assert.Throws<ArgumentException>(() => new BossUnlockRules(rows, 1, 1));
            Assert.Throws<ArgumentException>(() => new BossUnlockRules(Catalog(), 1, 1, 8));
        }
        [Test] public void ReusedActorIdIsDisambiguatedByLevelAsInTheMountedCampaign()
        {
            var catalog = Catalog();
            for (int i = 0; i < catalog.Length; ++i)
                catalog[i] = new BossUnlockEntry(catalog[i].Level, new EntityId(1002), catalog[i].Bit, catalog[i].Grants);
            var rules = new BossUnlockRules(catalog, 1, 1);
            Assert.That(rules.AcceptNeutralization(LevelId.N1, Impact(1002), 1, 1), Is.True);
            Assert.That(rules.Progression.DefeatedMask, Is.EqualTo(1)); Assert.That(rules.Permissions.Allows(AbilityKind.Wind), Is.False);
            Assert.That(rules.AcceptNeutralization(LevelId.N2, Impact(1003), 1, 1), Is.False);
            Assert.That(rules.AcceptNeutralization(LevelId.N2, Impact(1002), 1, 1), Is.True);
            Assert.That(rules.Progression.DefeatedMask, Is.EqualTo(3));
        }
    }
}
