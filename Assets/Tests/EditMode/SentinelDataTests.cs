using System.Collections;
using System.Reflection;
using Fracture.AI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class SentinelDataTests
    {
        private SentinelData _data;
        private static readonly string[] FloatFields = {
            "_patrolSpeed", "_chaseSpeed", "_detectionRange", "_fieldOfViewDegrees", "_proximityRadius",
            "_detectionDelay", "_loseSightTime", "_searchDuration", "_patrolWaitTime", "_arrivalTolerance",
            "_eyeHeight", "_repathInterval", "_maxTravelTime", "_settleSpeed", "_settleTime",
            "_navMeshSnapDistance", "_strandedTime", "_impactMinSpeed", "_impactMinMass", "_impactMinMomentum",
            "_catchDistance", "_catchHeight", "_adhesionSeconds", "_adhesionImmunitySeconds",
            "_alertEnterRadius", "_alertExitRadius", "_alertPulseRadius", "_alertPulseSeconds",
            "_alertRangeMultiplier", "_alertChaseMultiplier"
        };

        [SetUp]
        public void SetUp()
        {
            _data = ScriptableObject.CreateInstance<SentinelData>();
            SetMask(1);
        }

        private void SetMask(int mask)
            => typeof(SentinelData).GetField("_occluderMask", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(_data, (LayerMask)mask);

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_data);

        private void Set(string name, float value)
            => typeof(SentinelData).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_data, value);

        [Test]
        public void DefaultsAreValidAndMatchDelegatedBalance()
        {
            Assert.That(_data.IsValid, Is.True);
            float[] expected = { 2.5f, 3.8f, 12f, 110f, 2.5f, 0.3f, 2.5f, 3f, 1f, 0.5f, 1.5f, 0.25f, 15f,
                0.3f, 0.5f, 0.6f, 10f, 1f, 5f, 40f, 1.2f, 1.5f, 4f, 2f, 6f, 7f, 10f, 6f, 1.15f, 1.10f };
            Assert.That(_data.AlertSettings.Enabled, Is.False);
            Assert.That(expected.Length, Is.EqualTo(FloatFields.Length));
            for (int i = 0; i < FloatFields.Length; ++i)
                Assert.That(typeof(SentinelData).GetField(FloatFields[i], BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(_data), Is.EqualTo(expected[i]), FloatFields[i]);
        }

        private static IEnumerable NonFiniteCases()
        {
            foreach (string field in FloatFields)
                foreach (float value in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
                    yield return new TestCaseData(field, value);
        }

        [TestCase(-1, false), TestCase(0, true), TestCase(11, true), TestCase(31, true), TestCase(32, false)]
        public void NeutralizedLayerMustFitUnityLayerIndex(int layer, bool valid)
        {
            typeof(SentinelData).GetField("_neutralizedBodyLayer", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_data, layer);
            Assert.That(_data.IsValid, Is.EqualTo(valid));
        }

        [TestCase("_catchDistance", 0f), TestCase("_catchDistance", -1f)]
        [TestCase("_catchHeight", 0f), TestCase("_catchHeight", -1f)]
        [TestCase("_adhesionSeconds", 0f), TestCase("_adhesionSeconds", -1f)]
        [TestCase("_adhesionImmunitySeconds", 0f), TestCase("_adhesionImmunitySeconds", -1f)]
        public void CatchThresholdsMustBePositive(string field, float value)
        { Set(field, value); Assert.That(_data.IsValid, Is.False); }

        [Test]
        public void EmptyOccluderMaskIsInvalid()
        {
            Assert.That(_data.IsValid, Is.True);
            SetMask(0);
            Assert.That(_data.IsValid, Is.False);
        }

        [TestCaseSource(nameof(NonFiniteCases))]
        public void EveryFloatMustBeFinite(string field, float value)
        {
            Set(field, value);
            Assert.That(_data.IsValid, Is.False);
        }

        [TestCase("_patrolSpeed", 0f)]
        [TestCase("_patrolSpeed", -1f)]
        [TestCase("_chaseSpeed", 0f)]
        [TestCase("_chaseSpeed", -1f)]
        [TestCase("_chaseSpeed", 2.49f)]
        [TestCase("_detectionRange", 0f)]
        [TestCase("_detectionRange", -1f)]
        [TestCase("_fieldOfViewDegrees", 0f)]
        [TestCase("_fieldOfViewDegrees", -1f)]
        [TestCase("_fieldOfViewDegrees", 360.1f)]
        [TestCase("_proximityRadius", -0.1f)]
        [TestCase("_proximityRadius", 12.1f)]
        [TestCase("_detectionDelay", -0.1f)]
        [TestCase("_loseSightTime", -0.1f)]
        [TestCase("_searchDuration", -0.1f)]
        [TestCase("_patrolWaitTime", -0.1f)]
        [TestCase("_arrivalTolerance", 0f)]
        [TestCase("_arrivalTolerance", -1f)]
        [TestCase("_eyeHeight", 0f)]
        [TestCase("_eyeHeight", -1f)]
        [TestCase("_repathInterval", 0f)]
        [TestCase("_repathInterval", -1f)]
        [TestCase("_maxTravelTime", 0f)]
        [TestCase("_maxTravelTime", -1f)]
        [TestCase("_settleSpeed", 0f)]
        [TestCase("_settleSpeed", -1f)]
        [TestCase("_settleTime", -1f)]
        [TestCase("_navMeshSnapDistance", 0f)]
        [TestCase("_navMeshSnapDistance", -1f)]
        [TestCase("_strandedTime", 0f)]
        [TestCase("_strandedTime", -1f)]
        [TestCase("_impactMinSpeed", -1f)]
        [TestCase("_impactMinMass", -1f)]
        [TestCase("_impactMinMomentum", 0f)]
        [TestCase("_impactMinMomentum", -1f)]
        [TestCase("_alertEnterRadius", 0f)]
        [TestCase("_alertEnterRadius", 7f)]
        [TestCase("_alertExitRadius", 6f)]
        [TestCase("_alertExitRadius", 10.01f)]
        [TestCase("_alertPulseRadius", 6.99f)]
        [TestCase("_alertPulseSeconds", 0f)]
        [TestCase("_alertRangeMultiplier", .99f)]
        [TestCase("_alertChaseMultiplier", .99f)]
        public void InvalidBoundsAreRejected(string field, float value)
        {
            Set(field, value);
            Assert.That(_data.IsValid, Is.False);
        }

        [TestCase("_chaseSpeed", 2.5f)]
        [TestCase("_fieldOfViewDegrees", 360f)]
        [TestCase("_proximityRadius", 0f)]
        [TestCase("_proximityRadius", 12f)]
        [TestCase("_detectionDelay", 0f)]
        [TestCase("_loseSightTime", 0f)]
        [TestCase("_searchDuration", 0f)]
        [TestCase("_patrolWaitTime", 0f)]
        [TestCase("_settleTime", 0f)]
        [TestCase("_alertPulseRadius", 7f)]
        [TestCase("_alertRangeMultiplier", 1f)]
        [TestCase("_alertChaseMultiplier", 1f)]
        [TestCase("_impactMinSpeed", 0f)]
        [TestCase("_impactMinMass", 0f)]
        public void InclusiveBoundsAreValid(string field, float value)
        {
            Set(field, value);
            Assert.That(_data.IsValid, Is.True);
        }
    }
}
