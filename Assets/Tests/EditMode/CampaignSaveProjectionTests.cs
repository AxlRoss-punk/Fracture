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
        private static readonly CampaignMechanismState Independent = new CampaignMechanismState(584220, 1, 584250, -1, 5842210);
        private static readonly CampaignMechanismState Alternative = new CampaignMechanismState(584220, 1, 584251, -1, 5842210);
        private static CampaignSaveContent IndependentContent(bool legacyObjectives = false)
        {
            var c = CampaignSaveTestData.Content();
            var profiles = c.Profiles.Select(p => new CampaignSafeRestoreProfile(p.Id, p.StationName, p.StationId, p.Level,
                p.PlayerPoseIds, legacyObjectives ? p.Objectives : new[] { new CampaignSavedObjectiveRule(1), new CampaignSavedObjectiveRule(2) },
                p.EnemyIds, p.BreakableIds, p.CapsuleIds, p.RewardIds, p.IsLevelStart, p.AllowsCompletion,
                new[] { Independent }, new[] { Alternative })).ToArray();
            return new CampaignSaveContent(c.CampaignId, c.ContentVersion, c.ProfileSignature, 3, 100, 100, profiles, c.Parts, c.Bosses);
        }
        [TestCase(0, 0UL), TestCase(0, 584250UL), TestCase(0, 584251UL),
            TestCase(1, 0UL), TestCase(1, 584250UL), TestCase(1, 584251UL),
            TestCase(2, 0UL), TestCase(2, 584250UL), TestCase(2, 584251UL),
            TestCase(3, 0UL), TestCase(3, 584250UL), TestCase(3, 584251UL)]
        public void N2ReceiverIsOptionalRegardlessOfIndependentStabilizers(int mask, ulong item)
        {
            var objectives = new ulong[] { 1, 2 }.Where(id => (mask & (1 << ((int)id - 1))) != 0).ToArray();
            var doc = CampaignSaveTestData.Document(objectives: objectives,
                mechanisms: item == 0 ? null : new[] { new CampaignMechanismState(584220, 1, item, -1, 5842210) });
            Assert.That(CampaignSaveCodec.Decode(CampaignSaveCodec.Encode(doc), out var decoded), Is.EqualTo(CampaignSaveReadStatus.Valid));
            Assert.That(new CampaignSaveRules(IndependentContent()).Validate(decoded, out var why), Is.True, why);
            Assert.That(decoded.Station.Objectives, Is.EqualTo(objectives));
            Assert.That(decoded.Station.Mechanisms.Length, Is.EqualTo(item == 0 ? 0 : 1));
        }
        [TestCase(999UL, 1UL, 584250UL, -1, 5842210UL), TestCase(584220UL, 2UL, 584250UL, -1, 5842210UL),
            TestCase(584220UL, 1UL, 999UL, -1, 5842210UL), TestCase(584220UL, 1UL, 584251UL, 1, 5842210UL),
            TestCase(584220UL, 1UL, 584251UL, -1, 999UL)]
        public void IndependentReceiverRejectsUnknownIdentityStateItemPolarityAndPose(ulong id, ulong state, ulong item, int polarity, ulong pose)
        {
            var doc = CampaignSaveTestData.Document(mechanisms: new[] { new CampaignMechanismState(id, state, item, polarity, pose) });
            Assert.That(new CampaignSaveRules(IndependentContent()).Validate(doc, out _), Is.False);
        }
        [Test] public void OptionalReceiverDoesNotRelaxObjectiveBoundMechanismsOrUnknownObjectives()
        {
            var rules = new CampaignSaveRules(IndependentContent(legacyObjectives: true));
            Assert.That(rules.Validate(CampaignSaveTestData.Document(objectives: new ulong[] { 70, 71 },
                mechanisms: new[] { Alternative }), out _), Is.False);
            Assert.That(rules.Validate(CampaignSaveTestData.Document(objectives: new ulong[] { 70, 71 },
                mechanisms: new[] { Alternative, CampaignSaveTestData.Captured }), out _), Is.True);
            Assert.That(rules.Validate(CampaignSaveTestData.Document(mechanisms: new[] { CampaignSaveTestData.Captured }), out _), Is.False);
            Assert.That(rules.Validate(CampaignSaveTestData.Document(objectives: new ulong[] { 999 },
                mechanisms: new[] { Alternative }), out _), Is.False);
        }
        [Test] public void IndependentDeclarationsRejectDuplicatesOrAmbiguousObjectiveOwnershipAndCopyTheirArrays()
        {
            CampaignSafeRestoreProfile Profile(CampaignMechanismState[] canonical, CampaignMechanismState[] alternatives = null,
                CampaignSavedObjectiveRule[] objectives = null) => new CampaignSafeRestoreProfile("p", "s", 1, LevelId.N2,
                    new ulong[] { 1, 2, 3 }, objectives, mechanisms: canonical, alternatives: alternatives);
            Assert.Throws<ArgumentException>(() => Profile(new[] { Independent, Independent }));
            Assert.Throws<ArgumentException>(() => Profile(new[] { Independent }, new[] { Alternative, Alternative }));
            Assert.Throws<ArgumentException>(() => Profile(new[] { Independent }, new[] { Independent }));
            Assert.Throws<ArgumentException>(() => Profile(null, new[] { Alternative }));
            Assert.Throws<ArgumentException>(() => Profile(new[] { default(CampaignMechanismState) }));
            Assert.Throws<ArgumentException>(() => Profile(new[] { Independent }, new[] { CampaignSaveTestData.Captured }));
            Assert.Throws<ArgumentException>(() => Profile(new[] { Independent }, objectives:
                new[] { new CampaignSavedObjectiveRule(1, mechanisms: new[] { Independent }) }));
            var canonical = new[] { Independent }; var alternatives = new[] { Alternative }; var profile = Profile(canonical, alternatives);
            canonical[0] = default; alternatives[0] = default;
            profile.Mechanisms[0] = default; profile.AlternativeMechanisms[0] = default;
            Assert.That(profile.AcceptsIndependent(Independent), Is.True); Assert.That(profile.AcceptsIndependent(Alternative), Is.True);
            Assert.Throws<ArgumentException>(() => CampaignSaveTestData.Document(mechanisms: new[] { Independent, Alternative }));
        }
        [TestCase(0UL, false), TestCase(584250UL, false), TestCase(584251UL, false),
            TestCase(0UL, true), TestCase(584250UL, true), TestCase(584251UL, true)]
        public void ProjectionAndRestorePlanPreserveOptionalReceiverForOneOrTwoRoles(ulong item, bool companion)
        {
            var rules = new CampaignSaveRules(IndependentContent());
            var session = new CampaignSaveSession(rules, CampaignSaveTestData.RunGuid, 1, 1);
            var doc = CampaignSaveProjection.Capture(session, rules.Content.FindStation(21), new AbilityPermissionSnapshot(AbilityPermissionMask.None, 1),
                0, CampaignSaveTestData.Inventory(), new[] { new CampaignRoleEnergy(CampaignPlayerRole.Host, 65),
                    new CampaignRoleEnergy(CampaignPlayerRole.Companion, 42) }, Array.Empty<ulong>(),
                item == 0 ? Array.Empty<CampaignMechanismState>() : new[] { new CampaignMechanismState(584220, 1, item, -1, 5842210) },
                Array.Empty<ulong>(), Array.Empty<EnergyObjectDefinition>(), new EnergyWorldSnapshot(1, 0, 0), Array.Empty<EntityId>(), null, false);
            Assert.That(rules.Validate(doc, out var why), Is.True, why);
            var restore = new CampaignRestoreRules(rules, session.Run.RunId);
            Assert.That(restore.TryPlan(CampaignSaveTestData.Context(), doc.Run, doc, new PlayerId(1), 1,
                new PlayerId(1), 1, 100, out var plan, out why, companion ? new PlayerId(2) : default, companion ? 1UL : 0), Is.True, why);
            Assert.That(plan.Station.Objectives, Is.Empty);
            Assert.That(plan.Station.Mechanisms.Length, Is.EqualTo(item == 0 ? 0 : 1));
            if (item != 0) Assert.That(plan.Station.Mechanisms[0].ItemId, Is.EqualTo(item));
            Assert.That(plan.Request.Save.Players.Length, Is.EqualTo(companion ? 2 : 1));
        }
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
