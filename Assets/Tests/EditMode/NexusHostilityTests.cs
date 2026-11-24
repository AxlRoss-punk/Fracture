using Fracture.Contracts;
using Fracture.Missions;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class NexusHostilityTests
    {
        [Test]
        public void ShuttersHaveFullTwoSecondWarningsFiveThreeCycleAndHalfCycleOffset()
        {
            var h = new NexusTestHarness();
            Assert.That(h.State.WestShutter, Is.EqualTo(NexusShutter.Open));
            Assert.That(h.State.EastShutter, Is.EqualTo(NexusShutter.Closed));
            // Semilla: oeste lleva 1 s abierta y este acaba de cerrar, a 4 s de desfase.
            h.To(8); Assert.That(h.State.WestShutter, Is.EqualTo(NexusShutter.Warning));
            h.To(15); Assert.That(h.State.WestShutter, Is.EqualTo(NexusShutter.Warning));
            h.To(16); Assert.That(h.State.WestShutter, Is.EqualTo(NexusShutter.Closed));
            h.To(27); Assert.That(h.State.WestShutter, Is.EqualTo(NexusShutter.Closed));
            h.To(28); Assert.That(h.State.WestShutter, Is.EqualTo(NexusShutter.Open));
            Assert.That(h.State.EastShutter, Is.EqualTo(NexusShutter.Warning));
            h.To(32); Assert.That(h.State.EastShutter, Is.EqualTo(NexusShutter.Closed));
            h.To(48); Assert.That(h.State.WestShutter, Is.EqualTo(NexusShutter.Closed));
        }
        [Test]
        public void OccupiedShutterNeverClosesAndSealedGrateKeepsItOpen()
        {
            var h = new NexusTestHarness(); h.To(16, new NexusSafety(access: true, westOccupied: true));
            Assert.That(h.State.WestShutter, Is.EqualTo(NexusShutter.ClosePending));
            h.Step(safety: new NexusSafety(access: true));
            Assert.That(h.State.WestShutter, Is.EqualTo(NexusShutter.Closed));
            for (int i = 0; i < 5; ++i) h.Step(new[] { h.Grate(0) });
            Assert.That(h.State.WestShutter, Is.EqualTo(NexusShutter.Open));
            h.To(48); Assert.That(h.State.WestShutter, Is.EqualTo(NexusShutter.Open));
        }
        [Test]
        public void KHasWarningThenThreeSecondLiftEveryFifteenSecondsInF1WithoutCreditingAnything()
        {
            var h = new NexusTestHarness(); h.To(51);
            Assert.That(h.State.CounterweightAction, Is.EqualTo(NexusAction.Rest));
            h.To(52); Assert.That(h.State.CounterweightAction, Is.EqualTo(NexusAction.Warning));
            h.To(59); Assert.That(h.State.CounterweightAction, Is.EqualTo(NexusAction.Warning));
            h.To(60); Assert.That(h.State.CounterweightAction, Is.EqualTo(NexusAction.Executing));
            h.To(71); Assert.That(h.State.CounterweightAction, Is.EqualTo(NexusAction.Executing));
            h.To(72); Assert.That(h.State.CounterweightAction, Is.EqualTo(NexusAction.Rest));
            h.To(120); Assert.That(h.State.CounterweightAction, Is.EqualTo(NexusAction.Executing));
            Assert.That(h.State.SealedCount, Is.Zero); Assert.That(h.State.Impacts, Is.Zero);
        }
        [Test]
        public void F2ResetsActionTimerMovesKWithinRailAtBoundedSpeedAndAlternates()
        {
            var h = new NexusTestHarness(); h.F2(); ulong start = h.Tick;
            h.To(start + 52); Assert.That(h.State.CounterweightAction, Is.EqualTo(NexusAction.Warning));
            h.To(start + 59); Vector3 previous = h.State.CounterweightPosition;
            h.To(start + 60);
            for (int i = 0; i < 8; ++i)
            {
                Assert.That(Vector3.Distance(h.State.CounterweightPosition, previous), Is.LessThanOrEqualTo(.5f + .00001f));
                Assert.That(h.State.CounterweightPosition.x, Is.InRange(-1.8f, 1.8f));
                previous = h.State.CounterweightPosition; h.Step();
            }
            Assert.That(h.State.CounterweightPosition.x, Is.EqualTo(1.8f));
            h.To(start + 120); Assert.That(h.State.CounterweightPosition.x, Is.LessThan(1.8f));
        }
        [Test]
        public void OccupiedRailSkipsWholeCycleAndDoesNotMoveEvenIfItClearsNextTick()
        {
            var h = new NexusTestHarness(); h.F2(); ulong due = h.Tick + 60;
            h.To(due - 1); h.Step(safety: new NexusSafety(access: true, railOccupied: true));
            Assert.That(h.State.CounterweightAction, Is.EqualTo(NexusAction.Rest));
            h.To(due + 10); Assert.That(h.State.CounterweightPosition, Is.EqualTo(h.Data.CounterweightRest));
            h.To(due + 60); Assert.That(h.State.CounterweightPosition.x, Is.GreaterThan(-1.8f));
        }
        [Test]
        public void ScreenWaitsAtMostTwoSecondsAndNeverRetainsF2()
        {
            var h = new NexusTestHarness(); h.F2(new NexusSafety(access: true, screenOccupied: true));
            Assert.That(h.State.Phase, Is.EqualTo(NexusPhase.F2));
            Assert.That(h.State.Screen, Is.EqualTo(NexusScreen.Warning));
            h.To(20, new NexusSafety(access: true, screenOccupied: true));
            Assert.That(h.State.Screen, Is.EqualTo(NexusScreen.Warning));
            h.To(21, new NexusSafety(access: true, screenOccupied: true));
            Assert.That(h.State.Screen, Is.EqualTo(NexusScreen.Cancelled));
            h.Step(); Assert.That(h.State.ScreenHeight, Is.Zero);
        }
        [Test]
        public void ScreenStartsIfClearedBeforeDeadlineAndRisesInOneSecond()
        {
            var h = new NexusTestHarness(); h.F2(new NexusSafety(access: true, screenOccupied: true));
            h.To(15); Assert.That(h.State.Screen, Is.EqualTo(NexusScreen.Rising));
            h.To(18); Assert.That(h.State.Screen, Is.EqualTo(NexusScreen.Up));
            Assert.That(h.State.ScreenHeight, Is.EqualTo(2.5f));
        }
        [TestCase(14UL)] [TestCase(15UL)] [TestCase(16UL)] [TestCase(17UL)]
        public void OccupyingAnyRemainingSweepDuringRiseCancelsWithoutPushingOrDelayingPhase(ulong occupiedTick)
        {
            var h = new NexusTestHarness(); h.F2(); h.To(occupiedTick - 1);
            h.Step(safety: new NexusSafety(access: true, screenOccupied: true));
            Assert.That(h.State.Screen, Is.EqualTo(NexusScreen.Cancelled)); Assert.That(h.State.ScreenHeight, Is.Zero);
            Assert.That(h.State.Phase, Is.EqualTo(NexusPhase.F2));
        }
        [TestCase(false)] [TestCase(true)]
        public void S2HasTwoSecondWarningIsActivatedOnceAndNeverResurrected(bool neutralized)
        {
            var h = new NexusTestHarness(); h.Step(safety: new NexusSafety(access: true, crossedGate: true));
            Assert.That(h.State.DefenceAction, Is.EqualTo(NexusAction.Warning));
            h.To(8, new NexusSafety(access: true, crossedGate: true, s2Neutralized: neutralized));
            Assert.That(h.State.DefenceActivated, Is.False);
            h.To(9, new NexusSafety(access: true, crossedGate: true, s2Neutralized: neutralized));
            Assert.That(h.State.DefenceActivated, Is.EqualTo(!neutralized));
            h.To(30, new NexusSafety(access: true, crossedGate: true));
            Assert.That(h.State.DefenceAction, Is.EqualTo(NexusAction.Rest));
            Assert.That(h.State.DefenceActivated, Is.EqualTo(!neutralized));
        }
        [TestCase("warning")] [TestCase("transition")] [TestCase("rail")] [TestCase("defence")]
        public void FullResetCancelsEveryPendingActionAndRestoresInitialState(string at)
        {
            var h = new NexusTestHarness();
            if (at == "warning") h.To(52);
            else if (at == "defence") h.Step(safety: new NexusSafety(access: true, crossedGate: true));
            else { h.F2(); if (at == "rail") h.To(h.Tick + 60); }
            h.Rules.Reset(2);
            Assert.That(h.State.Epoch, Is.EqualTo(2)); Assert.That(h.State.Phase, Is.EqualTo(NexusPhase.F1));
            Assert.That(h.State.CounterweightPosition, Is.EqualTo(h.Data.CounterweightRest));
            Assert.That(h.State.CounterweightAction, Is.EqualTo(NexusAction.Rest));
            Assert.That(h.State.DefenceActivated, Is.False); Assert.That(h.State.DefenceAction, Is.EqualTo(NexusAction.Rest));
            Assert.That(h.State.Screen, Is.EqualTo(NexusScreen.Down)); Assert.That(h.State.ScreenHeight, Is.Zero);
            Assert.That(h.State.SealedCount, Is.Zero); Assert.That(h.State.Impacts, Is.Zero); Assert.That(h.State.Shield, Is.True);
        }
        [Test]
        public void RestartAtTheExactExecutionTickWinsWithoutExecutingOrCrediting()
        {
            var h = new NexusTestHarness(); h.To(59); ulong version = h.State.Version;
            h.Step(restarting: true);
            Assert.That(h.State.Version, Is.EqualTo(version));
            Assert.That(h.State.CounterweightAction, Is.EqualTo(NexusAction.Warning));
            Assert.That(h.Rules.CoolingReached || h.Rules.StoppedReached, Is.False);
        }
        [Test]
        public void DurationQuantizationUsesCeilingAndNeverExpiresEarly()
        {
            Assert.That(NexusSettings.Ticks(2, .3f), Is.EqualTo(7UL));
            var sequence = new NexusActionSequence(); sequence.Reset(100, 7, 7, 10);
            sequence.Advance(100); Assert.That(sequence.State, Is.EqualTo(NexusAction.Warning));
            Assert.That(sequence.Advance(106), Is.False); Assert.That(sequence.Advance(107), Is.True);
            sequence.Advance(116); Assert.That(sequence.State, Is.EqualTo(NexusAction.Executing));
            sequence.Advance(117); Assert.That(sequence.State, Is.EqualTo(NexusAction.Rest));
        }
    }
}
