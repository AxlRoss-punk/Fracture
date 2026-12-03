using Fracture.Contracts;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class DevicePresentationTests
    {
        [Test]
        public void LockedTextAndNextStepNameTheRemainingPieceThenYieldToMissionGuidance()
        {
            var rules = DeviceTestData.Rules();
            Assert.That(DevicePresentation.LockedText(rules.Snapshot, AbilityKind.Push), Does.Contain("A"));
            Assert.That(DevicePresentation.NextStep(rules.Snapshot), Is.EqualTo("Recoge A"));
            DeviceTestData.Collect(rules, 1001);
            Assert.That(DevicePresentation.LockedText(rules.Snapshot, AbilityKind.Push), Is.Empty);
            Assert.That(DevicePresentation.LockedText(rules.Snapshot, AbilityKind.Gravity), Does.Contain("B"));
            Assert.That(DevicePresentation.NextStep(rules.Snapshot), Is.EqualTo("Recoge B"));
            DeviceTestData.Collect(rules, 1002);
            Assert.That(DevicePresentation.LockedText(rules.Snapshot, AbilityKind.Push), Is.Empty);
            Assert.That(DevicePresentation.NextStep(rules.Snapshot), Is.Empty);
        }
        [Test]
        public void LivePickupAndAssemblyMessagesUseTheDataAndAreNotReplayed()
        {
            var rules = DeviceTestData.Rules(); var cursor = new DeviceMessageCursor();
            Assert.That(cursor.Observe(rules.Snapshot), Is.Empty);
            DeviceTestData.Collect(rules, 1001); Assert.That(cursor.Observe(rules.Snapshot), Is.EqualTo("A instalado: Empuje (1)"));
            Assert.That(cursor.Observe(rules.Snapshot), Is.Empty);
            DeviceTestData.Collect(rules, 1002); Assert.That(cursor.Observe(rules.Snapshot), Is.EqualTo("Ensamblado"));
            Assert.That(new DeviceMessageCursor().Observe(rules.Snapshot), Is.Empty);
            rules.RestartLevel(11); Assert.That(cursor.Observe(rules.Snapshot), Is.Empty);
        }
        [Test]
        public void BAloneStillGuidesToAAndCollectingAThenAnnouncesAssembly()
        {
            var rules = DeviceTestData.Rules(); var cursor = new DeviceMessageCursor(); cursor.Observe(rules.Snapshot);
            DeviceTestData.Collect(rules, 1002);
            Assert.That(cursor.Observe(rules.Snapshot), Is.EqualTo("B recogida"));
            Assert.That(DevicePresentation.LockedText(rules.Snapshot, AbilityKind.Gravity), Does.Contain("A"));
            Assert.That(DevicePresentation.NextStep(rules.Snapshot), Is.EqualTo("Recoge A"));
            DeviceTestData.Collect(rules, 1001);
            Assert.That(cursor.Observe(rules.Snapshot), Is.EqualTo("Ensamblado"));
        }
        [Test]
        public void GuidancePrefersMissingImmediateRequiredToolEvenWhenItHasAHigherId()
        {
            var catalog = new DeviceAssemblyCatalog(new[] { new DeviceLevelDefinition(LevelId.N1) }, new[] {
                new DevicePieceDefinition(1, "B", LevelId.N1, true, new[] { AbilityKind.Gravity }),
                new DevicePieceDefinition(2, "A", LevelId.N1, true, new[] { AbilityKind.Push }, grantOnPickup: true) });
            var state = new DeviceAssemblySnapshot(catalog, LevelId.N1, 10, true, null);
            Assert.That(state.FirstMissingRequired().Id, Is.EqualTo(2));
            Assert.That(DevicePresentation.NextStep(state), Is.EqualTo("Recoge A (E)"));
            Assert.That(DevicePresentation.LockedText(state, AbilityKind.Push), Is.EqualTo("BLOQUEADO — recoge A"));
        }
        [TestCase(LevelId.N2, 2001UL, "Magnetismo (3)")] [TestCase(LevelId.N3, 3001UL, "Viento (5)")]
        public void CoreNotificationsUseTheirPieceText(LevelId level, ulong id, string text)
        {
            var rules = DeviceTestData.Rules(level); var cursor = new DeviceMessageCursor(); cursor.Observe(rules.Snapshot);
            DeviceTestData.Collect(rules, id); Assert.That(cursor.Observe(rules.Snapshot), Is.EqualTo(text));
        }
        [Test]
        public void TwoCoalescedPickupsShowAssemblyAndFirstReplicaNeverShowsHistory()
        {
            var rules = DeviceTestData.Rules(); var cursor = new DeviceMessageCursor(); cursor.Observe(rules.Snapshot);
            DeviceTestData.Collect(rules, 1002); DeviceTestData.Collect(rules, 1001);
            Assert.That(cursor.Observe(rules.Snapshot), Is.EqualTo("Ensamblado"));
            var pending = new DeviceMessageCursor(); pending.Observe(new DeviceAssemblySnapshot(rules.Snapshot.Catalog, LevelId.N1, 0, true, null));
            Assert.That(pending.Observe(rules.Snapshot), Is.Empty);
        }
        [Test]
        public void MissingConfigurationAndDisabledBlockingDoNotChangeGuidanceOrShowLockedMessages()
        {
            foreach (var state in new[] { DeviceAssemblySnapshot.Unrestricted, DeviceTestData.Rules(blocking: false).Snapshot })
            {
                Assert.That(DevicePresentation.NextStep(state), Is.Empty);
                Assert.That(DevicePresentation.LockedText(state, AbilityKind.Wind), Is.Empty);
            }
        }
        [Test]
        public void PieceIdsHaveTheirOwnObjectiveNamespaceAndDoNotOccupyStabilizerSlots()
        {
            Assert.That(DeviceAssemblySnapshot.IsPieceObjective(DeviceAssemblySnapshot.InteractionId(1001)), Is.True);
            Assert.That(DeviceAssemblySnapshot.IsPieceObjective(new ObjectiveId(1001)), Is.False);
        }
        [Test]
        public void NextStepRulesPreferCurrentRequiredPieceAndKeepVictoryAndLaboratoryBehavior()
        {
            var rules = DeviceTestData.Rules();
            var mission = new MissionSnapshot(new ObjectiveSnapshot(new ObjectiveId(1), false, 0),
                new ObjectiveSnapshot(new ObjectiveId(2), false, 0), 0, false, 0);
            var texts = NextStepTexts.ForLevel(GuidanceLevel.N1);
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N1, texts, mission, device: rules.Snapshot), Is.EqualTo("Recoge A · " + texts.DeviceReturn));
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N1, texts, mission, device: DeviceAssemblySnapshot.Unrestricted),
                Is.EqualTo(NextStepRules.Evaluate(GuidanceLevel.N1, texts, mission)));
            var victory = new MissionSnapshot(mission.First, mission.Second, 1, true, 1);
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N1, texts, victory, device: rules.Snapshot), Is.Empty);
        }
    }
}
