using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class D058EnergyAdmissionTests
    {
        [TestCase(false)] [TestCase(true)]
        public void OldCompletionsCannotReleaseOrChargeNewReservationsWithTheSameSequence(bool reverse)
        {
            var scope = D058EnergyTestData.Scope();
            var first = D058EnergyTestData.Player(initial: 40); var second = D058EnergyTestData.Player(2, 40);
            var budget = new AbilityEconomyRules(scope, D058EnergyTestData.Settings);
            budget.Register(first); budget.Register(second); scope.BindBudget(budget);
            Assert.That(budget.TryReserve(D058EnergyTestData.Context(scope, 1), AbilityKind.Gravity, out var oldFirst), Is.True);
            Assert.That(budget.TryReserve(D058EnergyTestData.Context(scope, 1, 2), AbilityKind.Wind, out var oldSecond), Is.True);
            scope.InvalidateWorld(2);
            first.Restore(40, 3, 10); second.Restore(40, 3, 10);
            scope.ResumeAfterRestore(); budget.SetTime(10);
            Assert.That(budget.TryReserve(D058EnergyTestData.Context(scope, 1), AbilityKind.Gravity, out var freshFirst), Is.True);
            Assert.That(budget.TryReserve(D058EnergyTestData.Context(scope, 1, 2), AbilityKind.Wind, out var freshSecond), Is.True);
            if (reverse) { budget.Cancel(oldSecond); budget.Commit(oldFirst); }
            else { budget.Cancel(oldFirst); budget.Commit(oldSecond); }
            Assert.That(first.Available, Is.EqualTo(20)); Assert.That(second.Available, Is.EqualTo(15));
            Assert.That(first.Resources.Energy, Is.EqualTo(40)); Assert.That(second.Resources.Energy, Is.EqualTo(40));
            budget.Commit(freshSecond); budget.Commit(freshFirst);
            budget.Commit(oldFirst); budget.Cancel(oldSecond);
            Assert.That(first.Resources.Energy, Is.EqualTo(20)); Assert.That(second.Resources.Energy, Is.EqualTo(15));
            Assert.That(first.Resources.RegenerationAt, Is.EqualTo(13));
            Assert.That(second.Resources.RegenerationAt, Is.EqualTo(13));
            scope.Close();
        }

        [Test]
        public void ThirdPartAssemblyCannotRetroactivelyDiscountTheActionAlreadyReserved()
        {
            var scope = D058EnergyTestData.Scope(CampaignSystems.BossPermissions | CampaignSystems.Energy | CampaignSystems.Equipment);
            var catalog = D058EquipmentTestData.Catalog();
            using (var equipment = new EquipmentRules(scope, catalog, new WeaponProfile(.8f), LevelId.N1))
            {
                var player = new PlayerId(1); equipment.ObservePlayer(player, 2, 7, true);
                var energy = new EnergyRules(player, 2, D058EnergyTestData.Settings); energy.Observe(2, true);
                var budget = new AbilityEconomyRules(scope, D058EnergyTestData.Settings) { CostResolver = equipment };
                budget.Register(energy); scope.BindBudget(budget);
                for (ulong i = 1; i <= 2; ++i)
                    Assert.That(equipment.Collect(scope.Context(new CommandId(player, i, 7), new EntityId(1000 + i), 1)),
                        Is.EqualTo(WeaponPickupResult.Accepted));
                var action = scope.Context(new CommandId(player, 1, 2));
                Assert.That(equipment.TrySelect(action, AbilityKind.Gravity, MagneticPolarity.None), Is.True);
                Assert.That(budget.TryReserve(action, AbilityKind.Gravity, out var beforeAssembly), Is.True);
                Assert.That(energy.Available, Is.EqualTo(80));
                Assert.That(equipment.Collect(scope.Context(new CommandId(player, 3, 7), new EntityId(1003), 1)),
                    Is.EqualTo(WeaponPickupResult.Accepted));
                Assert.That(equipment.TrySelect(scope.Context(new CommandId(player, 2, 2)), AbilityKind.Gravity,
                    MagneticPolarity.None, 1), Is.True);
                Assert.That(equipment.SelectionFor(player).Selection.Weapon, Is.EqualTo(WeaponKind.KineticGravity));
                Assert.That(budget.TryReserve(scope.Context(new CommandId(player, 2, 2)), AbilityKind.Gravity, out var afterAssembly), Is.True);
                budget.Commit(afterAssembly); budget.Commit(beforeAssembly);
                Assert.That(energy.Resources.Energy, Is.EqualTo(64)); // 20 antes de la tercera parte + 16 después.
                Assert.That(energy.Available, Is.EqualTo(64));
            }
            scope.Close();
        }

        [Test]
        public void RemovingAndReconnectingARoleCannotCompleteItsPreviousReservationAgainstTheReplacement()
        {
            var scope = D058EnergyTestData.Scope(); var old = D058EnergyTestData.Player(2, 40);
            var budget = new AbilityEconomyRules(scope, D058EnergyTestData.Settings); budget.Register(old); scope.BindBudget(budget);
            Assert.That(budget.TryReserve(D058EnergyTestData.Context(scope, 1, 2), AbilityKind.Wind, out var previous), Is.True);
            budget.Remove(old.Player);
            var replacement = new EnergyRules(old.Player, 2, D058EnergyTestData.Settings, 40); replacement.Observe(2, true);
            budget.Register(replacement);
            Assert.That(budget.TryReserve(D058EnergyTestData.Context(scope, 1, 2, 2), AbilityKind.Wind, out var current), Is.True);
            budget.Commit(previous); budget.Cancel(previous);
            Assert.That(replacement.Available, Is.EqualTo(15)); Assert.That(old.Available, Is.EqualTo(40));
            budget.Commit(current); Assert.That(replacement.Resources.Energy, Is.EqualTo(15));
            Assert.That(old.Resources.Energy, Is.EqualTo(40)); scope.Close();
        }

        [Test]
        public void RepeatedWorldRestoresKeepRewardConsumptionAndRejectPreviousCapsuleIntents()
        {
            var scope = D058EnergyTestData.Scope(); var energy = D058EnergyTestData.Player(initial: 40);
            var world = new EnergyPickupRules(scope, D058EnergyTestData.Settings, D058EnergyTestData.Catalog);
            world.Register(energy);
            var rewarded = new EntityId(9);
            var old = new System.Collections.Generic.List<CampaignActionContext>();
            for (ulong epoch = 2; epoch <= 11; ++epoch)
            {
                old.Add(D058EnergyTestData.Context(scope, 100, target: 1));
                scope.InvalidateWorld(epoch);
                energy.Restore(40, 3, epoch * 10);
                world.Restore(new EnergyWorldSnapshot(7, 2, 4), new[] { rewarded });
                world.Restore(new EnergyWorldSnapshot(7, 2, 4), new[] { rewarded });
                scope.ResumeAfterRestore();
                foreach (var intent in old) Assert.That(world.Collect(intent), Is.EqualTo(InteractionReason.Obsolete));
                Assert.That(world.RewardNeutralization(rewarded, epoch), Is.False, "No reproducir la recompensa histórica.");
                Assert.That(world.RewardNeutralization(new EntityId(10), epoch - 1), Is.False);
                Assert.That(world.Snapshot.Broken, Is.EqualTo(2)); Assert.That(world.Snapshot.Collected, Is.EqualTo(4));
                Assert.That(world.RewardedActors, Is.EquivalentTo(new[] { rewarded }));
                Assert.That(energy.Resources.Energy, Is.EqualTo(40));
                var fresh = D058EnergyTestData.Context(scope, 1, target: 1);
                Assert.That(world.Collect(fresh), Is.EqualTo(InteractionReason.Activated));
                Assert.That(world.Collect(fresh), Is.EqualTo(InteractionReason.Obsolete));
                Assert.That(energy.Resources.Energy, Is.EqualTo(65)); Assert.That(world.Snapshot.Collected, Is.EqualTo(5));
            }
            scope.Close();
        }
    }
}
