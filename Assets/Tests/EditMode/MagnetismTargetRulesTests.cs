using Fracture.Contracts;
using Fracture.Physics;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class MagnetismTargetRulesTests
    {
        [TestCase(0f, true, true, MagneticReason.Accepted)]
        [TestCase(4f, true, true, MagneticReason.Accepted)]
        [TestCase(10f, true, true, MagneticReason.Accepted)]
        [TestCase(10.001f, true, true, MagneticReason.OutOfRange)]
        [TestCase(4f, true, false, MagneticReason.NotMetal)]
        [TestCase(4f, false, false, MagneticReason.Blocked)]
        [TestCase(4f, false, true, MagneticReason.Accepted)] // Adhesión optativa, no MagnetismBody.
        [TestCase(11f, false, false, MagneticReason.OutOfRange)]
        public void FirstHitRequiresAnAvailableRegisteredTargetWithinInclusiveRange(float distance,
            bool magneticBody, bool available, MagneticReason expected)
            => Assert.That(MagnetismTargetRules.Evaluate(distance, 10f, magneticBody, available), Is.EqualTo(expected));

        [TestCase(float.NaN, 10f)] [TestCase(float.PositiveInfinity, 10f)] [TestCase(-1f, 10f)]
        [TestCase(1f, float.NaN)] [TestCase(1f, float.PositiveInfinity)] [TestCase(1f, 0f)] [TestCase(1f, -1f)]
        public void InvalidDistanceOrRangeFailsClosed(float distance, float range)
            => Assert.That(MagnetismTargetRules.Evaluate(distance, range, true, true), Is.EqualTo(MagneticReason.Invalid));
    }
}
