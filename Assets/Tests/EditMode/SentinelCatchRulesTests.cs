using Fracture.AI;
using Fracture.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class SentinelCatchRulesTests
    {
        [TestCase(SentinelState.Patrol, false), TestCase(SentinelState.Search, false)]
        [TestCase(SentinelState.Manipulated, false), TestCase(SentinelState.Neutralized, false)]
        [TestCase(SentinelState.Chase, true)]
        public void OnlyChaseCanCatch(SentinelState state, bool expected)
            => Assert.That(SentinelCatchRules.CanCatch(state, 0, 0, true, Vector3.zero,
                Vector3.zero, 1.2f, 1.5f, true), Is.EqualTo(expected));

        [TestCase(1.2f, 0f, true), TestCase(1.201f, 0f, false)]
        [TestCase(0f, 1.499f, true), TestCase(0f, 1.5f, false)]
        [TestCase(0f, -1.5f, false), TestCase(0f, -1.499f, true)]
        public void HorizontalDistanceIsInclusiveAndHeightIsStrict(float distance, float height, bool expected)
            => Assert.That(SentinelCatchRules.CanCatch(SentinelState.Chase, 0, 0, true, new Vector3(3, 4, 5),
                new Vector3(3 + distance, 4 + height, 5), 1.2f, 1.5f, true), Is.EqualTo(expected));

        [TestCase(1, true, true), TestCase(0, false, true), TestCase(0, true, false), TestCase(-1, true, true)]
        public void OtherTargetsUnavailablePlayersAndWallsPreventCatch(int target, bool available, bool clear)
            => Assert.That(SentinelCatchRules.CanCatch(SentinelState.Chase, 0, target, available,
                Vector3.zero, Vector3.zero, 1.2f, 1.5f, clear), Is.False);
    }
}
