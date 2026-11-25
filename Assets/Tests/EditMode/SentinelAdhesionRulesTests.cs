using System;
using System.Collections.Generic;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;

namespace Fracture.Tests.EditMode
{
    /// <summary>Regresión D-045 completa con ambos perfiles. Las muestras no requieren PhysX, NavMesh ni Runner.</summary>
    [TestFixture(false), TestFixture(true)]
    public sealed class SentinelAdhesionRulesTests
    {
        private readonly bool _guardian;
        public SentinelAdhesionRulesTests(bool guardian) => _guardian = guardian;
        private MagnetismRules _rules;
        private ulong _sequence;
        private readonly HashSet<int> _available = new HashSet<int> { 1, 2, 3, 10, 11 };
        private readonly List<MagneticResolution> _results = new List<MagneticResolution>();
        private readonly List<MagneticMotion> _motions = new List<MagneticMotion>();
        private MagnetismRules World()
        {
            var world = new MagnetismRules(new MagnetismSettings(10, 8, 300, 450, 6, 2, .65f, 6), true);
            var data = _guardian ? AssetDatabase.LoadAssetAtPath<SentinelData>("Assets/_SO/AI/SentinelData_Guardian.asset") : null;
            float seconds = _guardian ? data.AdhesionSeconds : 4;
            float immunity = _guardian ? data.AdhesionImmunitySeconds : 2;
            world.RegisterSentinel(10, seconds, immunity); world.RegisterSentinel(11, 4, 2);
            return world;
        }
        [SetUp] public void SetUp() { _rules = World(); _sequence = 0; }
        private MagneticReason Act(ulong tick, int target = 10, MagneticPolarity sign = MagneticPolarity.Positive,
            MagneticAction action = MagneticAction.Charge, int player = 1, float delta = .02f)
        {
            _rules.AdvanceAdhesions(tick, delta);
            _rules.ResolveBatch(tick, new[] { new MagneticCommand(player, ++_sequence, target, action, sign) }, _available, _results);
            return _results[0].Reason;
        }
        [TestCase(MagneticPolarity.Positive)] [TestCase(MagneticPolarity.Negative)]
        public void SentinelAndBoxUseSameTeamSlotsAndReleaseOnlyTheirOwnSign(MagneticPolarity sign)
        {
            Assert.That(Act(1, 1, sign), Is.EqualTo(MagneticReason.Accepted));
            Assert.That(Act(2, 10, sign, player: 2), Is.EqualTo(MagneticReason.Accepted));
            Assert.That(Act(3, 2, sign), Is.EqualTo(MagneticReason.ChargeLimit));
            Assert.That(Act(4, 11, sign), Is.EqualTo(MagneticReason.ChargeLimit));
            var opposite = sign == MagneticPolarity.Positive ? MagneticPolarity.Negative : MagneticPolarity.Positive;
            Assert.That(Act(5, 11, opposite), Is.EqualTo(MagneticReason.Accepted));
            Assert.That(_rules.State.Positive, Is.EqualTo(sign == MagneticPolarity.Positive ? 2 : 1));
            Assert.That(_rules.State.Negative, Is.EqualTo(sign == MagneticPolarity.Negative ? 2 : 1));
            Assert.That(Act(6, action: MagneticAction.Remove, player: 2), Is.EqualTo(MagneticReason.Accepted));
            Assert.That(_rules.Polarity(1), Is.EqualTo(sign)); Assert.That(_rules.Polarity(11), Is.EqualTo(opposite));
            Assert.That(Act(7, 2, sign), Is.EqualTo(MagneticReason.Accepted));
        }
        [TestCase(MagneticPolarity.Positive)] [TestCase(MagneticPolarity.Negative)]
        public void FullBoxesRejectSentinelWithoutArmingTimer(MagneticPolarity sign)
        {
            Act(1, 1, sign); Act(2, 2, sign);
            Assert.That(Act(3, 10, sign), Is.EqualTo(MagneticReason.ChargeLimit));
            Assert.That(_rules.Adhesion(10).ExpiresTick, Is.Zero);
            Assert.That(_rules.Adhesion(10).IsAdhered, Is.False);
        }
        [TestCase(.02f, 200ul, 100ul)] [TestCase(.04f, 100ul, 50ul)] [TestCase(.03f, 134ul, 67ul)]
        public void ExpiryAndImmunityUseExactTickBoundaries(float delta, ulong duration, ulong immunity)
        {
            Assert.That(Act(7, delta: delta), Is.EqualTo(MagneticReason.Accepted));
            Assert.That(_rules.Adhesion(10).ExpiresTick, Is.EqualTo(7 + duration));
            _rules.AdvanceAdhesions(7 + duration - 1, delta);
            Assert.That(_rules.Adhesion(10).IsAdhered, Is.True);
            _rules.AdvanceAdhesions(7 + duration, delta);
            Assert.That(_rules.Adhesion(10).IsAdhered, Is.False); Assert.That(_rules.State.Positive, Is.Zero);
            Assert.That(_rules.Adhesion(10).IsNeutralized, Is.False);
            Assert.That(Act(7 + duration + immunity - 1, delta: delta), Is.EqualTo(MagneticReason.AdhesionImmune));
            Assert.That(Act(7 + duration + immunity, delta: delta), Is.EqualTo(MagneticReason.Accepted));
        }
        [TestCase(MagneticPolarity.Positive)] [TestCase(MagneticPolarity.Negative)]
        public void AnyRepeatedPolarityNeverRefreshesOrChangesActiveAdhesion(MagneticPolarity sign)
        {
            Act(1); ulong end = _rules.Adhesion(10).ExpiresTick;
            for (ulong tick = 2; tick < end; ++tick)
                Assert.That(Act(tick, sign: sign, player: 2), Is.EqualTo(MagneticReason.AlreadyCharged));
            Assert.That(_rules.Adhesion(10).ExpiresTick, Is.EqualTo(end));
            Assert.That(_rules.Polarity(10), Is.EqualTo(MagneticPolarity.Positive));
            _rules.AdvanceAdhesions(end, .02f);
            Assert.That(_rules.State.Positive, Is.Zero);
        }
        [TestCase(AdhesionRelease.Push)] [TestCase(AdhesionRelease.Gravity)] [TestCase(AdhesionRelease.Unavailable)]
        public void InterventionReleasesQuotaImmediatelyAndStartsImmunityAtCurrentStep(AdhesionRelease reason)
        {
            Act(1); _rules.CancelAdhesion(10, reason);
            Assert.That(_rules.State.Positive, Is.Zero); Assert.That(_rules.Adhesion(10).IsAdhered, Is.False);
            Assert.That(Act(20), Is.EqualTo(MagneticReason.AdhesionImmune));
            Assert.That(_rules.Adhesion(10).ImmuneUntilTick, Is.EqualTo(120));
            Assert.That(Act(119), Is.EqualTo(MagneticReason.AdhesionImmune));
            Assert.That(Act(120), Is.EqualTo(MagneticReason.Accepted));
        }
        [Test]
        public void ExplicitRemovalStartsImmunityAndDoesNotLetOtherPlayerReapplyNextTick()
        {
            Act(1); Assert.That(Act(20, action: MagneticAction.Remove), Is.EqualTo(MagneticReason.Accepted));
            Assert.That(Act(21, player: 2), Is.EqualTo(MagneticReason.AdhesionImmune));
            Assert.That(Act(120, player: 2), Is.EqualTo(MagneticReason.Accepted));
        }
        [TestCase(NeutralizationCause.Impact)] [TestCase(NeutralizationCause.Fall)]
        public void EnvironmentalNeutralizationDuringAdhesionWinsAndMagneticResetCannotResurrect(NeutralizationCause cause)
        {
            // La IA suministra evidencia ambiental ya validada (impacto o zona de caída).
            Act(1); Assert.That(_rules.Adhesion(10).IsNeutralized, Is.False, cause.ToString());
            _rules.CancelAdhesion(10, AdhesionRelease.Neutralized);
            Assert.That(_rules.State.Positive, Is.Zero); Assert.That(_rules.Adhesion(10).ExpiresTick, Is.Zero);
            Assert.That(Act(2), Is.EqualTo(MagneticReason.Unavailable));
            _rules.Reset();
            Assert.That(Act(1000), Is.EqualTo(MagneticReason.Unavailable));
        }
        [Test]
        public void MagneticAndCompleteSessionResetClearSlotsTimersAndImmunity()
        {
            Act(1); Act(2, 11, MagneticPolarity.Negative); Act(3, action: MagneticAction.Remove);
            Assert.That(Act(4, action: MagneticAction.Reset), Is.EqualTo(MagneticReason.Accepted));
            Assert.That(_rules.State.Positive + _rules.State.Negative, Is.Zero);
            Assert.That(_rules.Adhesion(10).ImmuneUntilTick + _rules.Adhesion(11).ExpiresTick, Is.Zero);
            Assert.That(Act(5), Is.EqualTo(MagneticReason.Accepted));
            _rules = World(); _sequence = 0; // R completo reconstruye mundo y Centinelas.
            Assert.That(Act(0), Is.EqualTo(MagneticReason.Accepted));
        }
        [Test]
        public void ChargedSentinelCannotAttractBeAttractedOrCaptureEvenWithGravityAtReceiver()
        {
            Act(1, sign: MagneticPolarity.Negative); Act(2, 1);
            _rules.Step(2, .02f, new[] {
                new MagneticBodySample(10, Vector3.zero, Vector3.zero, 25, new GravityEffectState(true, 5, 5), 0),
                new MagneticBodySample(1, Vector3.right, Vector3.zero, 25)
            }, Vector3.zero, MagneticPolarity.Positive, _motions);
            Assert.That(_rules.State.MechanismActive, Is.False); Assert.That(_rules.PairsEvaluated, Is.EqualTo(1));
            Assert.That(_motions.Count, Is.EqualTo(1)); Assert.That(_motions[0].Id, Is.EqualTo(1));
            Assert.That(_motions[0].Force.x, Is.EqualTo(262.5f)); // Solo repulsión de la caja por el anclaje.
            Assert.That(_rules.State.Negative, Is.EqualTo(1));
        }
        [Test]
        public void NoPhysicsSampleRequiredToKeepTimedSlotAlive()
        {
            Act(1);
            _rules.Step(1, .02f, new MagneticBodySample[0], Vector3.zero, MagneticPolarity.Positive, _motions);
            Assert.That(_rules.State.Positive, Is.EqualTo(1));
            _rules.AdvanceAdhesions(201, .02f); Assert.That(_rules.State.Positive, Is.Zero);
        }
        [Test]
        public void ImmobileStateCannotCatchAnOverlappingVisiblePlayer()
        {
            Act(1);
            Assert.That(SentinelCatchRules.CanCatch(SentinelState.Manipulated, 0, 0, true,
                Vector3.zero, Vector3.zero, 1.2f, 1.5f, true), Is.False);
            Assert.That(_rules.Adhesion(10).IsNeutralized, Is.False);
        }
        [Test]
        public void LastTeamSlotIsArbitratedWithBoxesByPlayerAndDuplicatesCannotExtendIt()
        {
            Act(1, 1); _rules.AdvanceAdhesions(2, .02f);
            var commands = new[] { new MagneticCommand(2, 1, 2, MagneticAction.Charge),
                new MagneticCommand(1, 2, 10, MagneticAction.Charge), new MagneticCommand(1, 2, 10, MagneticAction.Charge) };
            _rules.ResolveBatch(2, commands, _available, _results);
            Assert.That(_results[0].Reason, Is.EqualTo(MagneticReason.Accepted));
            Assert.That(_results[1].Reason, Is.EqualTo(MagneticReason.Duplicate));
            Assert.That(_results[2].Reason, Is.EqualTo(MagneticReason.ChargeLimit));
            Assert.That(_rules.Adhesion(10).ExpiresTick, Is.EqualTo(202));
        }
        [Test]
        public void ResetWinsOverSameTickAdhesionRegardlessOfPlayer()
        {
            _rules.AdvanceAdhesions(1, .02f);
            _rules.ResolveBatch(1, new[] { new MagneticCommand(1, 1, 10, MagneticAction.Charge),
                new MagneticCommand(2, 1, 0, MagneticAction.Reset) }, _available, _results);
            Assert.That(_results[0].Reason, Is.EqualTo(MagneticReason.ResetInProgress));
            Assert.That(_rules.State.Positive + _rules.State.Negative, Is.Zero);
        }
        [Test]
        public void MissingSentinelAndRepeatedOldTicksCannotLeakOrExtendSlots()
        {
            Act(1); _rules.UnregisterSentinel(10);
            Assert.That(_rules.State.Positive, Is.Zero);
            _rules.AdvanceAdhesions(1000, .02f); _rules.AdvanceAdhesions(1, .04f);
            Assert.That(_rules.Adhesion(10), Is.Null);
        }
        [Test]
        public void DelayedSampleDoesNotPostponeImmunityFromOriginalExpiry()
        {
            Act(1); _rules.AdvanceAdhesions(400, .02f);
            Assert.That(_rules.Adhesion(10).ImmuneUntilTick, Is.EqualTo(301));
            Assert.That(Act(401), Is.EqualTo(MagneticReason.Accepted));
        }
        [TestCase(0f, 2f)] [TestCase(-1f, 2f)] [TestCase(float.NaN, 2f)] [TestCase(float.PositiveInfinity, 2f)]
        [TestCase(4f, 0f)] [TestCase(4f, -1f)] [TestCase(4f, float.NaN)] [TestCase(4f, float.PositiveInfinity)]
        public void InvalidDurationAndImmunityAreRejected(float seconds, float immunity)
            => Assert.Throws<ArgumentException>(() => new SentinelAdhesionRules(seconds, immunity));
        [TestCase(.02f)] [TestCase(.04f)]
        public void OfflineAndFusionSamplesResolveIdenticalTransitionsSlotsAndTicks(float delta)
        {
            var offline = World(); var fusion = World(); var otherResults = new List<MagneticResolution>();
            for (ulong tick = 0; tick < 700; ++tick)
            {
                offline.AdvanceAdhesions(tick, delta); fusion.AdvanceAdhesions(tick, delta);
                var commands = new List<MagneticCommand>();
                if (tick % 37 == 0) commands.Add(new MagneticCommand(1, tick + 1, 10, MagneticAction.Charge));
                if (tick % 73 == 0) commands.Add(new MagneticCommand(2, tick + 1, 11, MagneticAction.Charge, MagneticPolarity.Negative));
                if (tick == 100) { offline.CancelAdhesion(10, AdhesionRelease.Gravity); fusion.CancelAdhesion(10, AdhesionRelease.Gravity); }
                if (tick == 400) commands.Add(new MagneticCommand(2, tick + 2, 0, MagneticAction.Reset));
                offline.ResolveBatch(tick, commands, _available, _results);
                commands.Reverse(); fusion.ResolveBatch(tick, commands, _available, otherResults);
                for (int i = 0; i < _results.Count; ++i) Assert.That(_results[i].Reason, Is.EqualTo(otherResults[i].Reason));
                Assert.That(offline.State.Positive, Is.EqualTo(fusion.State.Positive));
                Assert.That(offline.State.Negative, Is.EqualTo(fusion.State.Negative));
                foreach (int id in new[] { 10, 11 })
                {
                    Assert.That(offline.Adhesion(id).Polarity, Is.EqualTo(fusion.Adhesion(id).Polarity));
                    Assert.That(offline.Adhesion(id).ExpiresTick, Is.EqualTo(fusion.Adhesion(id).ExpiresTick));
                    Assert.That(offline.Adhesion(id).ImmuneUntilTick, Is.EqualTo(fusion.Adhesion(id).ImmuneUntilTick));
                }
            }
        }
    }
}
