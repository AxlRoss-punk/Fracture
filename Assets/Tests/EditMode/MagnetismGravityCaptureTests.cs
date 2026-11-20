using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    /// <summary>N2-R1: muestras puras del paso autoritativo, sin Editor, PhysX ni Runner.</summary>
    public sealed class MagnetismGravityCaptureTests
    {
        private MagnetismRules _rules;
        private ulong _sequence;
        private readonly List<MagneticMotion> _motions = new List<MagneticMotion>();
        private readonly List<MagneticResolution> _results = new List<MagneticResolution>();
        private readonly HashSet<int> _available = new HashSet<int> { 1, 2 };
        private static MagnetismRules Rules(bool required = true) => new MagnetismRules(
            new MagnetismSettings(10, 8, 300, 450, 6, 2, .65f, 6), required);

        [SetUp] public void SetUp() { _rules = Rules(); _sequence = 0; }

        private void Command(ulong tick, int id = 1, MagneticAction action = MagneticAction.Charge,
            MagneticPolarity sign = MagneticPolarity.Negative)
            => _rules.ResolveBatch(tick, new[] { new MagneticCommand(1, ++_sequence, id, action, sign) },
                _available, _results);

        private static MagneticBodySample Sample(int id = 1, bool active = true, double time = 4.98,
            double expires = 5, float distance = .1f, float speed = 0)
            => new MagneticBodySample(id, Vector3.right * distance, Vector3.right * speed, 25,
                new GravityEffectState(active, expires, 5), time);

        private void Step(ulong tick, params MagneticBodySample[] samples)
            => Assert.That(_rules.Step(tick, .02f, samples, Vector3.zero, MagneticPolarity.Positive, _motions), Is.True);

        [Test]
        public void OppositeChargeWithoutGravityAtFreeDockStillAttractsButCannotCapture()
        {
            Command(1); Step(1, Sample(active: false));
            Assert.That(_rules.State.MechanismActive, Is.False);
            Assert.That(_motions[0].Force.x, Is.LessThan(0));
            Assert.That(_rules.Polarity(1), Is.EqualTo(MagneticPolarity.Negative));
        }

        [Test]
        public void GravityOnAnotherChargedBodyCannotQualifyCandidate()
        {
            Command(1); Command(2, 2);
            Step(2, Sample(active: false), Sample(2, distance: 2));
            Assert.That(_rules.State.MechanismActive, Is.False);
            Step(3, Sample(), Sample(2, active: false, distance: 2));
            Assert.That(_rules.State.LatchedBody, Is.EqualTo(1));
        }

        [TestCase(MagneticPolarity.Positive)] [TestCase(MagneticPolarity.None)]
        public void GravityWithoutOppositeChargeCannotCapture(MagneticPolarity sign)
        {
            if (sign != MagneticPolarity.None) Command(1, sign: sign);
            Step(1, Sample());
            Assert.That(_rules.State.MechanismActive, Is.False);
        }

        [TestCase(249ul, true)] [TestCase(250ul, false)] [TestCase(251ul, false)]
        public void GravityExpiresExactlyAtLimitEvenBeforePhysicalCleanup(ulong tick, bool captures)
        {
            Command(tick);
            // El flag sigue activo deliberadamente: no depender del orden de limpieza del cuerpo.
            Step(tick, Sample(time: tick * .02d));
            Assert.That(_rules.State.MechanismActive, Is.EqualTo(captures));
        }

        [Test]
        public void GravityMustBeResampledOnEachStepBeforeCapture()
        {
            Command(1); Step(1, Sample(distance: 1));
            Assert.That(_rules.State.MechanismActive, Is.False);
            Step(2, Sample(time: 5));
            Assert.That(_rules.State.MechanismActive, Is.False);
            Step(3, Sample(time: 5, expires: 10)); // reaplicación vigente en este paso
            Assert.That(_rules.State.MechanismActive, Is.True);
        }

        [Test]
        public void CapturedBodyPersistsWhenKinematicCleanupClearsGravityAndPoseCandidate()
        {
            Command(1); Step(1, Sample());
            Assert.That(_rules.State.LatchedBody, Is.EqualTo(1));
            // La pieza cinemática se muestrea a velocidad cero y ya sin efecto de gravedad.
            _rules.Step(2, .02f, new[] { Sample(active: false, time: 10) }, Vector3.zero,
                MagneticPolarity.Positive, _motions, new HashSet<int>());
            Assert.That(_rules.State.LatchedBody, Is.EqualTo(1));
            Assert.That(_motions[0].Velocity, Is.EqualTo(Vector3.zero));
        }

        [TestCase(MagneticAction.Remove)] [TestCase(MagneticAction.Charge)] [TestCase(MagneticAction.Reset)]
        public void RemovalSignChangeOrResetRequireFreshGravityForNextCapture(MagneticAction release)
        {
            Command(1); Step(1, Sample());
            Command(2, action: release, sign: MagneticPolarity.Positive);
            Assert.That(_rules.State.MechanismActive, Is.False);
            Command(3); Step(3, Sample(active: false));
            Assert.That(_rules.State.MechanismActive, Is.False);
            Step(4, Sample());
            Assert.That(_rules.State.MechanismActive, Is.True);
        }

        [Test]
        public void NewSessionAcceptsLowerTicksWithoutPriorGravityOrLatch()
        {
            Command(100); Step(100, Sample());
            _rules = Rules(); _sequence = 0;
            Assert.That(_rules.State.Negative + _rules.State.LatchedBody, Is.Zero);
            Command(1); Step(1, Sample(active: false));
            Assert.That(_rules.State.MechanismActive, Is.False);
            Step(2, Sample());
            Assert.That(_rules.State.MechanismActive, Is.True);
        }

        [TestCase(1f, 0f)] [TestCase(.1f, 7f)]
        public void ActiveGravityDoesNotBypassDistanceOrSpeed(float distance, float speed)
        {
            Command(1); Step(1, Sample(distance: distance, speed: speed));
            Assert.That(_rules.State.MechanismActive, Is.False);
        }

        [Test]
        public void ActiveGravityDoesNotBypassOccupiedPose()
        {
            Command(1);
            _rules.Step(1, .02f, new[] { Sample() }, Vector3.zero, MagneticPolarity.Positive,
                _motions, new HashSet<int>());
            Assert.That(_rules.State.MechanismActive, Is.False);
        }

        [Test]
        public void OnlyEligibleCandidateWinsRegardlessOfInputOrder()
        {
            Command(1); Command(2, 2);
            Step(2, Sample(2), Sample(active: false));
            Assert.That(_rules.State.LatchedBody, Is.EqualTo(2));
        }

        [Test]
        public void DefaultRulePreservesBankCaptureWithLegacySample()
        {
            _rules = new MagnetismRules(new MagnetismSettings(10, 8, 300, 450, 6, 2, .65f, 6));
            Command(1);
            Step(1, new MagneticBodySample(1, Vector3.zero, Vector3.zero, 25));
            Assert.That(_rules.State.MechanismActive, Is.True);
        }
    }
}
