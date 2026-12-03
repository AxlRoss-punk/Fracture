using Fracture.Contracts;
using Fracture.Missions;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class SentinelGateRulesTests
    {
        [TestCase(SentinelState.Patrol, false)]
        [TestCase(SentinelState.Chase, false)]
        [TestCase(SentinelState.Search, false)]
        [TestCase(SentinelState.Manipulated, false)]
        [TestCase(SentinelState.Neutralized, true)]
        public void OnlyTheConfiguredNeutralizedSentinelOpens(SentinelState state, bool open)
            => Assert.That(SentinelGateRules.ShouldOpen(1002, true, 1002, state), Is.EqualTo(open));

        [TestCase(0UL, true, 0UL)]
        [TestCase(1002UL, false, 1002UL)]
        [TestCase(1002UL, true, 1001UL)]
        [TestCase(1002UL, true, 0UL)]
        public void MissingInvalidOrDifferentSentinelKeepsClosed(ulong required, bool available, ulong observed)
            => Assert.That(SentinelGateRules.ShouldOpen(required, available, observed, SentinelState.Neutralized), Is.False);

        [Test]
        public void LateJoinOpensFromTheCurrentSnapshotAndRestartClosesWithoutRememberingTheOldOne()
        {
            Assert.That(SentinelGateRules.ShouldOpen(1002, true, 1002, SentinelState.Neutralized), Is.True);
            Assert.That(SentinelGateRules.ShouldOpen(1002, false, 0, SentinelState.Neutralized), Is.False, "Despawn.");
            Assert.That(SentinelGateRules.ShouldOpen(1002, true, 1002, SentinelState.Patrol), Is.False, "R o restauración.");
            Assert.That(SentinelGateRules.ShouldOpen(1002, true, 1002, SentinelState.Neutralized), Is.True, "Nueva neutralización.");
        }
    }
}
