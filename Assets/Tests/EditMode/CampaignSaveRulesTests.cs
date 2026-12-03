using System;
using System.Linq;
using Fracture.Contracts;
using Fracture.Missions;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignSaveRulesTests
    {
        [Test]
        public void KnownStationAndCompleteCapturedReceptorValidate()
        {
            var rules = new CampaignSaveRules(CampaignSaveTestData.Content());
            Assert.That(rules.Validate(CampaignSaveTestData.Document(rich: true), out var why), Is.True, why);
        }
        [Test]
        public void ChangedContentSignatureAndResourceCapsAreRejected()
        {
            var rules = new CampaignSaveRules(CampaignSaveTestData.Content());
            Assert.That(rules.Validate(CampaignSaveTestData.Document(signature: 100), out _), Is.False);
            Assert.That(rules.Validate(CampaignSaveTestData.Document(contentVersion: "D058.2"), out _), Is.False);
            Assert.That(rules.Validate(CampaignSaveTestData.Document(lives: 4), out _), Is.False);
            Assert.That(rules.Validate(CampaignSaveTestData.Document(hostEnergy: 101), out _), Is.False);
            Assert.Throws<ArgumentException>(() => CampaignSaveTestData.Document(hostEnergy: float.NaN));
        }
        [TestCase(999UL, "safe-999")]
        [TestCase(21UL, "unknown")]
        [TestCase(10UL, "safe-10")]
        public void UnknownStationProfileOrWrongLevelAreRejected(ulong station, string profile)
        {
            var rules = new CampaignSaveRules(CampaignSaveTestData.Content());
            Assert.That(rules.Validate(CampaignSaveTestData.Document(station: station, profile: profile), out _), Is.False);
        }
        [Test]
        public void CapturedObjectiveRequiresItemPolarityAndCanonicalPoseTogether()
        {
            var rules = new CampaignSaveRules(CampaignSaveTestData.Content());
            Assert.That(rules.Validate(CampaignSaveTestData.Document(objectives: new ulong[] { 70, 71 }), out _), Is.False);
            foreach (var wrong in new[] {
                new CampaignMechanismState(80, 81, 99, -1, 83), new CampaignMechanismState(80, 81, 82, 1, 83),
                new CampaignMechanismState(80, 81, 82, -1, 999), new CampaignMechanismState(80, 99, 82, -1, 83) })
                Assert.That(rules.Validate(CampaignSaveTestData.Document(objectives: new ulong[] { 70, 71 },
                    mechanisms: new[] { wrong }), out _), Is.False);
            Assert.That(rules.Validate(CampaignSaveTestData.Document(mechanisms: new[] { CampaignSaveTestData.Captured }), out _), Is.False);
        }
        [Test]
        public void UnknownConflictingOrUnmetObjectivesAndUnknownWorldIdsAreRejected()
        {
            var rules = new CampaignSaveRules(CampaignSaveTestData.Content());
            Assert.That(rules.Validate(CampaignSaveTestData.Document(objectives: new ulong[] { 999 }), out _), Is.False);
            Assert.That(rules.Validate(CampaignSaveTestData.Document(objectives: new ulong[] { 71 },
                mechanisms: new[] { CampaignSaveTestData.Captured }), out _), Is.False);
            Assert.That(rules.Validate(CampaignSaveTestData.Document(objectives: new ulong[] { 70, 71, 72 },
                mechanisms: new[] { CampaignSaveTestData.Captured }), out _), Is.False);
            Assert.That(rules.Validate(CampaignSaveTestData.Document(enemies: new ulong[] { 999 }), out _), Is.False);
            Assert.That(rules.Validate(CampaignSaveTestData.Document(completed: true), out _), Is.False);
        }
        [Test]
        public void PermissionsNeedBossEvidenceAndInstalledWeaponNeedsAllThreeParts()
        {
            var rules = new CampaignSaveRules(CampaignSaveTestData.Content());
            Assert.That(rules.Validate(CampaignSaveTestData.Document(permission: AbilityPermissionMask.Wind), out _), Is.False);
            Assert.That(rules.Validate(CampaignSaveTestData.Document(bosses: new ulong[] { 999 }), out _), Is.False);
            Assert.That(rules.Validate(CampaignSaveTestData.Document(level: LevelId.N1, station: 10,
                bosses: new ulong[] { 503 }, permission: AbilityPermissionMask.Wind), out _), Is.False);
            var parts = CampaignSaveTestData.Inventory(InstalledWeapons.KineticGravity).Parts;
            parts[0] = new WeaponPartSnapshot(1001, 1, WeaponPartState.Collected);
            Assert.That(rules.Validate(CampaignSaveTestData.Document(rich: true,
                inventory: CampaignSaveTestData.Inventory(InstalledWeapons.KineticGravity, parts: parts)), out _), Is.False);
            Assert.That(rules.Validate(CampaignSaveTestData.Document(inventory: CampaignSaveTestData.Inventory(InstalledWeapons.Wind)), out _), Is.False);
        }
        [Test]
        public void AdvancingAfterV1ImportDoesNotInventPermissionsForTheNewLevel()
        {
            var rules = new CampaignSaveRules(CampaignSaveTestData.Content());
            var fromN1 = CampaignSaveTestData.Document(level: LevelId.N2, imported: true, importedLevel: LevelId.N1);
            Assert.That(rules.Validate(fromN1, out _), Is.True);
            var invented = CampaignSaveTestData.Document(level: LevelId.N2, imported: true, importedLevel: LevelId.N1,
                permission: AbilityPermissionMask.Push | AbilityPermissionMask.Gravity);
            Assert.That(rules.Validate(invented, out _), Is.False);
            Assert.That(CampaignSaveCodec.Decode(CampaignSaveCodec.Encode(fromN1), out var decoded), Is.EqualTo(CampaignSaveReadStatus.Valid));
            Assert.That(decoded.Station.ImportedLevel, Is.EqualTo(LevelId.N1));
        }
        [Test]
        public void NineKnownPartsRecoveryLocationsAndTwoGrenadeReservationsAreRequired()
        {
            var rules = new CampaignSaveRules(CampaignSaveTestData.Content());
            Assert.That(rules.Validate(CampaignSaveTestData.Document(inventory: new WeaponInventorySnapshot(1,
                InstalledWeapons.None, Array.Empty<WeaponPartSnapshot>())), out _), Is.False);
            var parts = CampaignSaveTestData.Inventory().Parts;
            parts[0] = new WeaponPartSnapshot(999, 1, WeaponPartState.Available, 9990);
            Assert.That(rules.Validate(CampaignSaveTestData.Document(inventory: CampaignSaveTestData.Inventory(parts: parts)), out _), Is.False);
            var recoveries = CampaignSaveTestData.Document().Station.PartRecoveries;
            recoveries[0] = new CampaignPartRecovery(1001, 1, 2);
            Assert.That(rules.Validate(CampaignSaveTestData.Document(recoveries: recoveries), out _), Is.False);
            recoveries[0] = new CampaignPartRecovery(1001, 2, 2);
            Assert.That(rules.Validate(CampaignSaveTestData.Document(recoveries: recoveries), out _), Is.False);
            parts = CampaignSaveTestData.Inventory().Parts;
            parts[0] = new WeaponPartSnapshot(1001, 1, WeaponPartState.ReservedForGrenade);
            Assert.That(rules.Validate(CampaignSaveTestData.Document(inventory: CampaignSaveTestData.Inventory(parts: parts)), out _), Is.False);
            parts[1] = new WeaponPartSnapshot(1002, 1, WeaponPartState.ReservedForGrenade);
            var grenade = CampaignSaveTestData.Document(inventory: CampaignSaveTestData.Inventory(grenade: true, parts: parts),
                permission: AbilityPermissionMask.Push | AbilityPermissionMask.Gravity, bosses: new ulong[] { 501 });
            Assert.That(rules.Validate(grenade, out var why), Is.True, why);
        }
        [TestCase(LevelId.N1, AbilityPermissionMask.None)]
        [TestCase(LevelId.N2, AbilityPermissionMask.Push | AbilityPermissionMask.Gravity)]
        [TestCase(LevelId.N3, AbilityPermissionMask.Push | AbilityPermissionMask.Gravity | AbilityPermissionMask.Magnetism)]
        public void V1ImportStartsAtLevelWithOnlyInheritedPermissionsAndNoInventedWeapons(LevelId level, AbilityPermissionMask expected)
        {
            var rules = new CampaignSaveRules(CampaignSaveTestData.Content()); string raw = "1|campaign|" + level;
            Assert.That(rules.TryImportV1(raw, CampaignSaveTestData.RunGuid, "import", out var imported, out var why), Is.True, why);
            Assert.That(imported.Station.Permissions.Granted, Is.EqualTo(expected));
            Assert.That(imported.Station.StationId, Is.EqualTo((ulong)((int)level * 10)));
            Assert.That(imported.Station.ImportedFromV1, Is.True); Assert.That(imported.Run.Lives, Is.EqualTo(3));
            Assert.That(imported.Station.Roles.All(r => r.Energy == 100), Is.True);
            Assert.That(imported.Station.Inventory.Weapons, Is.EqualTo(InstalledWeapons.None));
            Assert.That(imported.Station.Inventory.Parts.All(p => p.State == WeaponPartState.Available), Is.True);
            Assert.That(CampaignSaveCodec.Decode(CampaignSaveCodec.Encode(imported), out _), Is.EqualTo(CampaignSaveReadStatus.Valid));
            Assert.That(raw, Is.EqualTo("1|campaign|" + level));
        }
        [TestCase("2|campaign|N2")]
        [TestCase("garbage")]
        [TestCase("1|other|N2")]
        [TestCase("1|campaign|2")]
        [TestCase("1|campaign|N4")]
        [TestCase("1|campaign|None")]
        public void InvalidOrFutureLegacyProgressDoesNotBecomeANewCampaign(string raw)
        {
            var rules = new CampaignSaveRules(CampaignSaveTestData.Content());
            Assert.That(rules.TryImportV1(raw, CampaignSaveTestData.RunGuid, "import", out var result, out _), Is.False);
            Assert.That(result, Is.Null);
        }
        [Test]
        public void RestoreUsesCurrentLivesNewEpochAndFreshRolesAndRejectsReplay()
        {
            var rules = new CampaignRestoreRules(new CampaignSaveRules(CampaignSaveTestData.Content()), CampaignSaveTestData.RunId);
            var document = CampaignSaveTestData.Document(rich: true, lives: 3);
            var current = new CampaignRunSnapshot(CampaignSaveTestData.RunId, 8, 20, 1, CampaignRecoveryPhase.Playing, "station-save");
            var intent = CampaignSaveTestData.Context(epoch: 8);
            Assert.That(rules.TryPlan(intent, current, document, new PlayerId(1), 1, new PlayerId(90), 3, 100,
                out var plan, out var why, new PlayerId(50), 4), Is.True, why);
            Assert.That(plan.Request.Run.Lives, Is.EqualTo(1)); Assert.That(plan.Request.Run.WorldEpoch, Is.EqualTo(9));
            Assert.That(plan.Request.Run.Recovery, Is.EqualTo(CampaignRecoveryPhase.Restoring));
            Assert.That(plan.Request.Save.Players.Single(p => p.Player.Value == 50).Energy, Is.EqualTo(42));
            Assert.That(plan.CandidatePlayerPoses.Length, Is.EqualTo(3));
            plan.CandidatePlayerPoses[0] = 999;
            Assert.That(plan.CandidatePlayerPoses[0], Is.Not.EqualTo(999));
            var arrival = plan.Arrival(5);
            Assert.That(arrival.RunId, Is.EqualTo(CampaignSaveTestData.RunGuid));
            Assert.That(arrival.Epoch, Is.EqualTo(9)); Assert.That(arrival.OperationId, Is.EqualTo(5));
            Assert.That(arrival.WritesProgress, Is.False); Assert.That(arrival.RequireRetryRelease, Is.True);
            Assert.That(rules.TryPlan(intent, current, document, new PlayerId(1), 1, new PlayerId(90), 3, 100,
                out _, out _), Is.False);
            Assert.That(rules.TryPlan(CampaignSaveTestData.Context(epoch: 7), current, document, new PlayerId(1), 1,
                new PlayerId(90), 3, 100, out _, out _), Is.False);
        }
        [Test]
        public void DifferentRunOldPlayerGenerationOrGameOverCannotRestore()
        {
            var rules = new CampaignRestoreRules(new CampaignSaveRules(CampaignSaveTestData.Content()), CampaignSaveTestData.RunId);
            var document = CampaignSaveTestData.Document();
            var otherRun = new CampaignRunSnapshot(8, 1, 1, 3, CampaignRecoveryPhase.Playing, "station-save");
            Assert.That(rules.TryPlan(CampaignSaveTestData.Context(), otherRun, document, new PlayerId(1), 1,
                new PlayerId(1), 1, 100, out _, out _), Is.False);
            var current = document.Run;
            Assert.That(rules.TryPlan(CampaignSaveTestData.Context(), current, document, new PlayerId(1), 2,
                new PlayerId(1), 1, 100, out _, out _), Is.False);
            var gameover = new CampaignRunSnapshot(CampaignSaveTestData.RunId, 1, 2, 0, CampaignRecoveryPhase.GameOver, "station-save");
            Assert.That(rules.TryPlan(CampaignSaveTestData.Context(), gameover, document, new PlayerId(1), 1,
                new PlayerId(1), 1, 100, out _, out _), Is.False);
        }
        [Test]
        public void RuntimeCounterOlderThanPersistedCounterCannotRestoreLivesOrEpoch()
        {
            var rules = new CampaignRestoreRules(new CampaignSaveRules(CampaignSaveTestData.Content()), CampaignSaveTestData.RunId);
            var document = CampaignSaveTestData.Document(revision: 5, epoch: 4, lives: 1);
            var oldRevision = new CampaignRunSnapshot(CampaignSaveTestData.RunId, 4, 3, 3, CampaignRecoveryPhase.Playing, "station-save");
            Assert.That(rules.TryPlan(CampaignSaveTestData.Context(epoch: 4), oldRevision, document, new PlayerId(1), 1,
                new PlayerId(1), 1, 100, out _, out _), Is.False);
            var oldEpoch = new CampaignRunSnapshot(CampaignSaveTestData.RunId, 3, 5, 1, CampaignRecoveryPhase.Playing, "station-save");
            Assert.That(rules.TryPlan(CampaignSaveTestData.Context(epoch: 3), oldEpoch, document, new PlayerId(1), 1,
                new PlayerId(1), 1, 100, out _, out _), Is.False);
        }
    }
}
