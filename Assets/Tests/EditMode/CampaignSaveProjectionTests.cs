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
        [Test] public void SafeLifeRestorePublishesFreshGenerationAndConfiguredGraceWithoutHistoricalRespawn()
        {
            var life = new PlayerLife(new PlayerId(1), 1.5f, 2);
            int respawns = 0; life.PlayerRespawned += _ => ++respawns;
            life.RestoreSafe(10);
            Assert.That(life.State, Is.EqualTo(PlayerLifeState.Active)); Assert.That(life.Generation, Is.EqualTo(2));
            Assert.That(life.HasGrace(11.99), Is.True); Assert.That(life.HasGrace(12), Is.False);
            Assert.That(respawns, Is.Zero);
        }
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
        [TestCase(82UL, -1, 83UL, true), TestCase(84UL, -1, 83UL, true), TestCase(85UL, -1, 83UL, false),
            TestCase(84UL, 1, 83UL, false), TestCase(84UL, -1, 99UL, false)]
        public void ReceiverPersistsTheActualEligibleBoxWithoutAcceptingUnknownItemsOrChangingItsCanonicalPose(
            ulong item, int polarity, ulong pose, bool accepted)
        {
            var original = CampaignSaveTestData.Content();
            var profiles = original.Profiles.Select(p => new CampaignSafeRestoreProfile(p.Id, p.StationName, p.StationId, p.Level,
                p.PlayerPoseIds, p.Objectives.Select(o => new CampaignSavedObjectiveRule(o.Id, o.Requires, o.Excludes, o.Mechanisms,
                    o.Id == 71 ? new[] { new CampaignMechanismState(80, 81, 84, -1, 83) } : null)).ToArray(),
                p.EnemyIds, p.BreakableIds, p.CapsuleIds, p.RewardIds, p.IsLevelStart, p.AllowsCompletion)).ToArray();
            var content = new CampaignSaveContent(original.CampaignId, original.ContentVersion, original.ProfileSignature,
                3, 100, 100, profiles, original.Parts, original.Bosses);
            var doc = CampaignSaveTestData.Document(objectives: new ulong[] { 70, 71 },
                mechanisms: new[] { new CampaignMechanismState(80, 81, item, polarity, pose) });
            Assert.That(CampaignSaveCodec.Decode(CampaignSaveCodec.Encode(doc), out var decoded), Is.EqualTo(CampaignSaveReadStatus.Valid));
            Assert.That(new CampaignSaveRules(content).Validate(decoded, out _), Is.EqualTo(accepted));
            Assert.That(decoded.Station.Mechanisms[0].ItemId, Is.EqualTo(item));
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
