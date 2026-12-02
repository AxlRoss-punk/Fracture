using Fracture.Contracts;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class DeviceEncounterGuidanceTests
    {
        private static MissionSnapshot Mission(bool first, bool second, bool completed = false)
            => new MissionSnapshot(new ObjectiveSnapshot(new ObjectiveId(1), first, first ? 1 : 0),
                new ObjectiveSnapshot(new ObjectiveId(2), second, second ? 1 : 0), 1, completed);

        [TestCase(false)] [TestCase(true)]
        public void N1ShowsAllAlternativesOnlyWhenAssembledAndBeforeA(bool secondAlreadyActive)
        {
            var rules = DeviceTestData.Rules(); var texts = NextStepTexts.ForLevel(GuidanceLevel.N1);
            var phase = Mission(false, secondAlreadyActive);
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N1, texts, phase, device: rules.Snapshot), Does.StartWith("Recoge A ·"));
            DeviceTestData.Collect(rules, 1001);
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N1, texts, phase, device: rules.Snapshot), Does.StartWith("Recoge B ·"));
            DeviceTestData.Collect(rules, 1002);
            string hint = NextStepRules.Evaluate(GuidanceLevel.N1, texts, phase, device: rules.Snapshot);
            Assert.That(hint, Does.Contain("Activa A").And.Contain("caja").And.Contain("suspende")
                .And.Contain("empuja al Centinela al foso").And.Contain("oeste"));
            Assert.That(hint.Length, Is.LessThanOrEqualTo(100));
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N1, texts, Mission(true, secondAlreadyActive), device: rules.Snapshot),
                Is.EqualTo(secondAlreadyActive ? texts.Exit : texts.Second));
        }

        [Test]
        public void N2ShowsBothPiecesAndResetOnlyAfterCoreDuringClosedGatePhase()
        {
            var rules = DeviceTestData.Rules(LevelId.N2); var texts = NextStepTexts.ForLevel(GuidanceLevel.N2);
            var closed = new MagnetismState(0, 0, 3, 0);
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N2, texts, Mission(true, false), closed, device: rules.Snapshot),
                Is.EqualTo("Recoge Núcleo magnético (E)"));
            DeviceTestData.Collect(rules, 2001);
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N2, texts, Mission(false, false), closed, device: rules.Snapshot),
                Is.EqualTo(texts.First));
            string hint = NextStepRules.Evaluate(GuidanceLevel.N2, texts, Mission(true, false), closed, device: rules.Snapshot);
            Assert.That(hint, Does.Contain("Suspende").And.Contain("carga − la misma pieza").And.Contain("inferior")
                .And.Contain("apoyo lateral").And.Contain("Backspace").And.Contain("restablece"));
            Assert.That(hint.Length, Is.LessThanOrEqualTo(100));
            var open = new MagnetismState(0, 0, 3, 4);
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N2, texts, Mission(true, false), open, device: rules.Snapshot), Is.EqualTo(texts.Second));
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N2, texts, Mission(true, false), device: rules.Snapshot), Is.EqualTo(texts.SecondWithoutMechanism));
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N2, texts, Mission(true, true), closed, device: rules.Snapshot), Is.EqualTo(texts.Exit));
            Assert.That(NextStepRules.Evaluate(GuidanceLevel.N2, texts, Mission(true, true, true), closed, device: rules.Snapshot), Is.Empty);
        }

        [TestCase(GuidanceLevel.N1, LevelId.N1, AbilityKind.Push)]
        [TestCase(GuidanceLevel.N1, LevelId.N1, AbilityKind.Gravity)]
        [TestCase(GuidanceLevel.N2, LevelId.N2, AbilityKind.Gravity)]
        [TestCase(GuidanceLevel.N2, LevelId.N2, AbilityKind.Magnetism)]
        public void OptionalMissingGrantCannotAdvertiseItsEncounter(GuidanceLevel level, LevelId deviceLevel, AbilityKind missing)
        {
            var other = missing == AbilityKind.Gravity
                ? (level == GuidanceLevel.N1 ? AbilityKind.Push : AbilityKind.Magnetism) : AbilityKind.Gravity;
            var catalog = new DeviceAssemblyCatalog(new[] { new DeviceLevelDefinition(deviceLevel) }, new[] {
                new DevicePieceDefinition(1, "Permiso pendiente", deviceLevel, false, new[] { missing }),
                new DevicePieceDefinition(2, "Permiso presente", deviceLevel, false, new[] { other }) });
            var device = new DeviceAssemblySnapshot(catalog, deviceLevel, 10, true, new[] { 2UL });
            var texts = NextStepTexts.ForLevel(level); var mission = Mission(level == GuidanceLevel.N2, false);
            var closed = new MagnetismState(0, 0, 3, 0);
            Assert.That(NextStepRules.Evaluate(level, texts, mission, closed, device: device),
                Is.EqualTo(level == GuidanceLevel.N1 ? texts.First : texts.OpenMechanism));
        }

        [TestCase(GuidanceLevel.N1, LevelId.N1)] [TestCase(GuidanceLevel.N2, LevelId.N2)]
        public void OldSerializedTextsGetFallbackAndCustomHintsArePreserved(GuidanceLevel level, LevelId deviceLevel)
        {
            var rules = DeviceTestData.Rules(deviceLevel);
            if (deviceLevel == LevelId.N1) { DeviceTestData.Collect(rules, 1001); DeviceTestData.Collect(rules, 1002); }
            else DeviceTestData.Collect(rules, 2001);
            var texts = NextStepTexts.ForLevel(level); texts.EncounterHint = null;
            var mission = Mission(level == GuidanceLevel.N2, false); var closed = new MagnetismState(0, 0, 3, 0);
            Assert.That(NextStepRules.Evaluate(level, texts, mission, closed, device: rules.Snapshot),
                Does.Contain(NextStepTexts.ForLevel(level).EncounterHint));
            texts.EncounterHint = "Pista propia";
            Assert.That(NextStepRules.Evaluate(level, texts, mission, closed, device: rules.Snapshot), Does.Contain("Pista propia"));
            Assert.That(NextStepRules.Evaluate(level, texts, mission, closed), Does.Not.Contain("Pista propia"));
        }
    }
}
