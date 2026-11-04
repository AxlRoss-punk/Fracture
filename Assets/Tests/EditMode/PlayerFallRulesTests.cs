using Fracture.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class PlayerFallRulesTests
    {
        [TestCase(0f, 1f, 0f, false), TestCase(0f, 20f, 0f, false)]
        [TestCase(0f, -1f, 0f, false), TestCase(0f, -1.01f, 0f, true)]
        [TestCase(5f, 1f, 0f, false), TestCase(5.01f, 1f, 0f, true)]
        [TestCase(-5.01f, 1f, 0f, true), TestCase(0f, 1f, 5.01f, true)]
        [TestCase(0f, 1f, -5.01f, true)]
        public void OnlyPitLateralLimitsOrMinimumHeightDownPlayer(float x, float y, float z, bool fallen)
            => Assert.That(PlayerFallRules.HasFallen(new Vector3(x, y, z),
                new Bounds(Vector3.zero, new Vector3(10, 3, 10)), null, -1), Is.EqualTo(fallen));

        [Test]
        public void CenterInsideAnyPitCountsWithoutNeedingMinimumHeight()
        {
            var playable = new Bounds(Vector3.zero, new Vector3(10, 3, 10));
            var pits = new[] { new Bounds(new Vector3(3, 0, 0), Vector3.one), new Bounds(Vector3.zero, Vector3.one) };
            Assert.That(PlayerFallRules.HasFallen(Vector3.zero, playable, pits, -1), Is.True);
            Assert.That(PlayerFallRules.HasFallen(new Vector3(0, 1, 0), playable, pits, -1), Is.False);
        }
    }
}
