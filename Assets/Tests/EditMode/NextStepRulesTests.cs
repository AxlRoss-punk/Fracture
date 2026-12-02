using Fracture.Contracts;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class NextStepRulesTests
    {
        private static MissionSnapshot Mission(bool first, bool second, bool completed = false, ulong epoch = 1)
            => new MissionSnapshot(new ObjectiveSnapshot(new ObjectiveId(1), first, first ? 1 : 0),
                new ObjectiveSnapshot(new ObjectiveId(2), second, second ? 1 : 0), 1, completed, epoch: epoch);

        [TestCase(false, false), TestCase(false, true), TestCase(true, false), TestCase(true, true)]
        public void N1HandlesEitherOrder(bool first, bool second)
        {
            var texts = NextStepTexts.ForLevel(GuidanceLevel.N1);
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N1, texts, Mission(first, second)),
                Is.EqualTo(!first ? texts.First : !second ? texts.Second : texts.Exit));
        }

        [TestCase(false, false), TestCase(false, true), TestCase(true, false), TestCase(true, true)]
        public void N1MissingDeviceAlwaysExplainsReturnFromZ2RegardlessOfObjectiveProgress(bool first, bool second)
        {
            var rules = DeviceTestData.Rules();
            var texts = NextStepTexts.ForLevel(GuidanceLevel.N1);
            foreach (var state in new[] { rules.Snapshot, CollectFirstPiece() })
            {
                string hint = NextStepRules.Evaluate(GuidanceLevel.N1, texts, Mission(first, second), device: state);
                Assert.That(hint, Does.StartWith("Recoge").And.EndWith(" · " + texts.DeviceReturn));
                Assert.That(hint, Does.Contain("zona inicial"));
                Assert.That(hint, Does.Contain("paso sur"));
                Assert.That(hint.Length, Is.LessThanOrEqualTo(100));
            }

            DeviceAssemblySnapshot CollectFirstPiece()
            { DeviceTestData.Collect(rules, 1001); return rules.Snapshot; }
        }

        [TestCase(null), TestCase(""), TestCase(" ")]
        public void N1ScenesWithoutReturnTextUseDefaultUntilAssemblyThenResumeMission(string missing)
        {
            var rules = DeviceTestData.Rules();
            var texts = NextStepTexts.ForLevel(GuidanceLevel.N1); texts.DeviceReturn = missing;
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N1, texts, Mission(true, false), device: rules.Snapshot),
                Is.EqualTo("Recoge A · " + NextStepTexts.ForLevel(GuidanceLevel.N1).DeviceReturn));
            texts.DeviceReturn = "Texto de retorno configurado";
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N1, texts, Mission(false, false), device: rules.Snapshot),
                Is.EqualTo("Recoge A · " + texts.DeviceReturn));
            DeviceTestData.Collect(rules, 1001); DeviceTestData.Collect(rules, 1002);
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N1, texts, Mission(false, false), device: rules.Snapshot),
                Is.EqualTo(texts.EncounterHint));
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N1, texts, Mission(true, false), device: rules.Snapshot),
                Is.EqualTo(texts.Second));
        }

        [TestCase(false, false, false), TestCase(false, false, true)]
        [TestCase(false, true, false), TestCase(false, true, true)]
        [TestCase(true, false, false), TestCase(true, false, true)]
        [TestCase(true, true, false), TestCase(true, true, true)]
        public void N2CombinesMissionAndGateWithoutRequiringCaptureAfterB(bool first, bool second, bool open)
        {
            var texts = NextStepTexts.ForLevel(GuidanceLevel.N2);
            var gate = new MagnetismState(0, 0, 3, open ? 4 : 0);
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N2, texts, Mission(first, second), gate),
                Is.EqualTo(!first ? texts.First : second ? texts.Exit : open ? texts.Second : texts.OpenMechanism));
        }

        [Test]
        public void N2GateCanCloseAgainWithoutAnyMissionRevision()
        {
            var texts = NextStepTexts.ForLevel(GuidanceLevel.N2);
            var mission = Mission(true, false);
            var open = new MagnetismState(0, 1, 3, 4);
            var closed = new MagnetismState(0, 0, 3, 0);
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N2, texts, mission, closed), Is.EqualTo(texts.OpenMechanism));
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N2, texts, mission, open), Is.EqualTo(texts.Second));
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N2, texts, mission, closed), Is.EqualTo(texts.OpenMechanism));
        }

        [TestCase(true, false), TestCase(false, true)]
        public void N2PendingClosureOrEnabledAccessStillMeansOpen(bool pending, bool access)
        {
            var texts = NextStepTexts.ForLevel(GuidanceLevel.N2);
            var mechanism = new MagnetismState(0, 0, 3, 0, gateClosePending: pending, accessEnabled: access);
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N2, texts, Mission(true, false), mechanism), Is.EqualTo(texts.Second));
        }

        [Test]
        public void OptionalMechanismDoesNotClaimGateIsOpen()
        {
            var texts = NextStepTexts.ForLevel(GuidanceLevel.N2);
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N2, texts, Mission(true, false)), Is.EqualTo(texts.SecondWithoutMechanism));
        }

        [TestCase(GuidanceLevel.N1), TestCase(GuidanceLevel.N2), TestCase(GuidanceLevel.N3)]
        public void MissingMissionOrCompletedMissionClearsGuidance(GuidanceLevel level)
        {
            var texts = NextStepTexts.ForLevel(level);
            Assert.That(NextStepRules.Evaluate(level, texts, null), Is.Empty);
            Assert.That(NextStepRules.Evaluate(level, texts, default(MissionSnapshot)), Is.Empty);
            Assert.That(NextStepRules.Evaluate(level, texts, Mission(true, true, true)), Is.Empty);
        }

        private static MissionSnapshot N3(bool cooling = false, bool stopped = false, ulong epoch = 1)
            => new MissionSnapshot(new[]
            {
                new ObjectiveSnapshot(new ObjectiveId(1), true, 1),
                new ObjectiveSnapshot(new ObjectiveId(2), cooling, cooling ? 1 : 0),
                new ObjectiveSnapshot(new ObjectiveId(3), stopped, stopped ? 1 : 0)
            }, 1, epoch);

        [TestCase(NexusPhase.F1), TestCase(NexusPhase.Transition), TestCase(NexusPhase.F2), TestCase(NexusPhase.Stopped)]
        public void N3PresentsCurrentPhaseFromLateSnapshot(NexusPhase phase)
        {
            var texts = NextStepTexts.ForLevel(GuidanceLevel.N3);
            string expected = phase == NexusPhase.F1 ? texts.NexusCooling : phase == NexusPhase.Transition
                ? texts.NexusTransition : phase == NexusPhase.F2 ? texts.NexusImpact : texts.AwaitConfirmation;
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N3, texts, N3(),
                nexus: new NexusSnapshot { Epoch = 1, Phase = phase }), Is.EqualTo(expected));
        }

        [Test]
        public void N3FallbackUsesWholeCollectionAndIgnoresNexusFromPreviousEpoch()
        {
            var texts = NextStepTexts.ForLevel(GuidanceLevel.N3);
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N3, texts, N3()), Is.EqualTo(texts.Second));
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N3, texts, N3(true)), Is.EqualTo(texts.Remaining));
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N3, texts, N3(true, epoch: 2),
                nexus: new NexusSnapshot { Epoch = 1, Phase = NexusPhase.F1 }), Is.EqualTo(texts.Remaining));
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N3, texts, N3(true, true),
                nexus: new NexusSnapshot { Epoch = 1, Phase = NexusPhase.F2 }), Is.EqualTo(texts.Exit));
        }

        [Test]
        public void TextIsDataAndDoesNotLeakBetweenLevels()
        {
            var texts = new NextStepTexts { First = "uno", Second = "dos", Exit = "tres" };
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N1, texts, Mission(false, true)), Is.EqualTo("uno"));
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N1, texts, Mission(true, false)), Is.EqualTo("dos"));
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N1, texts, Mission(true, true)), Is.EqualTo("tres"));
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N1, null, Mission(true, true)), Is.Empty);
        }
    }
}
