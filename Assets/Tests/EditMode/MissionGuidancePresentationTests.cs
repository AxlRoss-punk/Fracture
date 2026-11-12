using Fracture.Contracts;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class MissionGuidancePresentationTests
    {
        private static MissionSnapshot Mission(bool first = false, bool second = false, bool completed = false)
            => new MissionSnapshot(new ObjectiveSnapshot(new ObjectiveId(1), first, first ? 1f : 0.5f),
                new ObjectiveSnapshot(new ObjectiveId(2), second, second ? 1f : 0f), 4, completed);

        [TestCase(0d, true), TestCase(6d, true), TestCase(10d, false), TestCase(120d, false)]
        public void LateJoinBriefingUsesOnlyRemainingInitialWindow(double elapsed, bool visible)
        {
            var briefing = new MissionBriefingPresentation();
            briefing.Begin(Mission(), 5000d, 10f, elapsed);
            Assert.That(briefing.IsVisible, Is.EqualTo(visible));
            if (visible)
            {
                briefing.Render(5000d + 10d - elapsed - 0.01d);
                Assert.That(briefing.IsVisible, Is.True);
                briefing.Render(5000d + 10d - elapsed);
                Assert.That(briefing.IsVisible, Is.False);
            }
            briefing.SetMission(Mission());
            briefing.Render(0d);
            Assert.That(briefing.IsVisible, Is.False, "Snapshots/reinicio del reloj no repiten el aviso.");
        }

        [Test]
        public void BriefingUsesElapsedSimulationTimeAndMissionChangesDoNotExtendIt()
        {
            var briefing = new MissionBriefingPresentation();
            briefing.Begin(Mission(), 40d, 10f);
            briefing.Render(40d);
            Assert.That(briefing.IsVisible, Is.True, "Un reloj detenido conserva el aviso.");
            briefing.SetMission(Mission(true));
            briefing.Render(49.99d);
            Assert.That(briefing.IsVisible, Is.True);
            briefing.Render(50d);
            Assert.That(briefing.IsVisible, Is.False);
            briefing.SetMission(Mission(true, true));
            briefing.Render(40d);
            Assert.That(briefing.IsVisible, Is.False, "Ni snapshots ni retrocesos del reloj resucitan el aviso.");
        }

        [TestCase(false), TestCase(true)]
        public void VictoryOrClearDismissBriefingUntilANewSession(bool victory)
        {
            var briefing = new MissionBriefingPresentation();
            briefing.Begin(Mission(), 12d, 10f);
            if (victory) briefing.SetMission(Mission(true, true, true));
            else briefing.Clear();
            briefing.SetMission(Mission());
            briefing.Render(13d);
            Assert.That(briefing.IsVisible, Is.False);
            briefing.Begin(Mission(), 0d, 10f);
            Assert.That(briefing.IsVisible, Is.True);
        }

        [TestCase(false, false, 10f)]
        [TestCase(true, true, 10f)]
        [TestCase(true, false, 0f)]
        [TestCase(true, false, -1f)]
        public void BriefingStaysHiddenWithoutMissionAfterVictoryOrWithoutDuration(bool hasMission, bool completed, float duration)
        {
            var briefing = new MissionBriefingPresentation();
            briefing.Begin(hasMission ? Mission(true, true, completed) : (MissionSnapshot?)null, 0d, duration);
            Assert.That(briefing.IsVisible, Is.False);
        }

        [Test]
        public void DefaultInstructionsExplainFreeOrderSentinelAndBothRetryActions()
        {
            Assert.That(MissionBriefingPresentation.DefaultText, Is.EqualTo("Misión: activa los 2 estabilizadores (en cualquier orden) y llega a la salida norte. El Centinela te derriba si te alcanza: evítalo o úsalo contra el entorno"));
            Assert.That(MissionGuidancePresentation.Controls(Mission(), MissionGuidancePresentation.DefaultControls),
                Is.EqualTo("WASD mover · Shift correr · Espacio saltar · 1 Empuje · 2 Gravedad · Clic usar · E mantener: activar · R 1,5 s checkpoint / 4 s reiniciar"));
        }

        [Test]
        public void ControlsUseConfiguredTextAndHideWithoutMissionOrAtVictory()
        {
            Assert.That(MissionGuidancePresentation.Controls(Mission(), "Controles configurados"), Is.EqualTo("Controles configurados"));
            Assert.That(MissionGuidancePresentation.Controls(null, "Controles"), Is.Empty);
            Assert.That(MissionGuidancePresentation.Controls(Mission(true, true, true), "Controles"), Is.Empty);
        }

        [TestCase(1UL, false, true, "Estabilizador Oeste — pendiente", false)]
        [TestCase(1UL, true, false, "Estabilizador Oeste — activado", true)]
        [TestCase(2UL, true, false, "Estabilizador Oeste — pendiente", false)]
        [TestCase(2UL, false, true, "Estabilizador Oeste — activado", true)]
        public void ObjectiveMatchesIdentityAndPreservesConfiguredColorAndAlpha(ulong id, bool first, bool second, string text, bool active)
        {
            Color pending = new Color(1f, 0.5f, 0f, 0.23f), activated = new Color(0f, 1f, 0f, 0.61f);
            ObjectiveMarkerState state = MissionGuidancePresentation.Marker(Mission(first, second), ObjectiveMarkerMode.Objective,
                new ObjectiveId(id), "Estabilizador Oeste", "pendiente", "activado", pending, activated);
            Assert.That(state.IsVisible, Is.True);
            Assert.That(state.Text, Is.EqualTo(text));
            Assert.That(state.Color, Is.EqualTo(active ? activated : pending));
        }

        [Test]
        public void ObjectiveIdentitySurvivesSnapshotOrderAndCustomPresentation()
        {
            MissionSnapshot original = Mission(false, true);
            var reordered = new MissionSnapshot(original.Second, original.First, 5);
            ObjectiveMarkerState state = MissionGuidancePresentation.Marker(reordered, ObjectiveMarkerMode.Objective,
                new ObjectiveId(2), "Este", "esperando", "listo", Color.magenta, Color.cyan);
            Assert.That(state.Text, Is.EqualTo("Este — listo"));
            Assert.That(state.Color, Is.EqualTo(Color.cyan));
        }

        [TestCase(false, false, "Salida — cerrada", false)]
        [TestCase(true, false, "Salida — cerrada", false)]
        [TestCase(false, true, "Salida — cerrada", false)]
        [TestCase(true, true, "Salida — abierta", true)]
        public void ExitOpensOnlyWithBothObjectives(bool first, bool second, string text, bool open)
        {
            Color closed = new Color(1f, 0f, 0f, 0.17f), opened = new Color(0f, 1f, 0f, 0.42f);
            ObjectiveMarkerState state = MissionGuidancePresentation.Marker(Mission(first, second), ObjectiveMarkerMode.Exit,
                default, "Salida", "cerrada", "abierta", closed, opened);
            Assert.That(state.IsVisible, Is.True);
            Assert.That(state.Text, Is.EqualTo(text));
            Assert.That(state.Color, Is.EqualTo(open ? opened : closed));
        }

        [TestCase(ObjectiveMarkerMode.Objective), TestCase(ObjectiveMarkerMode.Exit)]
        public void MarkersHideWithoutMissionAndAtVictory(ObjectiveMarkerMode mode)
        {
            foreach (MissionSnapshot? snapshot in new MissionSnapshot?[] { null, Mission(true, true, true) })
            {
                ObjectiveMarkerState state = MissionGuidancePresentation.Marker(snapshot, mode, new ObjectiveId(1),
                    "Destino", "pendiente", "activado", Color.red, Color.green);
                Assert.That(state.IsVisible, Is.False);
                Assert.That(state.Text, Is.Null.Or.Empty);
            }
        }

        [TestCase(0UL), TestCase(3UL)]
        public void InvalidOrUnknownObjectiveCannotInheritAnotherObjectiveState(ulong id)
        {
            ObjectiveMarkerState state = MissionGuidancePresentation.Marker(Mission(true, true), ObjectiveMarkerMode.Objective,
                new ObjectiveId(id), "Objetivo", "pendiente", "activado", Color.red, Color.green);
            Assert.That(state.IsVisible, Is.False);
        }
    }
}
