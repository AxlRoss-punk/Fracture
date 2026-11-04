using System;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class RetryHoldTests
    {
        [Test]
        public void RetryFrameIsOptionalAndIndependentOfInteractionAndAbility()
        {
            Assert.That(new PlayerInputFrame(default, 0, 0, false, false, 0).RetryHeld, Is.False);
            var frame = new PlayerInputFrame(default, 0, 0, false, false, 0, retryHeld: true);
            Assert.That(frame.RetryHeld, Is.True);
            Assert.That(frame.InteractHeld, Is.False);
            Assert.That(frame.AbilityPressed, Is.False);
        }

        [TestCase(0.5f, RetryAction.None), TestCase(1.49f, RetryAction.None)]
        [TestCase(1.5f, RetryAction.Checkpoint), TestCase(3.99f, RetryAction.Checkpoint)]
        public void ReleaseConfirmsCheckpointOnlyBetweenThresholds(float seconds, RetryAction expected)
        {
            var hold = new RetryHold(1.5f, 4f);
            Assert.That(hold.Advance(true, new SimulationStep(0, seconds, 0)), Is.EqualTo(RetryAction.None));
            Assert.That(hold.Snapshot.HeldSeconds, Is.EqualTo(seconds));
            Assert.That(hold.Advance(false, new SimulationStep(1, 0.02f, seconds)), Is.EqualTo(expected));
            Assert.That(hold.Advance(false, new SimulationStep(2, 0.02f, seconds + 0.02)), Is.EqualTo(RetryAction.None));
        }

        [Test]
        public void FourSecondsRestartsOnceAndReleaseNeverAlsoReturnsToCheckpoint()
        {
            var hold = new RetryHold(1.5f, 4f);
            int restarts = 0, checkpoints = 0;
            for (ulong tick = 0; tick < 250; ++tick)
            {
                RetryAction action = hold.Advance(true, new SimulationStep(tick, 0.02f, tick * 0.02));
                if (action == RetryAction.RestartMission) { ++restarts; Assert.That(tick, Is.EqualTo(199UL)); }
                if (action == RetryAction.Checkpoint) ++checkpoints;
            }
            Assert.That(hold.Snapshot.Consumed, Is.True);
            Assert.That(hold.Advance(false, new SimulationStep(250, 0.02f, 5)), Is.EqualTo(RetryAction.None));
            Assert.That(restarts, Is.EqualTo(1));
            Assert.That(checkpoints, Is.Zero);
            Assert.That(hold.Advance(true, new SimulationStep(251, 1.5f, 5.02)), Is.EqualTo(RetryAction.None));
            Assert.That(hold.Advance(false, new SimulationStep(252, 0.02f, 6.52)), Is.EqualTo(RetryAction.Checkpoint));
        }

        [Test]
        public void DuplicateAndOlderStepsDoNotAccumulateHold()
        {
            var hold = new RetryHold(1.5f, 4f);
            var step = new SimulationStep(5, 1f, 5);
            hold.Advance(true, step);
            hold.Advance(true, step);
            hold.Advance(true, new SimulationStep(4, 1f, 4));
            Assert.That(hold.Snapshot.HeldSeconds, Is.EqualTo(1));
        }

        [TestCase(false), TestCase(true)]
        public void VictoryNeedsNewPressAndRestartsWithoutHold(bool alreadyHeld)
        {
            var hold = new RetryHold(1.5f, 4f);
            hold.Advance(alreadyHeld, new SimulationStep(0, 0.02f, 0));
            Assert.That(hold.Advance(true, new SimulationStep(1, 0.02f, 0.02), true),
                Is.EqualTo(alreadyHeld ? RetryAction.None : RetryAction.RestartMission));
            Assert.That(hold.Advance(true, new SimulationStep(2, 4f, 0.04), true), Is.EqualTo(RetryAction.None));
            hold.Advance(false, new SimulationStep(3, 0.02f, 4.04), true);
            Assert.That(hold.Advance(true, new SimulationStep(4, 0.02f, 4.06), true), Is.EqualTo(RetryAction.RestartMission));
        }

        [TestCase(0f, 4f), TestCase(-1f, 4f), TestCase(float.NaN, 4f)]
        [TestCase(1.5f, 1.5f), TestCase(1.5f, 1f), TestCase(1.5f, float.PositiveInfinity)]
        public void InvalidThresholdsAreRejected(float checkpoint, float restart)
            => Assert.Throws<ArgumentException>(() => new RetryHold(checkpoint, restart));
    }
}
