using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class EnergyAbilityAdmissionTests
    {
        [Test]
        public void MagneticSignChangesCostButSameStateRemovalResetAndLimitsAreFree()
        {
            var scope = D058EnergyTestData.Scope(); var energy = D058EnergyTestData.Player();
            var budget = new AbilityEconomyRules(scope, D058EnergyTestData.Settings); budget.Register(energy); scope.BindBudget(budget);
            var rules = new MagnetismRules(new MagnetismSettings(10, 10, 100, 150, 5, 1, .2f, 5)) { Budget = budget };
            var results = new List<MagneticResolution>(); var available = new HashSet<int> { 1, 2 };
            MagneticReason Act(ulong tick, int target, MagneticPolarity sign, MagneticAction action = MagneticAction.Charge)
            {
                rules.ResolveBatch(tick, new[] { new MagneticCommand(1, tick, target, action, sign,
                    D058EnergyTestData.Context(scope, tick)) }, available, results); return results[0].Reason;
            }
            Assert.That(Act(1, 1, MagneticPolarity.Positive), Is.EqualTo(MagneticReason.Accepted));
            Assert.That(Act(2, 1, MagneticPolarity.Positive), Is.EqualTo(MagneticReason.AlreadyCharged));
            Assert.That(Act(3, 2, MagneticPolarity.Positive), Is.EqualTo(MagneticReason.ChargeLimit));
            Assert.That(energy.Resources.Energy, Is.EqualTo(85));
            Assert.That(Act(4, 1, MagneticPolarity.Negative), Is.EqualTo(MagneticReason.Accepted));
            Assert.That(energy.Resources.Energy, Is.EqualTo(70));
            Assert.That(Act(5, 1, MagneticPolarity.None, MagneticAction.Remove), Is.EqualTo(MagneticReason.Accepted));
            Assert.That(Act(6, 0, MagneticPolarity.None, MagneticAction.Reset), Is.EqualTo(MagneticReason.Accepted));
            Assert.That(energy.Resources.Energy, Is.EqualTo(70));
        }
        [Test]
        public void MagneticInsufficientBudgetNeverChangesTheTarget()
        {
            var scope = D058EnergyTestData.Scope(); var energy = D058EnergyTestData.Player(initial: 14);
            var budget = new AbilityEconomyRules(scope, D058EnergyTestData.Settings); budget.Register(energy); scope.BindBudget(budget);
            var rules = new MagnetismRules(new MagnetismSettings(10, 10, 100, 150, 5, 2, .2f, 5)) { Budget = budget };
            var results = new List<MagneticResolution>();
            rules.ResolveBatch(1, new[] { new MagneticCommand(1, 1, 1, MagneticAction.Charge, context: D058EnergyTestData.Context(scope, 1)) },
                new HashSet<int> { 1 }, results);
            Assert.That(results[0].Reason, Is.EqualTo(MagneticReason.InsufficientResource));
            Assert.That(rules.Polarity(1), Is.EqualTo(MagneticPolarity.None)); Assert.That(energy.Resources.Energy, Is.EqualTo(14));
        }
        [Test]
        public void AdhesionCostsOnceAndImmunityRejectsWithoutAnotherCharge()
        {
            var scope = D058EnergyTestData.Scope(); var energy = D058EnergyTestData.Player();
            var budget = new AbilityEconomyRules(scope, D058EnergyTestData.Settings); budget.Register(energy); scope.BindBudget(budget);
            var rules = new MagnetismRules(new MagnetismSettings(10, 10, 100, 150, 5, 2, .2f, 5)) { Budget = budget };
            rules.RegisterSentinel(1, .1f, 2); var results = new List<MagneticResolution>();
            for (ulong tick = 1; tick <= 2; ++tick)
            {
                rules.AdvanceAdhesions(tick, .02f);
                rules.ResolveBatch(tick, new[] { new MagneticCommand(1, tick, 1, MagneticAction.Charge, context: D058EnergyTestData.Context(scope, tick)) },
                    new HashSet<int> { 1 }, results);
            }
            Assert.That(results[0].Reason, Is.Not.EqualTo(MagneticReason.Accepted));
            Assert.That(energy.Resources.Energy, Is.EqualTo(85));
        }
        [TestCase(0)] [TestCase(25)]
        public void WindInsufficientCooldownAndActiveTicksNeverDoubleCharge(int initial)
        {
            var scope = D058EnergyTestData.Scope(); var energy = D058EnergyTestData.Player(initial: initial);
            var budget = new AbilityEconomyRules(scope, D058EnergyTestData.Settings); budget.Register(energy); scope.BindBudget(budget);
            var rules = new WindRules(new WindSettings(10, 80, 8, 3, 4, 16, 6, 1, 2, "<Keyboard>/5")) { Budget = budget };
            rules.SetPlayerGeneration(1, 1); var results = new List<WindResolution>(); var motions = new List<WindMotion>();
            var body = new[] { new WindBodySample(1, 1, Vector3.zero, 25) };
            WindCommand Command(ulong sequence) => new WindCommand(1, sequence, 1, 1, 1, 1, Vector3.right,
                context: D058EnergyTestData.Context(scope, sequence));
            Assert.That(rules.Step(1, .02f, new[] { Command(1) }, body, results, motions), Is.True);
            Assert.That(results[0].Reason, Is.EqualTo(initial == 0 ? WindReason.InsufficientResource : WindReason.Accepted));
            Assert.That(energy.Resources.Energy, Is.Zero);
            rules.Step(2, .02f, new[] { Command(2) }, body, results, motions);
            Assert.That(results[0].Reason, Is.EqualTo(initial == 0 ? WindReason.InsufficientResource : WindReason.Cooldown));
            rules.Step(3, .02f, new WindCommand[0], body, results, motions);
            Assert.That(energy.Resources.Energy, Is.Zero); Assert.That(rules.Currents.Length, Is.EqualTo(initial == 0 ? 0 : 1));
        }
        [Test]
        public void RegenerationCeilingPaysAllRequiredTwoActionCombinations()
        {
            foreach (var pair in new[] { new[] { AbilityKind.Gravity, AbilityKind.Push }, new[] { AbilityKind.Gravity, AbilityKind.Magnetism },
                new[] { AbilityKind.Magnetism, AbilityKind.Wind } })
            {
                var scope = D058EnergyTestData.Scope(); var energy = D058EnergyTestData.Player(initial: 0);
                var budget = new AbilityEconomyRules(scope, D058EnergyTestData.Settings); budget.Register(energy); scope.BindBudget(budget);
                energy.Advance(0, true); energy.Advance(8, true);
                ulong sequence = 0;
                foreach (var ability in pair)
                {
                    Assert.That(budget.TryReserve(D058EnergyTestData.Context(scope, ++sequence), ability, out var reservation), Is.True);
                    budget.Commit(reservation);
                }
                Assert.That(energy.Resources.Energy, Is.GreaterThanOrEqualTo(0));
            }
        }
    }
}
