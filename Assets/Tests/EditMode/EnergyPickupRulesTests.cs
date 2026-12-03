using System;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class EnergyPickupRulesTests
    {
        [Test]
        public void FullPlayerLeavesTheCapsuleAndTwoPickupsHaveOneWinner()
        {
            var scope = D058EnergyTestData.Scope(); var full = D058EnergyTestData.Player(); var other = D058EnergyTestData.Player(2, 50);
            var world = new EnergyPickupRules(scope, D058EnergyTestData.Settings, D058EnergyTestData.Catalog); world.Register(full); world.Register(other);
            Assert.That(world.Collect(D058EnergyTestData.Context(scope, 1, target: 1)), Is.EqualTo(InteractionReason.ResourceFull));
            Assert.That(world.Collect(D058EnergyTestData.Context(scope, 1, 2, target: 1)), Is.EqualTo(InteractionReason.Activated));
            Assert.That(world.Collect(D058EnergyTestData.Context(scope, 2, target: 1)), Is.EqualTo(InteractionReason.AlreadyCollected));
            Assert.That(other.Resources.Energy, Is.EqualTo(75));
        }
        [TestCase(false)] [TestCase(true)]
        public void FragileReleasesOneCapsuleByShotOrThresholdImpact(bool shot)
        {
            var scope = D058EnergyTestData.Scope(); var player = D058EnergyTestData.Player(initial: 0);
            var world = new EnergyPickupRules(scope, D058EnergyTestData.Settings, D058EnergyTestData.Catalog); world.Register(player);
            Assert.That(world.Collect(D058EnergyTestData.Context(scope, 1, target: 3)), Is.EqualTo(InteractionReason.AlreadyCollected));
            Assert.That(world.BreakFromImpact(new EntityId(2), 1, 19.99f), Is.False);
            Assert.That(shot ? world.BreakFromShot(D058EnergyTestData.Context(scope, 2, target: 2))
                : world.BreakFromImpact(new EntityId(2), 1, 20), Is.True);
            Assert.That(world.BreakFromImpact(new EntityId(2), 1, 100), Is.False);
            Assert.That(world.Collect(D058EnergyTestData.Context(scope, 3, target: 3)), Is.EqualTo(InteractionReason.Activated));
            Assert.That(world.Collect(D058EnergyTestData.Context(scope, 4, target: 3)), Is.EqualTo(InteractionReason.AlreadyCollected));
            Assert.That(player.Resources.Energy, Is.EqualTo(25));
        }
        [Test]
        public void NeutralizationRewardsEveryonePresentOnceAndNeverALateJoiner()
        {
            var scope = D058EnergyTestData.Scope(); var a = D058EnergyTestData.Player(initial: 0); var b = D058EnergyTestData.Player(2, 10);
            var world = new EnergyPickupRules(scope, D058EnergyTestData.Settings, D058EnergyTestData.Catalog); world.Register(a); world.Register(b);
            b.Observe(2, false); // Presente pero derribado: también recibe la recompensa ambiental.
            Assert.That(world.RewardNeutralization(new EntityId(1002), 1), Is.True);
            world.Remove(b.Player); var newcomer = D058EnergyTestData.Player(3, 0); world.Register(newcomer);
            Assert.That(world.RewardNeutralization(new EntityId(1002), 1), Is.False);
            Assert.That(a.Resources.Energy, Is.EqualTo(20)); Assert.That(b.Resources.Energy, Is.EqualTo(30));
            Assert.That(newcomer.Resources.Energy, Is.Zero);
        }
        [Test]
        public void OldEpochGenerationAndClosedAdmissionNeverCollectOrBreak()
        {
            var scope = D058EnergyTestData.Scope(); var energy = D058EnergyTestData.Player(initial: 50);
            var world = new EnergyPickupRules(scope, D058EnergyTestData.Settings, D058EnergyTestData.Catalog); world.Register(energy);
            var old = D058EnergyTestData.Context(scope, 1, target: 1); scope.InvalidateWorld(2);
            Assert.That(world.Collect(old), Is.EqualTo(InteractionReason.Obsolete));
            Assert.That(world.BreakFromImpact(new EntityId(2), 1, 100), Is.False);
            Assert.That(world.RewardNeutralization(new EntityId(1002), 1), Is.False);
            scope.ResumeAfterRestore(); energy.Observe(2, true);
            Assert.That(world.Collect(D058EnergyTestData.Context(scope, 2, target: 1)), Is.EqualTo(InteractionReason.Obsolete));
        }
        [Test]
        public void SnapshotPreservesBrokenCollectedAndRewardedAcrossRebind()
        {
            var scope = D058EnergyTestData.Scope(); var energy = D058EnergyTestData.Player(initial: 0);
            var world = new EnergyPickupRules(scope, D058EnergyTestData.Settings, D058EnergyTestData.Catalog); world.Register(energy);
            world.BreakFromImpact(new EntityId(2), 1, 20); world.Collect(D058EnergyTestData.Context(scope, 1, target: 3));
            world.RewardNeutralization(new EntityId(1002), 1);
            var restored = new EnergyPickupRules(scope, D058EnergyTestData.Settings, D058EnergyTestData.Catalog, world.Snapshot, world.RewardedActors);
            Assert.That(restored.IsBroken(new EntityId(2)), Is.True);
            Assert.That(EnergyPickupRules.IsAvailable(D058EnergyTestData.Catalog, restored.Snapshot, new EntityId(3)), Is.False);
            Assert.That(restored.RewardNeutralization(new EntityId(1002), 1), Is.False);
        }
        [Test]
        public void CatalogueRejectsDuplicateIdsAndFragileWithoutExactlyOneCapsule()
        {
            Assert.Throws<ArgumentException>(() => EnergyPickupRules.ValidateCatalog(new[] {
                new EnergyObjectDefinition(new EntityId(1), EnergyObjectKind.Breakable) }));
            var rows = D058EnergyTestData.Catalog; rows[1] = rows[0];
            Assert.Throws<ArgumentException>(() => EnergyPickupRules.ValidateCatalog(rows));
        }
        [Test]
        public void BreakableRuleIgnoresSubthresholdAndDuplicateEvidence()
        {
            var rule = new BreakableRules(20);
            Assert.That(rule.TryBreak(false, float.NaN), Is.False); Assert.That(rule.TryBreak(false, 19), Is.False);
            Assert.That(rule.TryBreak(true, 0), Is.True); Assert.That(rule.TryBreak(true, 0), Is.False);
        }
        [Test]
        public void ReentryUsesPersonalEnergyAndRemainingDelayInsteadOfRefilling()
        {
            var carry = new EnergyCarry(); carry.Enter(58); var player = D058EnergyTestData.Player(initial: 12);
            player.Restore(12, 2, 10); carry.Observe(2, player.Resources, 10);
            carry.Enter(58); Assert.That(carry.GetPersonal(2, D058EnergyTestData.Settings).Energy, Is.EqualTo(12));
            Assert.That(carry.GetPersonal(2, D058EnergyTestData.Settings).Delay, Is.EqualTo(2));
            carry.Enter(59); Assert.That(carry.GetPersonal(2, D058EnergyTestData.Settings).Energy, Is.EqualTo(100));
        }
    }
}
