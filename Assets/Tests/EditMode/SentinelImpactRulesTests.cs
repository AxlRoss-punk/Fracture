using System.Reflection;
using Fracture.AI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class SentinelImpactRulesTests
    {
        private SentinelData _data;

        [SetUp]
        public void SetUp()
        {
            _data = ScriptableObject.CreateInstance<SentinelData>();
            Set("_occluderMask", (LayerMask)1);
        }

        private void Set(string field, object value)
            => typeof(SentinelData).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_data, value);

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_data);

        [TestCase(10f, 3.99f, false)]
        [TestCase(10f, 4f, true)]
        [TestCase(25f, 1.6f, true)]
        [TestCase(60f, 0.99f, false)]
        [TestCase(60f, 1f, true)]
        [TestCase(4f, 100f, false)]
        [TestCase(5f, 8f, true)]
        [TestCase(0f, 100f, false)]
        [TestCase(-10f, -4f, false)]
        [TestCase(float.NaN, 4f, false)]
        [TestCase(float.PositiveInfinity, 4f, false)]
        [TestCase(float.NegativeInfinity, 4f, false)]
        [TestCase(10f, float.NaN, false)]
        [TestCase(10f, float.PositiveInfinity, false)]
        [TestCase(10f, float.NegativeInfinity, false)]
        public void ImpactRequiresEveryInclusiveThreshold(float mass, float speed, bool expected)
            => Assert.That(SentinelImpactRules.IsNeutralizingImpact(mass, speed, _data), Is.EqualTo(expected));

        [Test]
        public void UsesConfiguredThresholdsAndRejectsInvalidOrMissingData()
        {
            Set("_impactMinMass", 20f);
            Assert.That(SentinelImpactRules.IsNeutralizingImpact(10f, 10f, _data), Is.False);
            Set("_impactMinSpeed", 2f);
            Assert.That(SentinelImpactRules.IsNeutralizingImpact(25f, 1.6f, _data), Is.False);
            Set("_impactMinMomentum", 60f);
            Assert.That(SentinelImpactRules.IsNeutralizingImpact(25f, 2f, _data), Is.False);
            Assert.That(SentinelImpactRules.IsNeutralizingImpact(25f, 2.4f, _data), Is.True);
            Set("_impactMinMomentum", float.NaN);
            Assert.That(SentinelImpactRules.IsNeutralizingImpact(25f, 10f, _data), Is.False);
            Assert.That(SentinelImpactRules.IsNeutralizingImpact(25f, 10f, null), Is.False);
        }
    }
}
