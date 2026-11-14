using System;
using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.QA;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class EquivalenceSequenceTests
    {
        [Test]
        public void CatalogIsUniqueAndEveryPlanHasFinitePositiveLegsAndTerminates()
        {
            Assert.That(EquivalenceSequence.Cases.Distinct().Count(), Is.EqualTo(EquivalenceSequence.Cases.Length));
            foreach (string id in EquivalenceSequence.Cases)
            {
                var plan = EquivalenceSequence.Plan(id);
                Assert.That(plan, Is.Not.Empty);
                foreach (var leg in plan)
                {
                    Assert.That(leg.Seconds, Is.InRange(.1, 120));
                    Assert.That(float.IsFinite(leg.Feet.x + leg.Feet.y + leg.Feet.z), Is.True);
                }
                Assert.That(EquivalenceSequence.Duration(id), Is.InRange(1, 120));
                var sequence = new EquivalenceInputSequence(id);
                sequence.Sample(new SimulationStep(0, .02f, 100));
                var end = sequence.Sample(new SimulationStep(10000, .02f, 100 + EquivalenceSequence.Duration(id) + 1));
                Assert.That(sequence.Finished, Is.True, id);
                Assert.That(end.RetryHeld || end.InteractHeld || end.AbilityPressed || end.JumpPressed, Is.False, id);
                Assert.That(end.Move, Is.EqualTo(Vector2.zero));
            }
        }

        [TestCase(.02f), TestCase(1f / 60f)]
        public void PlanIsDeterministicAndDuplicatePollDoesNotDuplicateEdges(float dt)
        {
            foreach (string id in EquivalenceSequence.Cases)
            {
                var a = new EquivalenceInputSequence(id);
                var b = new EquivalenceInputSequence(id);
                int shots = 0, jumps = 0;
                for (ulong tick = 0; tick * dt < EquivalenceSequence.Duration(id) + .5; ++tick)
                {
                    var step = new SimulationStep(tick, dt, 50 + tick * (double)dt);
                    var input = a.Sample(step);
                    Assert.That(a.Sample(step), Is.EqualTo(input), id);
                    Assert.That(b.Sample(step), Is.EqualTo(input), id);
                    if (input.AbilityPressed) ++shots;
                    if (input.JumpPressed) ++jumps;
                }
                Assert.That(shots, Is.EqualTo(a.Legs.Where(l => l.Fire).Sum(l => l.Pulses)), id);
                Assert.That(jumps, Is.EqualTo(a.Legs.Count(l => l.Jump)), id);
            }
        }

        [Test]
        public void CorrectedCrossedDoesNotFireTwiceAtFloatingBoundary()
        {
            Assert.That(EquivalenceSequence.Crossed(.38, .39999999999999, .4), Is.True);
            Assert.That(EquivalenceSequence.Crossed(.39999999999999, .42, .4), Is.False);
        }

        [Test]
        public void RetryWindowsProduceShortNoneIntermediateCheckpointLongRestart()
        {
            var input = new EquivalenceInputSequence("T6");
            var retry = new RetryHold(1.5f, 4);
            var actions = new System.Collections.Generic.List<RetryAction>();
            for (ulong tick = 0; tick * .02 < EquivalenceSequence.Duration("T6"); ++tick)
            {
                var step = new SimulationStep(tick, .02f, tick * .02);
                var action = retry.Advance(input.Sample(step).RetryHeld, step, false);
                if (action != RetryAction.None) actions.Add(action);
            }
            Assert.That(actions, Is.EqualTo(new[] { RetryAction.Checkpoint, RetryAction.RestartMission }));
        }

        [Test]
        public void ReloadChangesEpochAndSkipsRemainingRetryHold()
        {
            var source = new EquivalenceInputSequence("T6");
            source.Sample(new SimulationStep(0, .02f, 0));
            source.Sample(new SimulationStep(650, .02f, 13));
            Assert.That(source.Legs[source.Index].Retry, Is.True);
            source.ResumeAfterRestart();
            var input = source.Sample(new SimulationStep(0, .02f, 0));
            Assert.That(source.Time, Is.GreaterThan(13.3));
            Assert.That(input.RetryHeld || input.AbilityPressed || input.JumpPressed, Is.False);
        }

        [TestCase("T12a"), TestCase("T12b"), TestCase("T12c")]
        public void EachLoadWindowIsSixtySeconds(string id)
            => Assert.That(EquivalenceSequence.Duration(id), Is.EqualTo(60).Within(1e-6));

        [Test]
        public void QuietPartnerHasIndependentClockAndNoActions()
        {
            var quiet = new EquivalenceInputSequence("Quieto", 61);
            for (ulong i = 0; i <= 3100; ++i)
            {
                var frame = quiet.Sample(new SimulationStep(i, .02f, 200 + i * .02));
                Assert.That(frame.Move == Vector2.zero && !frame.AbilityPressed && !frame.InteractHeld && !frame.RetryHeld, Is.True);
            }
            Assert.That(quiet.Finished, Is.True);
        }
    }
}
