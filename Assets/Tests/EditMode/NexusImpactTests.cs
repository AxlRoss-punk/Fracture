using Fracture.Contracts;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class NexusImpactTests
    {
        [TestCase(2.3f)] [TestCase(4f)]
        public void BandContactHeightAndThresholdsAreInclusive(float height)
        {
            var h = new NexusTestHarness(); h.F2(); h.Step(impacts: new[] { h.Impact(height: height) });
            Assert.That(h.State.Impacts, Is.EqualTo(1)); Assert.That(h.State.Stunned, Is.True);
        }
        [TestCase(2.299f, 3, 25, true)] [TestCase(4.001f, 3, 25, true)]
        [TestCase(3, 2.999f, 25, true)] [TestCase(3, 0, 25, true)] [TestCase(3, -3, 25, true)]
        [TestCase(3, 3, 24.99f, true)] [TestCase(3, 3, 25, false)]
        [TestCase(float.NaN, 3, 25, true)] [TestCase(3, float.PositiveInfinity, 25, true)]
        public void InvalidHeightTangentialSeparationMassOrColliderNeverCredit(float height, float speed, float mass, bool band)
        {
            var h = new NexusTestHarness(); h.F2();
            h.Step(impacts: new[] { h.Impact(height: height, speed: speed, mass: mass, band: band) });
            Assert.That(h.State.Impacts, Is.Zero);
            Assert.That(Fracture.UI.NexusPresentation.Rejection(h.State.Rejection), Is.EqualTo("Blindaje: golpea la banda superior"));
        }
        [Test]
        public void SustainedContactBeyondStunNeverCreditsAgainButSeparationAndNewEncounterDoes()
        {
            var h = new NexusTestHarness(); h.F2(); h.Step(impacts: new[] { h.Impact() });
            for (int i = 0; i < 20; ++i) h.Step(impacts: new[] { h.Impact() });
            Assert.That(h.State.Impacts, Is.EqualTo(1)); Assert.That(h.State.Stunned, Is.False);
            h.Step(impacts: new[] { h.Impact(encounter: 2) });
            Assert.That(h.State.Impacts, Is.EqualTo(2)); Assert.That(h.State.Phase, Is.EqualTo(NexusPhase.Stopped));
            Assert.That(h.Rules.StoppedReached, Is.True);
            h.Step(impacts: new[] { h.Impact(encounter: 3) });
            Assert.That(h.State.Impacts, Is.EqualTo(2)); Assert.That(h.Rules.StoppedReached, Is.False);
        }
        [Test]
        public void StunIsOnlyPresentationAndDoesNotDebounceADifferentEncounter()
        {
            var h = new NexusTestHarness(); h.F2(); h.Step(impacts: new[] { h.Impact() });
            Assert.That(h.State.Stunned, Is.True);
            h.Step(impacts: new[] { h.Impact(encounter: 2) });
            Assert.That(h.State.Phase, Is.EqualTo(NexusPhase.Stopped));
        }
        [Test]
        public void SeveralCollidersInOneEncounterCountOnceAndAnArmourContactCannotHideTheBand()
        {
            var h = new NexusTestHarness(); h.F2();
            h.Step(impacts: new[] { h.Impact(band: false), h.Impact(), h.Impact(height: 4) });
            Assert.That(h.State.Impacts, Is.EqualTo(1));
        }
        [Test]
        public void RejectedEncounterCannotBecomeValidWithoutSeparation()
        {
            var h = new NexusTestHarness(); h.F2();
            h.Step(impacts: new[] { h.Impact(speed: 0) }); h.Step(impacts: new[] { h.Impact(speed: 6) });
            Assert.That(h.State.Impacts, Is.Zero);
        }
        [TestCase("epoch")] [TestCase("phase")] [TestCase("future")] [TestCase("old")]
        [TestCase("identity")] [TestCase("generation")] [TestCase("encounter")]
        public void C1RejectsOtherEpochPhaseStepAndUnregisteredIdentity(string reason)
        {
            var h = new NexusTestHarness(); h.F2();
            h.Step(impacts: new[] { h.Impact(epoch: reason == "epoch" ? 2UL : 1UL,
                phase: reason == "phase" ? NexusPhase.F1 : NexusPhase.F2,
                producerTick: reason == "future" ? h.Tick + 1 : reason == "old" ? h.Tick - 1 : h.Tick,
                id: reason == "identity" ? 0UL : 1UL, generation: reason == "generation" ? 0UL : 1UL,
                encounter: reason == "encounter" ? 0UL : 1UL) });
            Assert.That(h.State.Impacts, Is.Zero);
        }
        [Test]
        public void C1ConsumesCurrentCallbackSpeedInsteadOfAReconstructedEarlierVelocity()
        {
            var h = new NexusTestHarness(); h.F2();
            // El paso anterior pudo tener velocidad 8; solo importa el 0 del contacto de este paso.
            h.Step(impacts: new[] { h.Impact(speed: 0) });
            Assert.That(h.State.Impacts, Is.Zero);
            h.Step(impacts: new[] { h.Impact(encounter: 2, speed: 3) });
            Assert.That(h.State.Impacts, Is.EqualTo(1));
        }
        [Test]
        public void ContactBookKeepsEncounterUntilEveryColliderSeparates()
        {
            var book = new NexusContactBook(); var piece = new NexusPiece(1, 1);
            Assert.That(book.Enter(piece, 10, 20, 1, out ulong first), Is.True);
            Assert.That(book.Enter(piece, 11, 21, 1, out ulong second), Is.True); Assert.That(second, Is.EqualTo(first));
            book.Exit(10, 20);
            Assert.That(book.Enter(piece, 11, 21, 20, out second), Is.False); Assert.That(second, Is.EqualTo(first));
            book.Exit(11, 21);
            Assert.That(book.Enter(piece, 10, 20, 21, out second), Is.True); Assert.That(second, Is.GreaterThan(first));
        }
        [Test]
        public void ContactBookGenerationAndFullResetDiscardOldPairs()
        {
            var book = new NexusContactBook();
            book.Enter(new NexusPiece(1, 1), 10, 20, 1, out ulong first);
            Assert.That(book.Enter(new NexusPiece(1, 2), 10, 20, 2, out ulong second), Is.True);
            Assert.That(second, Is.GreaterThan(first));
            book.RemoveSurface(10);
            Assert.That(book.Enter(new NexusPiece(1, 2), 10, 20, 3, out second), Is.True);
            book.Clear(); Assert.That(book.Enter(new NexusPiece(1, 1), 10, 20, 1, out _), Is.True);
        }
        [Test]
        public void EncounterStartedInF1CannotCreditWhileStillTouchingAfterTransitionToF2()
        {
            var h = new NexusTestHarness(); var book = new NexusContactBook(); var piece = new NexusPiece(1, 1);
            book.Enter(piece, 10, 20, h.Tick, out ulong first);
            h.F2();
            bool produced = book.Enter(piece, 10, 20, h.Tick, out ulong current);
            Assert.That(produced, Is.False); Assert.That(current, Is.EqualTo(first));
            h.Step(impacts: produced ? new[] { h.Impact(encounter: current) } : null);
            Assert.That(h.State.Impacts, Is.Zero);
            book.Exit(10, 20);
            Assert.That(book.Enter(piece, 10, 20, h.Tick, out current), Is.True);
            h.Step(impacts: new[] { h.Impact(encounter: current) });
            Assert.That(h.State.Impacts, Is.EqualTo(1));
        }
    }
}
