using Fracture.AI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class SentinelNavigationRotationTests
    {
        [Test]
        public void ReturningSouthKeepsOperatorInsideFieldOfViewInsteadOfRenderedHeading()
        {
            // T1-fix2-r1, disparo: la posición de S1 es correcta, el giro presentado no.
            var rendered = new Quaternion(0, 0.8838686943f, 0, 0.4677352011f);
            Vector3 toOperator = new Vector3(-1.5f, 0, 23f - 27.33916f).normalized;
            float minimumDot = Mathf.Cos(55f * Mathf.Deg2Rad);
            Assert.That(Vector3.Dot(rendered * Vector3.forward, toOperator), Is.LessThan(minimumDot));
            Quaternion simulated = SentinelNavigationRotation.Advance(Quaternion.Euler(0, 180, 0),
                Vector3.back * 2.5f, 360f, 1f / 64);
            Assert.That(Vector3.Dot(simulated * Vector3.forward, toOperator), Is.GreaterThan(minimumDot));
        }

        [TestCase(0.02f), TestCase(0.015625f)]
        public void RightAngleTurnTakesConfiguredTimeAcrossTickRates(float dt)
        {
            Quaternion rotation = Quaternion.identity;
            int steps = Mathf.RoundToInt(0.5f / dt);
            for (int i = 0; i < steps; ++i)
                rotation = SentinelNavigationRotation.Advance(rotation, Vector3.right * 2.5f, 90f, dt);
            Assert.That(Quaternion.Angle(Quaternion.identity, rotation), Is.EqualTo(45f).Within(0.02f));
            Assert.That(Quaternion.Angle(rotation, Quaternion.Euler(0, 90, 0)), Is.EqualTo(45f).Within(0.02f));
        }

        [Test]
        public void StoppedAgentKeepsSimulatedHeading()
        {
            Quaternion rotation = Quaternion.Euler(0, 180, 0);
            Assert.That(SentinelNavigationRotation.Advance(rotation, Vector3.zero, 360, 0.02f), Is.EqualTo(rotation));
            Assert.That(SentinelNavigationRotation.Advance(rotation, Vector3.up, 360, 0.02f), Is.EqualTo(rotation));
        }

        [Test]
        public void PoseHandoffDoesNotAdvanceOrSnapRotation()
        {
            Quaternion rotation = Quaternion.Euler(0, 124, 0);
            Assert.That(SentinelNavigationRotation.Advance(rotation, Vector3.back, 360, 0), Is.EqualTo(rotation));
            Assert.That(SentinelNavigationRotation.Advance(rotation, Vector3.back, 0, 0.02f), Is.EqualTo(rotation));
            Quaternion next = SentinelNavigationRotation.Advance(rotation, Vector3.back, 360, 0.02f);
            Assert.That(Quaternion.Angle(rotation, next), Is.EqualTo(7.2f).Within(0.02f));
        }
    }
}
