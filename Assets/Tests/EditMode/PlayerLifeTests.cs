using System;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class PlayerLifeTests
    {
        private static SimulationStep Step(ulong tick, double time) => new SimulationStep(tick, 0.02f, time);
        private static PlayerLife Life() => new PlayerLife(new PlayerId(1), 1.5f, 1.5f);

        [TestCase(PlayerDownedCause.Sentinel), TestCase(PlayerDownedCause.Fall)]
        public void DownAndRespawnEmitOnceWithIdentityTickTimeAndNewGeneration(PlayerDownedCause cause)
        {
            PlayerLife life = Life();
            int downs = 0, respawns = 0;
            PlayerDowned down = default;
            PlayerRespawned respawn = default;
            life.PlayerDowned += change => { ++downs; down = change; };
            life.PlayerRespawned += change => { ++respawns; respawn = change; };
            Assert.That(life.TryDown(cause, Step(5, 10)), Is.True);
            ulong generation = life.Generation;
            Assert.That(life.TryDown(cause, Step(6, 10.02)), Is.False);
            Assert.That(life.TryRespawn(new CheckpointId(1), generation, Step(7, 11.49)), Is.False);
            Assert.That(life.TryRespawn(new CheckpointId(1), generation, Step(8, 11.5)), Is.True);
            Assert.That(life.TryRespawn(new CheckpointId(1), generation, Step(9, 11.52)), Is.False);
            Assert.That(downs, Is.EqualTo(1));
            Assert.That(respawns, Is.EqualTo(1));
            Assert.That(down.Player, Is.EqualTo(new PlayerId(1)));
            Assert.That(down.Cause, Is.EqualTo(cause));
            Assert.That(down.Tick, Is.EqualTo(5UL));
            Assert.That(down.Time, Is.EqualTo(10));
            Assert.That(respawn.Tick, Is.EqualTo(8UL));
            Assert.That(respawn.Time, Is.EqualTo(11.5));
            Assert.That(respawn.Generation, Is.GreaterThan(generation));
            Assert.That(life.State, Is.EqualTo(PlayerLifeState.Active));
        }

        [TestCase(0.019999992102384567f, 75)]
        [TestCase(0.015625f, 96)]
        public void DownedDeadlineUsesSharedSecondsAtBothObservedTickRates(float dt, int ticks)
        {
            var life = new PlayerLife(new PlayerId(1), 1.5f, 3f);
            const ulong originTick = 603;
            double start = originTick * (double)dt;
            var downStep = new SimulationStep(originTick, dt, start);
            Assert.That(life.TryDown(PlayerDownedCause.Fall, downStep), Is.True);
            Assert.That(life.Snapshot.RespawnAt, Is.EqualTo(start + 1.5d));
            for (int i = 0; i < ticks; ++i)
                Assert.That(life.CanRespawn(new SimulationStep(originTick + (ulong)i, dt, start + i * (double)dt)), Is.False);
            var respawnStep = new SimulationStep(originTick + (ulong)ticks, dt, start + ticks * (double)dt);
            PlayerRespawned observed = default;
            life.PlayerRespawned += e => observed = e;
            Assert.That(life.TryRespawn(new CheckpointId(1), life.Generation, respawnStep), Is.True);
            Assert.That(observed.Tick, Is.EqualTo(respawnStep.Tick));
            Assert.That(observed.Time, Is.EqualTo(respawnStep.Time));
            Assert.That(observed.Time - start, Is.EqualTo(1.5d).Within(0.000001d));
            Assert.That(life.HasGrace(respawnStep.Time + 3d - 0.000001d), Is.True);
            Assert.That(life.HasGrace(respawnStep.Time + 3d), Is.False);
            Assert.That(life.TryDown(PlayerDownedCause.Sentinel,
                new SimulationStep(respawnStep.Tick + 1, dt, respawnStep.Time + dt)), Is.False);
            Assert.That(life.TryDown(PlayerDownedCause.Fall,
                new SimulationStep(respawnStep.Tick + 1, dt, respawnStep.Time + dt)), Is.True);
        }

        [Test]
        public void OldLifeCommandsAndOldRespawnRequestsCannotAffectNewLife()
        {
            PlayerLife life = Life();
            ulong initial = life.Generation;
            life.TryDown(PlayerDownedCause.Fall, Step(0, 0));
            Assert.That(life.IsCurrentGeneration(initial), Is.False);
            Assert.That(life.IsCurrentGeneration(life.Generation), Is.False);
            Assert.That(life.TryRespawn(new CheckpointId(1), initial, Step(1, 2)), Is.False);
            ulong pending = life.Generation;
            life.TryRespawn(new CheckpointId(1), pending, Step(2, 2));
            Assert.That(life.IsCurrentGeneration(life.Generation), Is.True);
            Assert.That(life.IsCurrentGeneration(initial), Is.False);
            Assert.That(life.TryRespawn(new CheckpointId(1), pending, Step(3, 4)), Is.False);
        }

        [Test]
        public void GraceBlocksSentinelUntilDeadlineButNeverBlocksFall()
        {
            PlayerLife life = Life();
            Assert.That(life.HasGrace(0), Is.False);
            life.RequestCheckpoint(Step(0, 0));
            life.TryRespawn(new CheckpointId(1), life.Generation, Step(0, 0));
            Assert.That(life.HasGrace(1.49), Is.True);
            Assert.That(life.TryDown(PlayerDownedCause.Sentinel, Step(1, 1.49)), Is.False);
            Assert.That(life.HasGrace(1.5), Is.False);
            Assert.That(life.TryDown(PlayerDownedCause.Sentinel, Step(2, 1.5)), Is.True);
            life.TryRespawn(new CheckpointId(1), life.Generation, Step(3, 3));
            Assert.That(life.TryDown(PlayerDownedCause.Fall, Step(4, 3.01)), Is.True);
        }

        [Test]
        public void ThreeSecondGraceStartsAtActualRespawnAndIsIndividual()
        {
            var life = new PlayerLife(new PlayerId(1), 1.5f, 3f);
            var companion = new PlayerLife(new PlayerId(2), 1.5f, 3f);
            life.TryDown(PlayerDownedCause.Fall, Step(0, 0));
            life.SetRespawnBlocked(true);
            Assert.That(life.HasGrace(10), Is.False);
            Assert.That(life.TryRespawn(new CheckpointId(1), life.Generation, Step(1, 10)), Is.True);
            Assert.That(life.Snapshot.GraceUntil, Is.EqualTo(13));
            Assert.That(life.HasGrace(12.999), Is.True);
            Assert.That(life.HasGrace(13), Is.False);
            Assert.That(companion.HasGrace(10), Is.False);
            Assert.That(companion.TryDown(PlayerDownedCause.Sentinel, Step(2, 10)), Is.True);
            Assert.That(life.TryDown(PlayerDownedCause.Sentinel, Step(2, 10)), Is.False);
            Assert.That(life.TryDown(PlayerDownedCause.Fall, Step(3, 10.02)), Is.True);
        }

        [Test]
        public void CheckpointRequestWaitsWhenBlockedAndDoesNotFabricateDownEvent()
        {
            PlayerLife life = Life();
            int downs = 0, changes = 0;
            life.PlayerDowned += _ => ++downs;
            life.SnapshotChanged += _ => ++changes;
            life.RequestCheckpoint(Step(0, 0));
            life.SetRespawnBlocked(true);
            life.SetRespawnBlocked(true);
            Assert.That(life.Snapshot.RespawnBlocked, Is.True);
            Assert.That(life.CanRespawn(Step(100, 20)), Is.True);
            Assert.That(changes, Is.EqualTo(2));
            Assert.That(downs, Is.Zero);
            Assert.That(life.TryRespawn(new CheckpointId(1), life.Generation, Step(100, 20)), Is.True);
            Assert.That(life.Snapshot.RespawnBlocked, Is.False);
        }

        [TestCase(-1f, 1.5f), TestCase(float.NaN, 1.5f), TestCase(float.PositiveInfinity, 1.5f)]
        [TestCase(1.5f, -1f), TestCase(1.5f, float.NaN), TestCase(1.5f, float.PositiveInfinity)]
        public void InvalidLifeDurationsAreRejected(float downed, float grace)
            => Assert.Throws<ArgumentException>(() => new PlayerLife(new PlayerId(1), downed, grace));

        [Test]
        public void InvalidPlayerAndCheckpointAreRejected()
        {
            Assert.Throws<ArgumentException>(() => new PlayerLife(default, 1.5f, 1.5f));
            PlayerLife life = Life();
            life.RequestCheckpoint(Step(0, 0));
            Assert.That(life.TryRespawn(default, life.Generation, Step(1, 2)), Is.False);
        }

        [TestCase(0f, 0f, -1f, 1.5f, 4f, true)]
        [TestCase(1.5f, 1.5f, float.NaN, 1.5f, 4f, false)]
        [TestCase(1.5f, 1.5f, float.NegativeInfinity, 1.5f, 4f, false)]
        [TestCase(-1f, 1.5f, -1f, 1.5f, 4f, false)]
        [TestCase(1.5f, -1f, -1f, 1.5f, 4f, false)]
        [TestCase(1.5f, 1.5f, -1f, 0f, 4f, false)]
        [TestCase(1.5f, 1.5f, -1f, 4f, 4f, false)]
        [TestCase(1.5f, 1.5f, -1f, 5f, 4f, false)]
        [TestCase(1.5f, 1.5f, -1f, 1.5f, float.PositiveInfinity, false)]
        public void DataValidationChecksFiniteValuesAndThresholdOrder(float downed, float grace, float height,
            float checkpoint, float restart, bool valid)
            => Assert.That(PlayerLifeData.ValidValues(downed, grace, height, checkpoint, restart), Is.EqualTo(valid));
    }
}
