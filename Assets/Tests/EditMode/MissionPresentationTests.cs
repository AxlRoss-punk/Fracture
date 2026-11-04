using Fracture.Contracts;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class MissionPresentationTests
    {
        [TestCase(false, false, "Estabilizadores 0/2")]
        [TestCase(true, false, "Estabilizadores 1/2")]
        [TestCase(false, true, "Estabilizadores 1/2")]
        [TestCase(true, true, "Estabilizadores 2/2 — Llega a la salida")]
        public void ObjectiveTextReflectsSnapshot(bool first, bool second, string expected)
        {
            var snapshot = new MissionSnapshot(new ObjectiveSnapshot(new ObjectiveId(1), first, first ? 1 : 0),
                new ObjectiveSnapshot(new ObjectiveId(2), second, second ? 1 : 0), 0);
            Assert.That(HudPresentation.Objective(snapshot), Is.EqualTo(expected));
        }

        [TestCase(0f, false, "Mantén E — Oeste — 0%")]
        [TestCase(0.5f, false, "Mantén E — Oeste — 50%")]
        [TestCase(1f, true, "Activado")]
        public void PromptShowsNameProgressOrActivated(float progress, bool activated, string expected)
            => Assert.That(HudPresentation.Interaction("Oeste", new ObjectiveSnapshot(new ObjectiveId(1), activated, progress)),
                Is.EqualTo(expected));

        [Test]
        public void NoFocusClearsPrompt() => Assert.That(HudPresentation.Interaction(null, default), Is.Empty);
    }
}
