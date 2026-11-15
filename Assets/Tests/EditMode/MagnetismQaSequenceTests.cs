using Fracture.Contracts;
using Fracture.QA;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class MagnetismQaSequenceTests
    {
        [TestCase("banco-host", .02f, 2, 1, 1)]
        [TestCase("banco-cliente", .02f, 1, 0, 0)]
        [TestCase("banco-host", 1f / 60, 2, 1, 1)]
        [TestCase("banco-cliente", 1f / 60, 1, 0, 0)]
        public void NormalInputCarriesEachActionOnceAndRepeatedPollIsIdempotent(string script, float dt, int shots, int removes, int resets)
        {
            var source = new MagnetismQaSequence(script) { Armed = true, Approach = Vector2.up };
            int fires = 0, removals = 0, restarts = 0;
            for (ulong tick = 0; tick * dt < 22; ++tick)
            {
                var step = new SimulationStep(tick, dt, 100 + tick * (double)dt);
                var input = source.Sample(step);
                Assert.That(source.Sample(step), Is.EqualTo(input));
                Assert.That(input.SelectedAbility, Is.EqualTo(AbilityKind.Magnetism));
                if (input.AbilityPressed) { ++fires; Assert.That(input.MagneticPolarity, Is.EqualTo(MagneticPolarity.Negative)); }
                if (input.MagnetismRemovePressed) ++removals;
                if (input.MagnetismResetPressed) ++restarts;
                Assert.That(input.JumpPressed || input.RetryHeld || input.InteractHeld, Is.False);
                if (source.Time >= 3 || script == "banco-cliente") Assert.That(input.Move, Is.EqualTo(Vector2.zero));
            }
            Assert.That(fires, Is.EqualTo(shots)); Assert.That(removals, Is.EqualTo(removes)); Assert.That(restarts, Is.EqualTo(resets));
        }
        [Test]
        public void UnarmedClockCannotSpendActionsWhileWaitingForPeer()
        {
            var source = new MagnetismQaSequence("banco-cliente");
            Assert.That(source.Sample(new SimulationStep(999, .02f, 999)).AbilityPressed, Is.False);
            source.Armed = true;
            source.Sample(new SimulationStep(1000, .02f, 1000));
            Assert.That(source.Time, Is.Zero);
            Assert.That(source.Sample(new SimulationStep(1200, .02f, 1004)).AbilityPressed, Is.True);
        }
    }
}
