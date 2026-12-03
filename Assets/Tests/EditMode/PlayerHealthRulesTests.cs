using System;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class PlayerHealthRulesTests
    {
        internal static PlayerHealthSettings Settings => new PlayerHealthSettings(100, 25, 1.25f, 1, 50, 1.5f, 3, 5);
        private static PlayerHealthRules Health() => new PlayerHealthRules(new PlayerId(1), Settings);
        [Test] public void FourCapturesAtIntervalReachZeroWithoutPassiveHealing()
        {
            var h = Health(); int events = 0; h.Changed += _ => ++events;
            for (int i = 0; i < 4; ++i) Assert.That(h.Capture(10, i * 1.25, false), Is.True);
            Assert.That(h.Snapshot.Health, Is.Zero); Assert.That(events, Is.EqualTo(4));
            Assert.That(h.Capture(10, 100, false), Is.False); Assert.That(h.Snapshot.Health, Is.Zero);
        }
        [TestCase(0), TestCase(.5), TestCase(1), TestCase(1.249)]
        public void MultipleSentinelsShareCaptureInterval(double next)
        {
            var h = Health(); h.Capture(10, 0, false);
            Assert.That(h.Capture(11, next, false), Is.False); Assert.That(h.Snapshot.Health, Is.EqualTo(75));
        }
        [Test] public void SimultaneousContactsCannotMultiplyDamage()
        {
            var h = Health(); h.Damage(1, PlayerDamageCause.Contact, 25, 1, 0, false);
            for (ulong i = 2; i < 20; ++i) h.Damage(i, PlayerDamageCause.Contact, 25, 1, 0, false);
            Assert.That(h.Snapshot.Health, Is.EqualTo(75));
            Assert.That(h.Damage(1, PlayerDamageCause.Contact, 25, 1, 1, false), Is.True);
            Assert.That(h.Snapshot.Health, Is.EqualTo(50));
        }
        [Test] public void GraceRejectsContactWithoutConsumingItsFutureInterval()
        {
            var h = Health(); Assert.That(h.Capture(1, 0, true), Is.False);
            Assert.That(h.Capture(1, 3, false), Is.True); Assert.That(h.Snapshot.Health, Is.EqualTo(75));
        }
        [TestCase(false), TestCase(true)] public void VoidIsLethalEvenDuringGraceAndDamageImmunity(bool grace)
        {
            var h = Health(); h.Capture(2, 0, false);
            Assert.That(h.Damage(1, PlayerDamageCause.Void, 25, 1, .1, grace), Is.True);
            Assert.That(h.Snapshot.Health, Is.Zero); Assert.That(h.Snapshot.Cause, Is.EqualTo(PlayerDamageCause.Void));
        }
        [TestCase(true, 50), TestCase(false, 100)]
        public void OnlyExplicitRecoveryRestoresHealthAndGrantsThreeSeconds(bool individual, float expected)
        {
            var h = Health(); h.Damage(1, PlayerDamageCause.Void, 25, 1, 0, false); h.Restore(individual, 2);
            Assert.That(h.Snapshot.Health, Is.EqualTo(expected)); Assert.That(h.Snapshot.Cause, Is.EqualTo(PlayerDamageCause.None));
            Assert.That(h.Capture(1, 4.999, false), Is.False); Assert.That(h.Capture(1, 5, false), Is.True);
        }
        [TestCase(float.NaN), TestCase(float.PositiveInfinity), TestCase(0), TestCase(-1)]
        public void InvalidDamageNeverChangesHealth(float value)
        { var h = Health(); Assert.That(h.Damage(1, PlayerDamageCause.Contact, value, 1, 0, false), Is.False); Assert.That(h.Snapshot.Health, Is.EqualTo(100)); }
        [Test] public void OldTimeAndMissingSourcesCannotApplyDamage()
        {
            var h = Health(); h.Capture(2, 10, false);
            Assert.That(h.Capture(2, 0, false), Is.False); Assert.That(h.Capture(0, 20, false), Is.False);
            Assert.That(h.Snapshot.Health, Is.EqualTo(75));
        }
        [Test] public void ShortRetryCannotAccelerateAZeroHealthLife()
        {
            var life = new PlayerLife(new PlayerId(1), 1.5f, 3);
            var step = new SimulationStep(1, .02f, 0); life.TryDown(PlayerDownedCause.Fall, step);
            Assert.That(life.RequestActiveCheckpoint(new SimulationStep(2, .02f, .5)), Is.False);
            Assert.That(life.Snapshot.RespawnAt, Is.EqualTo(1.5));
            Assert.That(life.CanRespawn(new SimulationStep(3, .02f, .5)), Is.False);
        }
        [Test] public void ShortRetryOnActiveLifeKeepsHealthAndInvalidatesOldGeneration()
        {
            var h = Health(); h.Capture(1, 0, false);
            var life = new PlayerLife(new PlayerId(1), 1.5f, 3); ulong old = life.Generation;
            var step = new SimulationStep(1, .02f, 1);
            Assert.That(life.RequestActiveCheckpoint(step), Is.True);
            Assert.That(life.TryRespawn(new CheckpointId(1), life.Generation, step), Is.True);
            Assert.That(life.IsCurrentGeneration(old), Is.False); Assert.That(h.Snapshot.Health, Is.EqualTo(75));
        }
        [Test] public void ReconnectionAndLevelTransitionPreserveRolesWithoutHealing()
        {
            var carry = new PlayerHealthCarry(); carry.Enter(1);
            carry.Observe(CampaignPlayerRole.Companion, 25); carry.ObserveGeneration(CampaignPlayerRole.Companion, 12);
            carry.Enter(1); Assert.That(carry.Get(CampaignPlayerRole.Companion, 100), Is.EqualTo(25));
            var newLife = new PlayerLife(new PlayerId(2), 1.5f, 3); newLife.InvalidateGeneration(carry.Generation(CampaignPlayerRole.Companion));
            Assert.That(newLife.Generation, Is.GreaterThan(12));
            carry.RestoreRoles(100); Assert.That(carry.Get(CampaignPlayerRole.Companion, 100), Is.EqualTo(100));
            carry.Enter(2); Assert.That(carry.Get(CampaignPlayerRole.Companion, 100), Is.EqualTo(100));
        }
        [Test] public void BalanceChangesInvalidateSignature()
        {
            ulong a = Settings.CombineSignature(99);
            var changed = new PlayerHealthSettings(100, 24, 1.25f, 1, 50, 1.5f, 3, 5);
            Assert.That(changed.CombineSignature(99), Is.Not.EqualTo(a)); Assert.That(Settings.CombineSignature(98), Is.Not.EqualTo(a));
        }
    }
}
