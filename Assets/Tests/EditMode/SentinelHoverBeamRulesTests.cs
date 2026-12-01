using Fracture.AI;
using Fracture.Contracts;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class SentinelHoverBeamRulesTests
    {
        [TestCase(SentinelState.Patrol), TestCase(SentinelState.Chase), TestCase(SentinelState.Search), TestCase(SentinelState.Manipulated)]
        public void CommonSentinelNeedsNearbyGroundInEveryLiveState(SentinelState state)
        {
            Assert.That(SentinelHoverBeamRules.IsVisible(SentinelKind.Sentinel, state, true, .95f, 1.3f), Is.True);
            Assert.That(SentinelHoverBeamRules.IsVisible(SentinelKind.Sentinel, state, false, .95f, 1.3f), Is.False);
            Assert.That(SentinelHoverBeamRules.IsVisible(SentinelKind.Sentinel, state, true, 1.31f, 1.3f), Is.False);
        }

        [TestCase(SentinelState.Patrol), TestCase(SentinelState.Chase), TestCase(SentinelState.Search)]
        [TestCase(SentinelState.Manipulated), TestCase(SentinelState.Neutralized)]
        public void GuardianHasNoBeam(SentinelState state)
            => Assert.That(SentinelHoverBeamRules.IsVisible(SentinelKind.Guardian, state, true, .95f, 1.3f), Is.False);

        [Test]
        public void NeutralizedCommonSentinelHasNoBeamEvenWhenDraggedOnFloor()
            => Assert.That(SentinelHoverBeamRules.IsVisible(SentinelKind.Sentinel, SentinelState.Neutralized, true, .2f, 1.3f), Is.False);

        [TestCase(0f, 1.3f, true), TestCase(1.3f, 1.3f, true), TestCase(-.01f, 1.3f, false)]
        [TestCase(float.NaN, 1.3f, false), TestCase(float.PositiveInfinity, 1.3f, false)]
        [TestCase(.9f, float.NaN, false), TestCase(.9f, float.PositiveInfinity, false)]
        [TestCase(.9f, 0f, false), TestCase(.9f, -1f, false)]
        public void GroundDistanceRejectsInvalidInputs(float distance, float maximum, bool expected)
            => Assert.That(SentinelHoverBeamRules.IsVisible(SentinelKind.Sentinel, SentinelState.Patrol,
                true, distance, maximum), Is.EqualTo(expected));
    }
}
