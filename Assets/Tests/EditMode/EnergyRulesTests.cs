using System;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class EnergyRulesTests
    {
        [TestCase(AbilityKind.Push, 90)] [TestCase(AbilityKind.Gravity, 80)]
        [TestCase(AbilityKind.Magnetism, 85)] [TestCase(AbilityKind.Wind, 75)] [TestCase(AbilityKind.BaseShot, 100)]
        public void OnlyCommitSpendsAndEveryRouteHasItsDataCost(AbilityKind ability, int expected)
        {
            var scope = D058EnergyTestData.Scope(); var player = D058EnergyTestData.Player();
            var budget = new AbilityEconomyRules(scope, D058EnergyTestData.Settings); budget.Register(player); scope.BindBudget(budget);
            budget.SetTime(2);
            Assert.That(budget.TryReserve(D058EnergyTestData.Context(scope, 1), ability, out var r), Is.True);
            Assert.That(player.Resources.Energy, Is.EqualTo(100));
            budget.Commit(r); budget.Commit(r); budget.Cancel(r);
            Assert.That(player.Resources.Energy, Is.EqualTo(expected));
            Assert.That(player.Resources.RegenerationAt, Is.EqualTo(ability == AbilityKind.BaseShot ? 0 : 5));
            Assert.That(budget.TryReserve(D058EnergyTestData.Context(scope, 1), ability, out _), Is.False);
        }
        [Test]
        public void CancelReleasesCapacityButNeverReusesASequence()
        {
            var scope = D058EnergyTestData.Scope(); var energy = D058EnergyTestData.Player(initial: 40);
            var budget = new AbilityEconomyRules(scope, D058EnergyTestData.Settings); budget.Register(energy); scope.BindBudget(budget);
            Assert.That(budget.TryReserve(D058EnergyTestData.Context(scope, 1), AbilityKind.Gravity, out var r), Is.True);
            Assert.That(budget.TryReserve(D058EnergyTestData.Context(scope, 2), AbilityKind.Wind, out _), Is.False);
            budget.Cancel(r); budget.Commit(r);
            Assert.That(energy.Resources.Energy, Is.EqualTo(40));
            Assert.That(budget.TryReserve(D058EnergyTestData.Context(scope, 2), AbilityKind.Wind, out _), Is.False);
            Assert.That(budget.TryReserve(D058EnergyTestData.Context(scope, 3), AbilityKind.Wind, out _), Is.True);
        }
        [Test]
        public void InvalidatedOrDownedReservationCannotChargeANewWorldOrLife()
        {
            var scope = D058EnergyTestData.Scope(); var energy = D058EnergyTestData.Player();
            var budget = new AbilityEconomyRules(scope, D058EnergyTestData.Settings); budget.Register(energy); scope.BindBudget(budget);
            var old = D058EnergyTestData.Context(scope, 1);
            Assert.That(budget.TryReserve(old, AbilityKind.Wind, out var r), Is.True);
            scope.InvalidateWorld(2); budget.Commit(r); scope.ResumeAfterRestore();
            Assert.That(energy.Available, Is.EqualTo(100));
            Assert.That(budget.TryReserve(old, AbilityKind.Wind, out _), Is.False);
            Assert.That(budget.TryReserve(D058EnergyTestData.Context(scope, 1), AbilityKind.Push, out r), Is.True);
            energy.Observe(2, false); budget.Commit(r);
            Assert.That(energy.Resources.Energy, Is.EqualTo(100)); Assert.That(energy.Available, Is.EqualTo(100));
        }
        [Test]
        public void RegenerationIntegratesTimeAndStopsAtForty()
        {
            var a = D058EnergyTestData.Player(initial: 0); var b = D058EnergyTestData.Player(initial: 0);
            a.Restore(0, 3, 0); b.Restore(0, 3, 0);
            a.Advance(0, true); b.Advance(0, true);
            a.Advance(7, true);
            for (int i = 1; i <= 700; ++i) b.Advance(i / 100d, true);
            Assert.That(a.Resources.Energy, Is.EqualTo(20).Within(.0001));
            Assert.That(a.Resources.Energy, Is.EqualTo(b.Resources.Energy).Within(.0001));
            a.Advance(100, true); Assert.That(a.Resources.Energy, Is.EqualTo(40));
        }
        [Test]
        public void DowningLoadingVictoryAndRecoverySuspendRegenerationWithoutCatchup()
        {
            var energy = D058EnergyTestData.Player(initial: 0); energy.Advance(0, true);
            energy.Observe(2, false); energy.Advance(100, false);
            energy.Observe(3, true); energy.Advance(100, true);
            Assert.That(energy.Resources.Energy, Is.Zero);
            energy.Advance(101, true); Assert.That(energy.Resources.Energy, Is.EqualTo(5));
            energy.Advance(102, false); energy.Advance(200, true);
            Assert.That(energy.Resources.Energy, Is.EqualTo(5));
            energy.Advance(201, true); Assert.That(energy.Resources.Energy, Is.EqualTo(10));
        }
        [Test]
        public void SuspendingEnergyForLoadingOrVictoryDoesNotOverwriteHealth()
        {
            var energy = D058EnergyTestData.Player(initial: 10);
            energy.Observe(1, false, health: 1);
            Assert.That(energy.Resources.Health, Is.EqualTo(1)); Assert.That(energy.IsEnergyActive, Is.False);
            energy.Advance(10, true); Assert.That(energy.Resources.Energy, Is.EqualTo(10));
        }
        private sealed class Costs : IAbilityCostResolver
        {
            public float Factor = .8f;
            public bool TryCost(in CampaignActionContext context, AbilityKind ability, float baseCost, out float cost)
            { cost = baseCost * Factor; return true; }
        }
        [Test]
        public void B3CostIsCapturedWhenReservedAndNeverRecalculatedOnCommit()
        {
            var scope = D058EnergyTestData.Scope(); var energy = D058EnergyTestData.Player(); var costs = new Costs();
            var budget = new AbilityEconomyRules(scope, D058EnergyTestData.Settings) { CostResolver = costs };
            budget.Register(energy); scope.BindBudget(budget);
            Assert.That(budget.TryReserve(D058EnergyTestData.Context(scope, 1), AbilityKind.Wind, out var r), Is.True);
            costs.Factor = 1; budget.Commit(r);
            Assert.That(energy.Resources.Energy, Is.EqualTo(80));
        }
        [Test]
        public void TwoPlayersCanReserveTheSameSequenceWithPersonalBudgets()
        {
            var scope = D058EnergyTestData.Scope(); var a = D058EnergyTestData.Player(); var b = D058EnergyTestData.Player(2);
            var budget = new AbilityEconomyRules(scope, D058EnergyTestData.Settings); budget.Register(a); budget.Register(b); scope.BindBudget(budget);
            Assert.That(budget.TryReserve(D058EnergyTestData.Context(scope, 1), AbilityKind.Gravity, out var ra), Is.True);
            Assert.That(budget.TryReserve(D058EnergyTestData.Context(scope, 1, 2), AbilityKind.Wind, out var rb), Is.True);
            budget.Commit(rb); budget.Commit(ra);
            Assert.That(a.Resources.Energy, Is.EqualTo(80)); Assert.That(b.Resources.Energy, Is.EqualTo(75));
        }
        [Test]
        public void MissingEnergyNeverInstallsEconomyAndDefaultBudgetStaysFree()
        {
            foreach (var scope in new[] { D058EnergyTestData.Scope(CampaignSystems.None), new CampaignRuntimePorts(CampaignFeatureProfile.Legacy, 58) })
            {
                Assert.Throws<ArgumentException>(() => new AbilityEconomyRules(scope, D058EnergyTestData.Settings));
                Assert.That(scope.Budget.TryReserve(D058EnergyTestData.Context(scope, 1), AbilityKind.Wind, out _), Is.True);
            }
        }
        [Test]
        public void SettingsRejectABudgetThatCouldBlockTheMandatoryCombinations()
        {
            Assert.Throws<ArgumentException>(() => new EnergySettings(100, 100, 10, 20, 15, 25, 25, 20, 3, 5, 39, 20));
        }
    }
}
