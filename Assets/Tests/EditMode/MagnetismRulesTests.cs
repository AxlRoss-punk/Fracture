using System;
using System.Collections.Generic;
using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class MagnetismRulesTests
    {
        private MagnetismRules _rules;
        private ulong _tick, _sequence;
        private readonly HashSet<int> _available = new HashSet<int> { 1, 2, 3, 4, 5, 6 };
        private readonly List<MagneticResolution> _results = new List<MagneticResolution>();
        private readonly List<MagneticMotion> _motions = new List<MagneticMotion>();
        private static readonly Vector3 FarAnchor = new Vector3(100f, 0f, 0f);
        private static MagnetismSettings Settings(float force = 100f, float maxForce = 150f, float speed = 5f)
            => new MagnetismSettings(10f, 10f, force, maxForce, speed, 2, 0.2f, 5f);
        [SetUp] public void SetUp() { _rules = new MagnetismRules(Settings()); _tick = _sequence = 0; }
        private MagneticReason Act(int target, MagneticPolarity sign = MagneticPolarity.Positive,
            MagneticAction action = MagneticAction.Charge, int player = 1)
        {
            _rules.ResolveBatch(++_tick, new[] { new MagneticCommand(player, ++_sequence, target, action, sign) }, _available, _results);
            return _results[0].Reason;
        }
        private void Step(params MagneticBodySample[] samples)
            => Assert.That(_rules.Step(++_tick, 0.02f, samples, FarAnchor, MagneticPolarity.Positive, _motions), Is.True);
        private static MagneticBodySample Sample(int id, float x, float speed = 0f, float mass = 25f)
            => new MagneticBodySample(id, new Vector3(x, 0f, 0f), new Vector3(speed, 0f, 0f), mass);

        [TestCase(MagneticPolarity.Positive, MagneticPolarity.Negative, 1f)]
        [TestCase(MagneticPolarity.Negative, MagneticPolarity.Positive, 1f)]
        [TestCase(MagneticPolarity.Positive, MagneticPolarity.Positive, -1f)]
        [TestCase(MagneticPolarity.Negative, MagneticPolarity.Negative, -1f)]
        public void Pair_AttractsOppositesRepelsEqualsWithEqualOppositeForces(MagneticPolarity a, MagneticPolarity b, float direction)
        {
            Act(1, a); Act(2, b); Step(Sample(1, 0), Sample(2, 2));
            Assert.That(_motions[0].Force.x, Is.EqualTo(direction * 80f).Within(0.0001f));
            Assert.That(_motions[1].Force.x, Is.EqualTo(-direction * 80f).Within(0.0001f));
            Assert.That(_motions[0].Velocity.x * direction, Is.GreaterThan(0));
            Assert.That(_rules.PairsEvaluated, Is.EqualTo(1)); // anclaje fuera del radio
        }
        [TestCase(9f, true)] [TestCase(10f, false)] [TestCase(11f, false)]
        public void Pair_RadiusHasHardCutoff(float distance, bool nonzero)
        {
            Act(1); Act(2, MagneticPolarity.Negative); Step(Sample(1, 0), Sample(2, distance));
            Assert.That(_motions[0].Force.sqrMagnitude > 0f, Is.EqualTo(nonzero));
            Assert.That(_rules.PairsEvaluated, Is.EqualTo(nonzero ? 1 : 0));
        }
        [TestCase(MagneticPolarity.Positive, -1f)] [TestCase(MagneticPolarity.Negative, 1f)]
        public void FixedAnchor_UsesConfiguredSign(MagneticPolarity sign, float direction)
        {
            Act(1, sign);
            _rules.Step(++_tick, 0.02f, new[] { Sample(1, 0) }, new Vector3(2f, 0f, 0f), MagneticPolarity.Positive, _motions);
            Assert.That(_motions.Single().Force.x * direction, Is.GreaterThan(0));
            Assert.That(_rules.PairsEvaluated, Is.EqualTo(1));
        }
        [Test]
        public void AccumulatedForceAndResultingSpeedAreCappedAfterAllPairs()
        {
            _rules = new MagnetismRules(Settings(10000f, 150f, 5f));
            Act(1); Act(2, MagneticPolarity.Negative); Act(3, MagneticPolarity.Negative);
            Step(Sample(1, 0, 4.99f, 0.01f), Sample(2, 2), Sample(3, 3));
            Assert.That(_motions.Single(m => m.Id == 1).Force.magnitude, Is.EqualTo(150f).Within(0.001f));
            foreach (var m in _motions) Assert.That(m.Velocity.magnitude, Is.LessThanOrEqualTo(5.00001f));
            Assert.That(_rules.PairsEvaluated, Is.EqualTo(3)); // tres cuerpos, tres parejas
        }
        [Test]
        public void SpeedAlreadyAboveLimitIsCappedEvenWithoutAnyNeighbour()
        {
            Act(1); Step(Sample(1, 0, 20f));
            Assert.That(_motions.Single().Velocity.magnitude, Is.EqualTo(5f));
        }
        [Test]
        public void IntegrationUsesMassAndTickDelta()
        {
            Act(1); Act(2, MagneticPolarity.Negative); Step(Sample(1, 0), Sample(2, 2, mass: 50));
            Assert.That(_motions[0].Velocity.x, Is.EqualTo(80f / 25f * 0.02f).Within(0.00001f));
            Assert.That(_motions[1].Velocity.x, Is.EqualTo(-80f / 50f * 0.02f).Within(0.00001f));
        }
        [Test]
        public void CoincidentBodiesDoNotProduceNanOrRandomDirection()
        {
            Act(1); Act(2); Step(Sample(1, 0), Sample(2, 0));
            Assert.That(_motions.All(m => m.Force == Vector3.zero && m.Velocity == Vector3.zero), Is.True);
        }
        [Test]
        public void UnchargedObjectsNeitherEmitForceNorHaveTheirVelocityClamped()
        {
            Act(1); Step(Sample(1, 0), Sample(2, 1, 100));
            Assert.That(_motions.Count, Is.EqualTo(1)); Assert.That(_motions[0].Force, Is.EqualTo(Vector3.zero));
        }
        [Test]
        public void Step_DeduplicatesTickAndRejectsPastTick()
        {
            Act(1); Step(Sample(1, 0));
            Assert.That(_rules.Step(_tick, 0.02f, new[] { Sample(1, 0) }, FarAnchor, MagneticPolarity.Positive, _motions), Is.False);
            Assert.That(_motions, Is.Empty);
            Assert.That(_rules.Step(_tick - 1, 0.02f, new[] { Sample(1, 0) }, FarAnchor, MagneticPolarity.Positive, _motions), Is.False);
        }
        [Test]
        public void BodyInputOrderDoesNotChangeAccumulationOrOutputOrder()
        {
            Act(1); Act(2, MagneticPolarity.Negative); Act(3);
            var bodies = new[] { Sample(1, 0), Sample(2, 2), Sample(3, 3) };
            _rules.Step(++_tick, 0.02f, bodies, FarAnchor, MagneticPolarity.Positive, _motions);
            var expected = _motions.ToArray();
            Array.Reverse(bodies);
            _rules.Step(++_tick, 0.02f, bodies, FarAnchor, MagneticPolarity.Positive, _motions);
            for (int i = 0; i < expected.Length; ++i)
            { Assert.That(_motions[i].Id, Is.EqualTo(expected[i].Id)); Assert.That(_motions[i].Velocity, Is.EqualTo(expected[i].Velocity)); }
        }
        [TestCase(MagneticPolarity.Positive)] [TestCase(MagneticPolarity.Negative)]
        public void TwoChargesPerSignAreSharedByPlayersAndLimitHasHudMessage(MagneticPolarity sign)
        {
            Assert.That(Act(1, sign, player: 1), Is.EqualTo(MagneticReason.Accepted));
            Assert.That(Act(2, sign, player: 2), Is.EqualTo(MagneticReason.Accepted));
            Assert.That(Act(3, sign, player: 1), Is.EqualTo(MagneticReason.ChargeLimit));
            Assert.That(Act(3, sign, player: 2), Is.EqualTo(MagneticReason.ChargeLimit));
            Assert.That(MagnetismHudView.Message(MagneticReason.ChargeLimit), Does.Contain("equipo"));
            Assert.That(sign == MagneticPolarity.Positive ? _rules.State.Positive : _rules.State.Negative, Is.EqualTo(2));
        }
        [Test]
        public void EitherPlayerCanUseBothSignsAndRemoveTheOtherPlayersCharge()
        {
            Act(1, player: 1); Act(2, MagneticPolarity.Negative, player: 1);
            Act(3, player: 2); Act(4, MagneticPolarity.Negative, player: 2);
            Assert.That(_rules.State.Positive, Is.EqualTo(2)); Assert.That(_rules.State.Negative, Is.EqualTo(2));
            Assert.That(Act(1, action: MagneticAction.Remove, player: 2), Is.EqualTo(MagneticReason.Accepted));
            Assert.That(Act(5), Is.EqualTo(MagneticReason.Accepted));
        }
        [Test]
        public void ChangingSignIsAtomicAndDoesNotLoseOldChargeWhenNewSignIsFull()
        {
            Act(1); Act(2, MagneticPolarity.Negative); Act(3, MagneticPolarity.Negative);
            Assert.That(Act(1, MagneticPolarity.Negative), Is.EqualTo(MagneticReason.ChargeLimit));
            Assert.That(_rules.Polarity(1), Is.EqualTo(MagneticPolarity.Positive));
            Act(2, action: MagneticAction.Remove);
            Assert.That(Act(1, MagneticPolarity.Negative), Is.EqualTo(MagneticReason.Accepted));
            Assert.That(_rules.State.Positive, Is.Zero); Assert.That(_rules.State.Negative, Is.EqualTo(2));
        }
        [Test]
        public void SameSignDoesNotToggleOrSpendAnExtraSlot()
        {
            Act(1); Assert.That(Act(1), Is.EqualTo(MagneticReason.AlreadyCharged));
            Assert.That(_rules.State.Positive, Is.EqualTo(1));
            Assert.That(Act(1, action: MagneticAction.Remove), Is.EqualTo(MagneticReason.Accepted));
            Assert.That(Act(1, action: MagneticAction.Remove), Is.EqualTo(MagneticReason.NotCharged));
        }
        [Test]
        public void HostSimultaneousShotsUsePlayerIdOrderRegardlessOfCallbackOrder()
        {
            foreach (bool reversed in new[] { false, true })
            {
                SetUp(); Act(1);
                var commands = new[] { new MagneticCommand(2, 1, 3, MagneticAction.Charge), new MagneticCommand(1, 2, 2, MagneticAction.Charge) };
                if (reversed) Array.Reverse(commands);
                _rules.ResolveBatch(++_tick, commands, _available, _results);
                Assert.That(_results[0].Command.Player, Is.EqualTo(1));
                Assert.That(_results[0].Reason, Is.EqualTo(MagneticReason.Accepted));
                Assert.That(_results[1].Reason, Is.EqualTo(MagneticReason.ChargeLimit));
                Assert.That(_rules.Polarity(2), Is.EqualTo(MagneticPolarity.Positive));
                Assert.That(_rules.Polarity(3), Is.EqualTo(MagneticPolarity.None));
            }
        }
        [Test]
        public void HostConflictingSignsOnSameBodyHaveDeterministicFinalSign()
        {
            _rules.ResolveBatch(++_tick, new[] { new MagneticCommand(2, 1, 1, MagneticAction.Charge, MagneticPolarity.Negative),
                new MagneticCommand(1, 1, 1, MagneticAction.Charge) }, _available, _results);
            Assert.That(_rules.Polarity(1), Is.EqualTo(MagneticPolarity.Negative));
            Assert.That(_rules.State.Positive, Is.Zero); Assert.That(_rules.State.Negative, Is.EqualTo(1));
        }
        [Test]
        public void ResetWinsOverShotsInSameTickAndConsumesTheirSequences()
        {
            Act(1);
            _rules.ResolveBatch(++_tick, new[] { new MagneticCommand(1, 2, 2, MagneticAction.Charge),
                new MagneticCommand(2, 1, 0, MagneticAction.Reset) }, _available, _results);
            Assert.That(_results[0].Reason, Is.EqualTo(MagneticReason.ResetInProgress));
            Assert.That(_rules.State.Positive, Is.Zero);
            _rules.ResolveBatch(++_tick, new[] { new MagneticCommand(1, 2, 2, MagneticAction.Charge) }, _available, _results);
            Assert.That(_results.Single().Reason, Is.EqualTo(MagneticReason.Duplicate));
            _sequence = 2; // el comando simultáneo de arriba ya consumió la secuencia 2
            Assert.That(Act(2), Is.EqualTo(MagneticReason.Accepted));
        }
        [Test]
        public void RejectedCommandsAreDeduplicatedAndClosedBatchCannotBeReopened()
        {
            Assert.That(Act(99), Is.EqualTo(MagneticReason.NotMetal));
            _rules.ResolveBatch(++_tick, new[] { new MagneticCommand(1, _sequence, 1, MagneticAction.Charge) }, _available, _results);
            Assert.That(_results.Single().Reason, Is.EqualTo(MagneticReason.Duplicate));
            _rules.ResolveBatch(_tick, new[] { new MagneticCommand(2, 1, 2, MagneticAction.Charge) }, _available, _results);
            Assert.That(_results.Single().Reason, Is.EqualTo(MagneticReason.Duplicate));
        }
        [TestCase(MagneticPolarity.Positive, 0.1f, 0f, false)]
        [TestCase(MagneticPolarity.Negative, 0.1f, 0f, true)]
        [TestCase(MagneticPolarity.Negative, 0.3f, 0f, false)]
        [TestCase(MagneticPolarity.Negative, 0.1f, 6f, false)]
        public void MechanismCapturesOnlyOppositeChargeWithinRadiusAndSpeed(MagneticPolarity sign, float distance, float speed, bool active)
        {
            Act(1, sign);
            _rules.Step(++_tick, 0.02f, new[] { Sample(1, distance, speed) }, Vector3.zero, MagneticPolarity.Positive, _motions);
            Assert.That(_rules.State.MechanismActive, Is.EqualTo(active));
            if (active) Assert.That(_motions.Single().Velocity, Is.EqualTo(Vector3.zero));
        }
        [TestCase(MagneticAction.Remove)] [TestCase(MagneticAction.Reset)] [TestCase(MagneticAction.Charge)]
        public void MechanismCanBeReleasedByRemovalResetOrChangingSign(MagneticAction action)
        {
            Act(1, MagneticPolarity.Negative);
            _rules.Step(++_tick, 0.02f, new[] { Sample(1, 0) }, Vector3.zero, MagneticPolarity.Positive, _motions);
            Assert.That(_rules.State.MechanismActive, Is.True);
            Act(1, MagneticPolarity.Positive, action);
            Assert.That(_rules.State.MechanismActive, Is.False);
        }
        [Test]
        public void SimultaneousCaptureChoosesLowestBodyIdAndPersistsWithoutExpiration()
        {
            Act(1, MagneticPolarity.Negative); Act(2, MagneticPolarity.Negative);
            _rules.Step(++_tick, 0.02f, new[] { Sample(2, 0.1f), Sample(1, -0.1f) }, Vector3.zero, MagneticPolarity.Positive, _motions);
            Assert.That(_rules.State.LatchedBody, Is.EqualTo(1));
            _rules.Step(_tick + 1000000, 0.02f, new[] { Sample(1, 0), Sample(2, 3) }, Vector3.zero, MagneticPolarity.Positive, _motions);
            Assert.That(_rules.State.LatchedBody, Is.EqualTo(1)); Assert.That(_rules.State.Negative, Is.EqualTo(2));
        }
        [Test]
        public void MissingBodyReleasesChargeSlotAndMechanism()
        {
            Act(1, MagneticPolarity.Negative);
            _rules.Step(++_tick, 0.02f, new[] { Sample(1, 0) }, Vector3.zero, MagneticPolarity.Positive, _motions);
            Step();
            Assert.That(_rules.State.MechanismActive, Is.False); Assert.That(_rules.State.Negative, Is.Zero);
        }
        [Test]
        public void OccupiedDockPoseCanVetoCaptureWithoutSuppressingAttraction()
        {
            Act(1, MagneticPolarity.Negative);
            _rules.Step(++_tick, 0.02f, new[] { Sample(1, 0.1f) }, Vector3.zero, MagneticPolarity.Positive,
                _motions, new HashSet<int>());
            Assert.That(_rules.State.MechanismActive, Is.False);
            Assert.That(_motions[0].Force.x, Is.LessThan(0));
        }
        [TestCase(0f)] [TestCase(-1f)] [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)]
        public void InvalidStepDoesNotConsumeTick(float delta)
        {
            Assert.That(_rules.Step(20, delta, Array.Empty<MagneticBodySample>(), Vector3.zero, MagneticPolarity.Positive, _motions), Is.False);
            Assert.That(_rules.Step(20, 0.02f, Array.Empty<MagneticBodySample>(), Vector3.zero, MagneticPolarity.Positive, _motions), Is.True);
        }
        [Test]
        public void DuplicateBodyIdsAreRejectedBeforeConsumingStep()
        {
            Assert.Throws<ArgumentException>(() => _rules.Step(1, 0.02f, new[] { Sample(1, 0), Sample(1, 1) }, FarAnchor, MagneticPolarity.Positive, _motions));
            Assert.That(_rules.Step(1, 0.02f, new[] { Sample(1, 0) }, FarAnchor, MagneticPolarity.Positive, _motions), Is.True);
            Assert.Throws<ArgumentException>(() => new MagnetismRules(default));
        }
        [Test]
        public void AbilitySelectionIsUnavailableByDefaultAndOptOutReturnsToPush()
        {
            var selection = new AbilitySelection();
            selection.SelectMagnetism(); Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Push));
            selection.SetMagnetismAvailable(true); selection.SelectMagnetism();
            Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Magnetism));
            selection.SelectNext(); Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Gravity));
            selection.SelectPrevious(); Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Push));
            selection.SelectMagnetism(); selection.SetMagnetismAvailable(false);
            Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Push));
        }
    }
}
