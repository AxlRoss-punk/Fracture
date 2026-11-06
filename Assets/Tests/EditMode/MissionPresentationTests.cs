using System.Reflection;
using Fracture.Contracts;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class MissionPresentationTests
    {
        [TestCase(false, false, false, "Estabilizadores 0/2")]
        [TestCase(true, false, false, "Estabilizadores 1/2")]
        [TestCase(false, true, false, "Estabilizadores 1/2")]
        [TestCase(true, true, false, "Estabilizadores 2/2 — Llega a la salida")]
        [TestCase(true, true, true, "Misión completada")]
        public void ObjectiveTextReflectsSnapshot(bool first, bool second, bool completed, string expected)
        {
            var snapshot = new MissionSnapshot(new ObjectiveSnapshot(new ObjectiveId(1), first, first ? 1 : 0),
                new ObjectiveSnapshot(new ObjectiveId(2), second, second ? 1 : 0), 0, completed);
            Assert.That(HudPresentation.Objective(snapshot), Is.EqualTo(expected));
        }

        [Test]
        public void ObjectiveViewRefreshesOnVictoryAndMissionRestart()
        {
            var root = new GameObject("Objective", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            try
            {
                var view = root.AddComponent<ObjectiveView>();
                var text = root.GetComponent<TMPro.TextMeshProUGUI>();
                typeof(ObjectiveView).GetField("_text", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(view, text);
                var first = new ObjectiveSnapshot(new ObjectiveId(1), true, 1);
                var second = new ObjectiveSnapshot(new ObjectiveId(2), true, 1);

                view.Show(new MissionSnapshot(first, second, 1));
                Assert.That(text.text, Is.EqualTo("Estabilizadores 2/2 — Llega a la salida"));
                view.Show(new MissionSnapshot(first, second, 2, true));
                Assert.That(text.text, Is.EqualTo("Misión completada"));
                view.Show(default);
                Assert.That(text.text, Is.EqualTo("Estabilizadores 0/2"));
                view.Clear();
                Assert.That(text.text, Is.Empty);
            }
            finally { Object.DestroyImmediate(root); }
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
