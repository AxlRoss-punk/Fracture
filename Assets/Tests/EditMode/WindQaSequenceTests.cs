using Fracture.Contracts;
using Fracture.QA;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class WindQaSequenceTests
    {
        private static SimulationStep Step(ulong tick) => new SimulationStep(tick, .02f, tick * .02);
        [Test]
        public void ExactTickAndRepeatedPollProduceOneStableShotWithAbsoluteAim()
        {
            var s = new WindQaSequence(); s.Arm("shot", AbilityKind.Wind, 100, 10, 23, 7);
            Assert.That(s.Sample(Step(99)).AbilityPressed, Is.False);
            var first = s.Sample(Step(100));
            Assert.That(first.AbilityPressed, Is.True); Assert.That(first.Yaw, Is.EqualTo(23)); Assert.That(first.Pitch, Is.EqualTo(7));
            Assert.That(s.Sample(Step(100)), Is.EqualTo(first));
            Assert.That(s.Sample(Step(101)).AbilityPressed, Is.False);
            Assert.That(s.Fired, Is.True); Assert.That(s.Missed, Is.False);
        }
        [Test]
        public void LateFirstSampleDoesNotInventTheScheduledEdge()
        {
            var s = new WindQaSequence(); s.Arm("shot", AbilityKind.Wind, 100, 10, 0, 0);
            Assert.That(s.Sample(Step(101)).AbilityPressed, Is.False);
            Assert.That(s.Missed, Is.True); Assert.That(s.Fired, Is.False);
        }
        [TestCase("retry")][TestCase("reset")][TestCase("capture")][TestCase("move")]
        public void SecondaryActionNeverFiresWind(string action)
        {
            var s = new WindQaSequence(); s.Arm(action, AbilityKind.Magnetism, 100, 10, 0, 0);
            var f = s.Sample(Step(100));
            Assert.That(f.AbilityPressed, Is.False);
            Assert.That(f.RetryHeld, Is.EqualTo(action == "retry"));
            Assert.That(f.MagnetismResetPressed, Is.EqualTo(action == "reset"));
            Assert.That(s.Sample(Step(101)).MagnetismResetPressed, Is.False);
        }
        [Test]
        public void RearmingCreatesFreshIdentityAndHeldButtonEndsWithWindow()
        {
            var s = new WindQaSequence(); s.Arm("shot", AbilityKind.Wind, 100, 10, 0, 0, true);
            var a = s.Sample(Step(100)); Assert.That(s.AbilityHeld, Is.True);
            s.Sample(Step(110)); Assert.That(s.AbilityHeld, Is.False);
            s.Arm("shot", AbilityKind.Wind, 120, 10, 0, 0);
            Assert.That(s.Sample(Step(120)).AbilitySequence, Is.GreaterThan(a.AbilitySequence));
        }
        [TestCase(true, true, true, true, false, true)]
        [TestCase(true, true, false, true, true, false)]
        [TestCase(true, true, true, false, true, false)]
        [TestCase(true, false, true, true, true, false)]
        [TestCase(false, true, false, false, true, true)]
        [TestCase(false, true, true, true, false, false)]
        public void RetirementNeverFallsBackFromNetworkToOffline(bool network, bool scene, bool avatar, bool mission, bool offline, bool expected)
            => Assert.That(EquivalenceCaptureGuard.CanCapture(network, scene, avatar, mission, offline), Is.EqualTo(expected));
    }
}
