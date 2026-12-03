using System;
using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Physics;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignSaveProjectionTests
    {
        [TestCase(0f, 0f, true), TestCase(0f, 1.5f, true), TestCase(0f, 2.1f, false), TestCase(1.5f, 0f, false)]
        public void SafePlayerCapsulesCheckVerticalSegmentsAsWellAsHorizontalDistance(float x, float y, bool overlaps)
            => Assert.That(CampaignPoseRules.Overlap(UnityEngine.Vector3.zero, new UnityEngine.Vector3(x, y, 0)), Is.EqualTo(overlaps));
        private static CampaignSaveContent Content()
        {
            var c = CampaignSaveTestData.Content();
            var profiles = c.Profiles.Select(p => new CampaignSafeRestoreProfile(p.Id, p.StationName, p.StationId, p.Level,
                p.PlayerPoseIds, p.Objectives, p.EnemyIds, p.BreakableIds, p.CapsuleIds, p.RewardIds, p.IsLevelStart, true)).ToArray();
            return new CampaignSaveContent(c.CampaignId, c.ContentVersion, c.ProfileSignature, 3, 100, 100, profiles,
                c.Parts.Select(p => new CampaignSavedPartDefinition(p.Id, p.Weapon, new ulong[] { 0 })).ToArray(),
                new[] { new CampaignSavedBossDefinition(1, LevelId.N1, AbilityPermissionMask.Push | AbilityPermissionMask.Gravity),
                    new CampaignSavedBossDefinition(2, LevelId.N2, AbilityPermissionMask.Magnetism),
                    new CampaignSavedBossDefinition(4, LevelId.N3, AbilityPermissionMask.Wind) });
        }
        [Test] public void B3OriginalLocationZeroImportsWithoutInventingEquipmentAndKeepsBothRoleReserves()
        {
            var rules = new CampaignSaveRules(Content());
            Assert.That(rules.TryImportV1("1|campaign|N3", CampaignSaveTestData.RunGuid, "import", out var doc, out _), Is.True);
            Assert.That(doc.Station.Inventory.Weapons, Is.EqualTo(InstalledWeapons.None));
            Assert.That(doc.Station.Inventory.Parts.All(p => p.LocationId == 0 && p.State == WeaponPartState.Available), Is.True);
            Assert.That(CampaignSaveProjection.BossMask(doc.Station, rules.Content), Is.EqualTo(3));
            Assert.That(doc.Station.EnergyFor(CampaignPlayerRole.Companion), Is.EqualTo(100));
        }
        [Test] public void B2MasksProjectToStableIdsAndBackRegardlessOfCatalogOrder()
        {
            var rules = new CampaignSaveRules(Content());
            rules.TryImportV1("1|campaign|N2", CampaignSaveTestData.RunGuid, "import", out var imported, out _);
            var session = new CampaignSaveSession(rules, CampaignSaveTestData.RunGuid, 1, 1, imported);
            session.Restored(new CampaignRunSnapshot(session.Run.RunId, 2, 2, 3, CampaignRecoveryPhase.Restoring, session.Run.LastSaveId));
            var catalog = new[] { new EnergyObjectDefinition(new EntityId(110), EnergyObjectKind.Capsule),
                new EnergyObjectDefinition(new EntityId(100), EnergyObjectKind.Breakable) };
            var doc = CampaignSaveProjection.Capture(session, rules.Content.FindStation(21), imported.Station.Permissions,
                1, imported.Station.Inventory, new[] { new CampaignRoleEnergy(CampaignPlayerRole.Host, 15),
                    new CampaignRoleEnergy(CampaignPlayerRole.Companion, 42) }, Array.Empty<ulong>(),
                Array.Empty<CampaignMechanismState>(), Array.Empty<ulong>(), catalog, new EnergyWorldSnapshot(10, 1, 2),
                Array.Empty<EntityId>(), null, false);
            Assert.That(rules.Validate(doc, out _), Is.True);
            Assert.That(doc.Station.BrokenProps, Is.EqualTo(new ulong[] { 100 }));
            Assert.That(doc.Station.ConsumedCapsules, Is.EqualTo(new ulong[] { 110 }));
            var back = CampaignSaveProjection.EnergyWorld(doc.Station, catalog.Reverse().ToArray());
            Assert.That(back.Broken, Is.EqualTo(1)); Assert.That(back.Collected, Is.EqualTo(2));
            Assert.That(doc.Station.EnergyFor(CampaignPlayerRole.Companion), Is.EqualTo(42));
        }
        [Test] public void CompletionPersistsMetadataWithoutSavingPostStationObjectivesOrEnergy()
        {
            var rules = new CampaignSaveRules(Content());
            rules.TryImportV1("1|campaign|N2", CampaignSaveTestData.RunGuid, "import", out var doc, out _);
            var session = new CampaignSaveSession(rules, CampaignSaveTestData.RunGuid, 1, 1, doc);
            session.Restored(new CampaignRunSnapshot(session.Run.RunId, 2, 2, 3, CampaignRecoveryPhase.Restoring, session.Run.LastSaveId));
            var completed = session.MarkCompleted();
            Assert.That(completed.Station.CampaignCompleted, Is.True); Assert.That(completed.Station.Objectives, Is.Empty);
            Assert.That(completed.Station.EnergyFor(CampaignPlayerRole.Host), Is.EqualTo(100));
            Assert.That(completed.Station.StationId, Is.EqualTo(doc.Station.StationId));
            Assert.That(session.MarkCompleted(), Is.Null);
        }
        [Test] public void SafeEquipmentSelectionCanBePreparedWhileClosedAndRejectsCommandsUntilResume()
        {
            var catalog = new WeaponRecipeCatalog(new[] {
                new WeaponRecipeDefinition(WeaponKind.KineticGravity, LevelId.N1, new ulong[] {1001,1002,1003}),
                new WeaponRecipeDefinition(WeaponKind.Magnetic, LevelId.N2, new ulong[] {2001,2002,2003}),
                new WeaponRecipeDefinition(WeaponKind.Wind, LevelId.N3, new ulong[] {3001,3002,3003}) });
            var profile = new CampaignFeatureProfile("D058.1", CampaignSystems.BossPermissions | CampaignSystems.Energy | CampaignSystems.Equipment,
                new[] { new CampaignCatalogStamp("parts", catalog.Signature), new CampaignCatalogStamp("recipes", catalog.Signature),
                    new CampaignCatalogStamp("shared-rules", 1) });
            var scope = new CampaignRuntimePorts(profile, 10);
            using (var equipment = new EquipmentRules(scope, catalog, new WeaponProfile(.8f), LevelId.N1))
            {
                scope.InvalidateWorld(2); equipment.Restore(WeaponInventoryRules.CreateInitial(catalog));
                var source = equipment.RestorePlayer(new PlayerId(1), 3, 4);
                Assert.That(source.Selection.Weapon, Is.EqualTo(WeaponKind.Base));
                Assert.That(source.Selection.Ability, Is.EqualTo(AbilityKind.None));
                Assert.That(equipment.TrySelect(scope.Context(new CommandId(new PlayerId(1), 1, 3)), AbilityKind.Gravity, MagneticPolarity.None), Is.False);
                scope.ResumeAfterRestore(); Assert.Throws<InvalidOperationException>(() => equipment.RestorePlayer(new PlayerId(1), 3, 4));
            }
        }
        [Test] public void MagneticCaptureRestoreDoesNotReplayAccessValidation()
        {
            var rules = new MagnetismRules(new MagnetismSettings(10, 10, 10, 10, 10, 2, 1, 1), captureRequiresAlteredGravity: true);
            int events = 0; rules.AccessValidated += _ => ++events;
            rules.RestoreCapture(7, MagneticPolarity.Negative);
            Assert.That(rules.State.LatchedBody, Is.EqualTo(7)); Assert.That(rules.Polarity(7), Is.EqualTo(MagneticPolarity.Negative));
            Assert.That(rules.State.MechanismActive, Is.True); Assert.That(events, Is.Zero);
        }
    }
}
