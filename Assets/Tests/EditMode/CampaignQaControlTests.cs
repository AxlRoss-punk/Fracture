using Fracture.Contracts;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignQaControlTests
    {
        [TestCase("menu"), TestCase("new"), TestCase("continue"), TestCase("join"), TestCase("quit"), TestCase("mutate"), TestCase("sample"), TestCase("retry")]
        public void ACommandIsConsumedOnce(string expected)
        {
            var control = new CampaignQaControl();
            Assert.That(control.TryTake("1 " + expected, out var actual), Is.True);
            Assert.That(actual, Is.EqualTo(expected));
            Assert.That(control.TryTake("1 " + expected, out _), Is.False);
            Assert.That(control.TryTake("2 sample", out _), Is.True);
            Assert.That(control.TryTake("1 quit", out _), Is.False);
            Assert.That(control.LastId, Is.EqualTo(2));
        }

        [TestCase(null), TestCase(""), TestCase("1"), TestCase("0 quit"), TestCase("-1 quit"), TestCase("1 QUIT")]
        [TestCase("1 delete"), TestCase("1 quit extra"), TestCase("2147483648 quit"), TestCase("1.0 quit")]
        public void PartialOrUnknownCommandCannotConsumeAnId(string text)
        {
            var control = new CampaignQaControl();
            Assert.That(control.TryTake(text, out _), Is.False);
            Assert.That(control.LastId, Is.Zero);
        }

        [Test]
        public void RetryReleasesBeforeHoldingAndNeverRepeatsAcrossSceneChange()
        {
            var control = new CampaignQaControl();
            var step = new SimulationStep(10, .02f, 10);
            Assert.That(control.RetryHeld(step), Is.False);
            control.BeginRetry(4);
            Assert.That(control.RetryHeld(step), Is.False);
            Assert.That(control.RetryHeld(new SimulationStep(11, .02f, 10.49)), Is.False);
            Assert.That(control.RetryHeld(new SimulationStep(12, .02f, 10.5)), Is.True);
            // Repetir el muestreo no adelanta el reloj; el umbral viene de datos, no del frame rate.
            Assert.That(control.RetryHeld(new SimulationStep(12, .02f, 10.5)), Is.True);
            Assert.That(control.RetryHeld(new SimulationStep(13, .02f, 14.6)), Is.True);
            control.EndRetry();
            Assert.That(control.RetryHeld(new SimulationStep(14, .02f, 14.7)), Is.False);
            control.BeginRetry(1);
            Assert.That(control.RetryHeld(new SimulationStep(15, .02f, 20)), Is.False);
            Assert.That(control.RetryHeld(new SimulationStep(16, .02f, 20.5)), Is.True);
            Assert.That(control.RetryHeld(new SimulationStep(17, .02f, 23.5)), Is.False);
            Assert.That(control.RetryHeld(new SimulationStep(18, .02f, 30)), Is.False);
        }

        [TestCase(0d), TestCase(-1d), TestCase(double.NaN), TestCase(double.PositiveInfinity)]
        public void RetryRejectsInvalidHold(double seconds)
            => Assert.Throws<System.ArgumentOutOfRangeException>(() => new CampaignQaControl().BeginRetry(seconds));

        [Test]
        public void PhaseActionRequiresRealTransitionAndFiresOnce()
        {
            var control = new CampaignQaControl();
            Assert.That(control.TakeQuitAt(null, "Loading", true), Is.False);
            Assert.That(control.TakeQuitAt("Loading", "Loading", false), Is.False);
            Assert.That(control.TakeQuitAt("Loading", "Playing", true), Is.False);
            control.SceneStarted();
            Assert.That(control.TakeQuitAt("Loading", "Loading", true), Is.True);
            Assert.That(control.TakeQuitAt("Loading", "Loading", true), Is.False);
        }

        [Test]
        public void LoadingSnapshotBeforeSceneCallbackWaitsForRealStart()
        {
            var control = new CampaignQaControl();
            Assert.That(control.TakeQuitAt("Loading", "Loading", true), Is.False);
            control.SceneStarted();
            Assert.That(control.TakeQuitAt("Loading", "Loading", true), Is.True);
        }

        [Test]
        public void SceneCallbackBeforeSnapshotCannotUseStaleCountdown()
        {
            var control = new CampaignQaControl();
            control.SceneStarted();
            Assert.That(control.TakeQuitAt("VictoryCountdown", "VictoryCountdown", true), Is.False);
            Assert.That(control.TakeQuitAt("Loading", "VictoryCountdown", true), Is.True);
            Assert.That(control.TakeQuitAt("Loading", "Loading", true), Is.False);
        }

        [Test]
        public void DoneClosesLoadingWindowEvenIfSnapshotIsStillLoading()
        {
            var control = new CampaignQaControl();
            control.SceneStarted(); control.SceneDone();
            Assert.That(control.LoadingActive, Is.False);
            Assert.That(control.TakeQuitAt("Loading", "Loading", true), Is.False);
            Assert.That(control.TakeQuitAt("VictoryCountdown", "VictoryCountdown", true), Is.False);
        }

        [TestCase("Loading"), TestCase("VictoryCountdown"), TestCase("Playing"), TestCase("")]
        public void RealLoadingCallbackDoesNotWaitForPublishedPhase(string published)
        {
            var control = new CampaignQaControl();
            control.SceneStarted();
            Assert.That(control.TakeWindowAt("Loading", published, true, true, 12000), Is.True);
            Assert.That(control.TakeWindowAt("Loading", published, true, true, 12000), Is.False);
            Assert.That(control.TakeQuitAt("Loading", published, true), Is.True);
        }

        [Test]
        public void WindowRequiresSoloExplicitDurationAndTransition()
        {
            var control = new CampaignQaControl();
            control.SceneStarted(false); // Carga inicial, no transición de campaña.
            Assert.That(control.TakeWindowAt("Loading", "Loading", false, true, 12000), Is.False);
            control.SceneDone();
            Assert.That(control.TakeWindowAt("Loading", "Loading", true, true, 12000), Is.False);
            Assert.That(control.TakeWindowAt("VictoryCountdown", "VictoryCountdown", true, false, 12000), Is.False);
            Assert.That(control.TakeWindowAt("VictoryCountdown", "VictoryCountdown", true, true, 0), Is.False);
            Assert.That(control.TakeWindowAt("VictoryCountdown", "VictoryCountdown", true, true, 12000), Is.True);
        }

        [Test]
        public void StaleCountdownAfterLoadingCannotOpenWindowAndResetRearmsIt()
        {
            var control = new CampaignQaControl();
            control.SceneStarted(); control.SceneDone();
            Assert.That(control.TakeWindowAt("VictoryCountdown", "VictoryCountdown", true, true, 12000), Is.False);
            Assert.That(control.TakeWindowAt("Loading", "Loading", true, true, 12000), Is.False);
            control.ResetTransition();
            Assert.That(control.TakeWindowAt("VictoryCountdown", "VictoryCountdown", true, true, 12000), Is.True);
            Assert.That(control.TakeQuitAt("VictoryCountdown", "VictoryCountdown", true), Is.True);
            control.ResetTransition();
            control.SceneStarted();
            Assert.That(control.TakeQuitAt("Loading", "VictoryCountdown", true), Is.True);
        }
    }
}
