using System;
using Fracture.Contracts;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignStoryTests
    {
        [TestCase(LevelId.N1), TestCase(LevelId.N2), TestCase(LevelId.N3)]
        public void EachCommittedLevelHasABriefIntro(LevelId level)
        {
            string intro = CampaignStory.Intro(level);
            Assert.That(intro, Does.Contain("NEXUS"));
            Assert.That(intro, Does.Contain("fracturas"));
            AssertBrief(intro);
        }

        [Test]
        public void FirstIntroExplainsTheIncidentAndEndingClosesIt()
        {
            Assert.That(CampaignStory.Intro(LevelId.N1), Does.Contain("experimento fallido"));
            Assert.That(CampaignStory.Intro(LevelId.N1), Does.Contain("fracturas dimensionales"));
            Assert.That(CampaignStory.Intro(LevelId.N1), Does.Contain("hostiles"));
            Assert.That(CampaignStory.Ending, Does.Contain("NEXUS ha quedado fuera de servicio"));
            Assert.That(CampaignStory.Ending, Does.Contain("fracturas se han estabilizado"));
            AssertBrief(CampaignStory.Ending);
        }

        [TestCase(LevelId.N2, "sector magnético")]
        [TestCase(LevelId.N3, "núcleo")]
        public void TransitionsNameTheDestinationAndThreat(LevelId target, string destination)
        {
            string transition = CampaignStory.Transition(target);
            Assert.That(transition, Does.Contain(destination));
            Assert.That(transition, Does.Contain("NEXUS"));
            AssertBrief(transition);
        }

        [TestCase(LevelId.None), TestCase(LevelId.N4), TestCase(LevelId.N5)]
        [TestCase((LevelId)(-1)), TestCase((LevelId)99)]
        public void LevelsWithoutStoryHaveNoIntroOrTransition(LevelId level)
        {
            Assert.That(CampaignStory.Intro(level), Is.Empty);
            Assert.That(CampaignStory.Transition(level), Is.Empty);
        }

        [Test]
        public void FirstLevelHasNoIncomingTransition()
            => Assert.That(CampaignStory.Transition(LevelId.N1), Is.Empty);

        [TestCase(LevelId.N2, true), TestCase(LevelId.N2, false)]
        [TestCase(LevelId.N3, true), TestCase(LevelId.N3, false)]
        public void CountdownKeepsExistingNoticeAndAppendsTheTargetStory(LevelId target, bool canRestart)
        {
            LevelId current = target == LevelId.N2 ? LevelId.N1 : LevelId.N2;
            CampaignSnapshot snapshot = Snapshot(CampaignState.VictoryCountdown, current, target, canRestart);
            string expectedNotice = current + " completado — Destino en 3…"
                + (canRestart ? " — R: repetir " + current : string.Empty) + " — F10: menú";
            Assert.That(CampaignPresentation.Format(snapshot, 12.2d),
                Is.EqualTo(expectedNotice + "\n" + CampaignStory.Transition(target)));
            Assert.That(CampaignPresentation.Format(snapshot, 100d), Does.Contain("en 0…"));
        }

        [TestCase(LevelId.None), TestCase(LevelId.N1), TestCase(LevelId.N4), TestCase(LevelId.N5)]
        [TestCase((LevelId)99)]
        public void CountdownWithoutStoryDoesNotAddAnEmptyLine(LevelId target)
        {
            Assert.That(CampaignPresentation.Format(Snapshot(CampaignState.VictoryCountdown, LevelId.N1, target), 12.2d),
                Is.EqualTo("N1 completado — Destino en 3… — R: repetir N1 — F10: menú"));
        }

        [TestCase(true), TestCase(false)]
        public void FinalPrependsEndingAndKeepsCompletionAndActions(bool canRestart)
        {
            Assert.That(CampaignPresentation.Format(Snapshot(CampaignState.Final, LevelId.N3, LevelId.None, canRestart), 0d),
                Is.EqualTo(CampaignStory.Ending + "\nCampaña completada"
                    + (canRestart ? " — R: repetir N3" : string.Empty) + " — F10: menú"));
        }

        [Test]
        public void OtherStatesAndInvalidSnapshotsKeepTheirOriginalText()
        {
            Assert.That(CampaignPresentation.Format(default, 0d), Is.Empty);
            Assert.That(CampaignPresentation.Format(Snapshot(CampaignState.Playing, LevelId.N1, LevelId.N2), 0d), Is.Empty);
            Assert.That(CampaignPresentation.Format(Snapshot(CampaignState.Loading, LevelId.N1, LevelId.N2), 0d),
                Is.EqualTo("Cargando N2…"));
            Assert.That(CampaignPresentation.Format(Snapshot(CampaignState.Unavailable, LevelId.N1, LevelId.N2), 0d),
                Is.EqualTo("N1 completado — Destino no disponible — R: repetir N1 — F10: menú"));
        }

        private static CampaignSnapshot Snapshot(CampaignState state, LevelId current, LevelId target, bool canRestart = true)
            => new CampaignSnapshot(state, new CampaignLevel(current, "Origen", "Assets/Origen.unity", false, true),
                new CampaignLevel(target, "Destino", "Assets/Destino.unity", false, true),
                Guid.NewGuid(), 1, 1, 15d, canRestart, "Destino no disponible");

        private static void AssertBrief(string text)
        {
            Assert.That(text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length, Is.LessThanOrEqualTo(26));
            Assert.That(text.Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries).Length, Is.LessThanOrEqualTo(2));
            Assert.That(text, Does.Not.Contain("\n"), "Cada texto ocupa una línea narrativa propia.");
        }
    }
}
