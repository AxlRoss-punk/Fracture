using Fracture.Contracts;
using Fracture.Missions;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class NexusGrateTests
    {
        [Test]
        public void InclusiveMassSupportVolumeAndSpeedSealOnlyAfterOneContinuousSecond()
        {
            var h = new NexusTestHarness();
            for (int i = 0; i < 4; ++i) h.Step(new[] { h.Grate(0) });
            Assert.That(h.State.WestSealed, Is.False);
            h.Step(new[] { h.Grate(0) });
            Assert.That(h.State.WestSealed, Is.True);
            Assert.That(h.State.WestProgress, Is.EqualTo(1));
            Assert.That(h.State.EastSealed, Is.False);
            h.Step(); // Es permanente aunque se retire la pieza.
            Assert.That(h.State.WestSealed, Is.True);
        }
        [TestCase("mass")] [TestCase("gap")] [TestCase("speed")] [TestCase("support")]
        [TestCase("x")] [TestCase("y")] [TestCase("z")] [TestCase("below")]
        [TestCase("identity")] [TestCase("generation")] [TestCase("missing")]
        public void LosingAnyConditionOrReplacingPieceRestartsTheFullHold(string condition)
        {
            var h = new NexusTestHarness();
            for (int i = 0; i < 4; ++i) h.Step(new[] { h.Grate(0) });
            var bad = h.Grate(0, mass: condition == "mass" ? 24.99f : 25,
                gap: condition == "gap" ? .1001f : .1f, speed: condition == "speed" ? .5001f : .5f,
                supported: condition != "support", id: condition == "identity" ? 2UL : 1UL,
                generation: condition == "generation" ? 2UL : 1UL,
                center: condition == "x" ? new Vector3(1.001f, 1, 0) : condition == "y" ? new Vector3(0, 2.501f, 0)
                    : condition == "z" ? new Vector3(0, 1, -1.001f) : condition == "below" ? new Vector3(0, -.001f, 0) : (Vector3?)null);
            h.Step(condition == "missing" ? null : new[] { bad });
            Assert.That(h.State.WestSealed, Is.False);
            for (int i = 0; i < 4; ++i) h.Step(new[] { h.Grate(0) });
            Assert.That(h.State.WestSealed, Is.False);
            h.Step(new[] { h.Grate(0) });
            Assert.That(h.State.WestSealed, Is.True);
        }
        [TestCase(float.NaN, .1f, .5f)] [TestCase(25, float.NaN, .5f)] [TestCase(25, .1f, float.NaN)]
        [TestCase(float.PositiveInfinity, .1f, .5f)] [TestCase(25, -.1f, .5f)] [TestCase(25, .1f, -.1f)]
        public void NonfiniteOrNegativeMeasurementsFailClosed(float mass, float gap, float speed)
        {
            var h = new NexusTestHarness();
            Assert.That(NexusRules.CanSeal(h.Grate(0, mass: mass, gap: gap, speed: speed), h.Data), Is.False);
        }
        [Test]
        public void LightPieceDisplaysApprovedRejectionAndNeverSeals()
        {
            var h = new NexusTestHarness();
            for (int i = 0; i < 10; ++i) h.Step(new[] { h.Grate(0, mass: 10) });
            Assert.That(h.State.WestSealed, Is.False);
            Assert.That(h.State.Rejection, Is.EqualTo(NexusRejection.TooLight));
            Assert.That(Fracture.UI.NexusPresentation.Rejection(h.State.Rejection), Is.EqualTo("Demasiado ligera para sellar"));
        }
        [TestCase("epoch")] [TestCase("future")] [TestCase("old")] [TestCase("phase")] [TestCase("unregistered")]
        public void OnlyPriorStepOfCurrentEpochAndF1Credits(string reason)
        {
            var h = new NexusTestHarness();
            for (int i = 0; i < 10; ++i)
                h.Step(new[] { h.Grate(0, epoch: reason == "epoch" ? 2UL : 1UL,
                    producerTick: reason == "future" ? h.Tick + 1 : reason == "old" ? 0UL : h.Tick,
                    phase: reason == "phase" ? NexusPhase.F2 : NexusPhase.F1, id: reason == "unregistered" ? 0UL : 1UL) });
            Assert.That(h.State.WestSealed, Is.False);
        }
        [Test]
        public void TwoGratesRemoveShieldEmitCoolingOnceAndDoNotSkipTransition()
        {
            var h = new NexusTestHarness(); h.SealBoth();
            Assert.That(h.Rules.CoolingReached, Is.True);
            Assert.That(h.State.Phase, Is.EqualTo(NexusPhase.Transition));
            Assert.That(h.State.Shield, Is.False);
            ulong until = h.State.PhaseUntil;
            h.To(until - 1); Assert.That(h.State.Phase, Is.EqualTo(NexusPhase.Transition));
            h.To(until); Assert.That(h.State.Phase, Is.EqualTo(NexusPhase.F2));
            Assert.That(h.Rules.CoolingReached, Is.False);
            Assert.That(h.State.WestShutter, Is.EqualTo(NexusShutter.Open));
            Assert.That(h.State.EastShutter, Is.EqualTo(NexusShutter.Open));
        }
        [Test]
        public void GateDependencyPreventsStartingOrCreditingPrematureGrates()
        {
            var data = NexusSettings.Initial; var rules = new NexusRules(data, .25f, 1);
            for (ulong tick = 1; tick <= 10; ++tick)
                rules.Step(tick, new NexusSafety(access: false), new[] {
                    new NexusGrateSample(new NexusPiece(1, 1), 1, tick - 1, NexusPhase.F1, 0, 25, 0, 0, Vector3.up, true) }, null);
            Assert.That(rules.Snapshot.Started, Is.False); Assert.That(rules.Snapshot.WestSealed, Is.False);
        }
    }
}
