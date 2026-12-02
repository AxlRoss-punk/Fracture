using System;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class DeviceViewMotionTests
    {
        private static void Near(Vector3 actual, Vector3 expected, float tolerance = .00001f)
        {
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(tolerance));
            Assert.That(actual.y, Is.EqualTo(expected.y).Within(tolerance));
            Assert.That(actual.z, Is.EqualTo(expected.z).Within(tolerance));
        }
        [Test]
        public void DefaultParametersAreValidAndIdleBreathIsSmallAndPeriodic()
        {
            var data = new DeviceViewSettings(); var motion = new DeviceViewMotion();
            Assert.That(data.IsValid, Is.True);
            var peak = motion.Step(Vector3.zero, false, .25f / data.BreathFrequency, data);
            Near(peak.Position, data.BreathPosition); Near(peak.Rotation, data.BreathRotation);
            var cycle = motion.Step(Vector3.zero, false, .75f / data.BreathFrequency, data);
            Near(cycle.Position, Vector3.zero); Near(cycle.Rotation, Vector3.zero);
        }
        [TestCase(4.5f)] [TestCase(7f)] [TestCase(-7f)]
        public void WalkingAndRunningStayInsideTheirDataEnvelope(float speed)
        {
            var data = new DeviceViewSettings(); var motion = new DeviceViewMotion();
            var limit = Math.Abs(speed) > data.WalkSpeed ? data.RunPosition : data.WalkPosition;
            float maxY = 0f;
            for (int i = 0; i < 300; ++i)
            {
                var pose = motion.Step(new Vector3(0f, 0f, speed), false, 1f / 60f, data);
                maxY = Math.Max(maxY, Math.Abs(pose.Position.y));
                Assert.That(Math.Abs(pose.Position.x), Is.LessThanOrEqualTo(limit.x + data.BreathPosition.x));
                Assert.That(Math.Abs(pose.Position.y), Is.LessThanOrEqualTo(limit.y + data.BreathPosition.y));
                Assert.That(Math.Abs(pose.Position.z), Is.LessThanOrEqualTo(limit.z));
            }
            Assert.That(maxY, Is.GreaterThan(limit.y * .9f));
        }
        [Test]
        public void RunHasLargerAndFasterSwayThanWalk()
        {
            var data = new DeviceViewSettings();
            Assert.That(data.RunFrequency, Is.GreaterThan(data.WalkFrequency));
            float walk = Peak(data.WalkSpeed, data), run = Peak(data.RunSpeed, data);
            Assert.That(run, Is.GreaterThan(walk * 1.4f));
        }
        private static float Peak(float speed, DeviceViewSettings data)
        {
            var motion = new DeviceViewMotion(); float peak = 0f;
            for (int i = 0; i < 600; ++i)
                peak = Math.Max(peak, Math.Abs(motion.Step(Vector3.forward * speed, false, 1f / 120f, data).Position.y));
            return peak;
        }
        [Test]
        public void VerticalMotionDoesNotCreateFootsteps()
        {
            var data = new DeviceViewSettings(); var idle = new DeviceViewMotion(); var fall = new DeviceViewMotion();
            for (int i = 0; i < 100; ++i)
                Near(fall.Step(Vector3.up * -20f, false, .02f, data).Position,
                    idle.Step(Vector3.zero, false, .02f, data).Position);
        }
        [Test]
        public void StoppingDecaysMovementIntoBreathing()
        {
            var data = new DeviceViewSettings(); var motion = new DeviceViewMotion();
            for (int i = 0; i < 60; ++i) motion.Step(Vector3.forward * data.RunSpeed, false, .02f, data);
            for (int i = 0; i < 100; ++i) motion.Step(Vector3.zero, false, .02f, data);
            var pose = motion.Step(Vector3.zero, false, .02f, data);
            Assert.That(Math.Abs(pose.Position.y), Is.LessThanOrEqualTo(data.BreathPosition.y + .000001f));
            Assert.That(Math.Abs(pose.Position.z), Is.LessThan(.000001f));
        }
        [Test]
        public void ConfirmedPulseReturnsExactlyAndDoesNotAccumulateUnderRapidConfirmations()
        {
            var data = new DeviceViewSettings { BreathPosition = Vector3.zero, BreathRotation = Vector3.zero };
            var motion = new DeviceViewMotion();
            for (int i = 0; i < 20; ++i) motion.Confirm();
            Near(motion.Step(Vector3.zero, false, 0f, data).Position, data.PulsePosition);
            motion.Step(Vector3.zero, false, data.PulseSeconds, data);
            Near(motion.Step(Vector3.zero, false, 0f, data).Position, Vector3.zero);
            motion.Confirm(); Near(motion.Step(Vector3.zero, false, 0f, data).Rotation, data.PulseRotation);
        }
        [Test]
        public void DownedOverridesBreathingStepsAndPulseThenRaisesWithoutMovingTheBaseline()
        {
            var data = new DeviceViewSettings(); var motion = new DeviceViewMotion(); motion.Confirm();
            var lowered = motion.Step(Vector3.forward * data.RunSpeed, true, data.LowerSeconds, data);
            Near(lowered.Position, data.DownedPosition); Near(lowered.Rotation, data.DownedRotation);
            Near(motion.Step(Vector3.zero, true, 1f, data).Position, data.DownedPosition);
            var raising = motion.Step(Vector3.zero, false, data.LowerSeconds * .5f, data);
            Assert.That(raising.Position.y, Is.GreaterThan(data.DownedPosition.y).And.LessThan(-.05f));
            var raised = motion.Step(Vector3.zero, false, data.LowerSeconds, data);
            Assert.That(Math.Abs(raised.Position.y), Is.LessThanOrEqualTo(data.BreathPosition.y));
            Near(new Vector3(raised.Position.x, 0f, raised.Position.z), new Vector3(raised.Position.x, 0f, 0f));
        }
        [Test]
        public void ResetClearsPulseAndMotionAndFramePartitionPreservesIdlePhase()
        {
            var data = new DeviceViewSettings(); var a = new DeviceViewMotion(); var b = new DeviceViewMotion();
            for (int i = 0; i < 60; ++i) a.Step(Vector3.zero, false, 1f / 60f, data);
            Near(a.Step(Vector3.zero, false, 0, data).Position, b.Step(Vector3.zero, false, 1f, data).Position);
            a.Confirm(); a.Step(Vector3.forward * 7, true, .1f, data); a.Reset();
            var reset = a.Step(Vector3.zero, false, 0f, data);
            Near(reset.Position, Vector3.zero); Near(reset.Rotation, Vector3.zero);
        }
        [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)] [TestCase(-.01f)]
        public void InvalidDeltaDoesNotContaminateTheNextFrame(float delta)
        {
            var motion = new DeviceViewMotion(); var data = new DeviceViewSettings();
            Near(motion.Step(Vector3.forward * 7, false, delta, data).Position, Vector3.zero);
            Near(motion.Step(Vector3.zero, false, .1f, data).Position,
                new DeviceViewMotion().Step(Vector3.zero, false, .1f, data).Position);
        }
        [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)]
        public void InvalidVelocityFallsBackToIdle(float value)
        {
            var data = new DeviceViewSettings();
            Near(new DeviceViewMotion().Step(new Vector3(value, 0, 0), false, .1f, data).Position,
                new DeviceViewMotion().Step(Vector3.zero, false, .1f, data).Position);
        }
        [Test]
        public void InvalidSettingsAreRejectedAndSnapFinishesAtTheOriginalScale()
        {
            var invalid = new DeviceViewSettings { RunSpeed = 4.5f };
            Assert.That(invalid.IsValid, Is.False);
            Near(new DeviceViewMotion().Step(Vector3.forward, false, .1f, invalid).Position, Vector3.zero);
            Assert.That(DeviceViewMotion.SnapRemaining(0f, .2f), Is.EqualTo(1f));
            Assert.That(DeviceViewMotion.SnapRemaining(.1f, .2f), Is.InRange(0f, 1f));
            Assert.That(DeviceViewMotion.SnapRemaining(.2f, .2f), Is.Zero);
            Assert.That(DeviceViewMotion.SnapRemaining(100f, .2f), Is.Zero);
        }
    }
}
