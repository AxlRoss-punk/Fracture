using Fracture.AI;
using Fracture.Contracts;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class SentinelStunRulesTests
    {
        private static SimulationStep Step(ulong tick) => new SimulationStep(tick, .02f, tick * .02d);
        [TestCase(1.5f, 2f, 75UL, 175UL)] [TestCase(.75f, 3f, 38UL, 188UL)]
        public void RepeatedShotsDoNotExtendStunOrImmunity(float duration, float immunity, ulong end, ulong immuneEnd)
        {
            var stun = new SentinelStunRules(duration, immunity);
            Assert.That(stun.TryStun(Step(0), false), Is.True);
            Assert.That(stun.Snapshot.ExpiresTick, Is.EqualTo(end)); Assert.That(stun.Snapshot.ImmuneUntilTick, Is.EqualTo(immuneEnd));
            for (ulong tick = 1; tick < immuneEnd; ++tick) Assert.That(stun.TryStun(Step(tick), false), Is.False);
            Assert.That(stun.Snapshot.ExpiresTick, Is.EqualTo(end));
            Assert.That(stun.TryStun(Step(immuneEnd), false), Is.True);
        }
        [TestCase(false, false)] [TestCase(true, false)] [TestCase(false, true)] [TestCase(true, true)]
        public void ManipulationAndAdhesionKeepTheirWriterWhileCaptureRemainsBlocked(bool manipulated, bool adhered)
        {
            var stun = new SentinelStunRules(1.5f, 2f); stun.TryStun(Step(0), false);
            Assert.That(stun.BlocksNavigation(1, manipulated, adhered, false), Is.EqualTo(!manipulated && !adhered));
            Assert.That(stun.BlocksCapture(1, false), Is.True);
            Assert.That(stun.BlocksNavigation(75, manipulated, adhered, false), Is.False);
            Assert.That(stun.BlocksCapture(75, false), Is.False);
        }
        [Test] public void NeutralizationWinsOverAllTemporaryControls()
        {
            var stun = new SentinelStunRules(1.5f, 2f); stun.TryStun(Step(0), false);
            Assert.That(stun.TryStun(Step(200), true), Is.False);
            Assert.That(stun.BlocksNavigation(1, false, false, true), Is.False);
            Assert.That(stun.BlocksCapture(1, true), Is.True);
            stun.Clear(); Assert.That(stun.Snapshot.ExpiresTick, Is.Zero); Assert.That(stun.Snapshot.ImmuneUntilTick, Is.Zero);
        }
    }
}
