using System;
using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class MissionSessionTests
    {
        private static readonly PlayerId P1 = new PlayerId(1), P2 = new PlayerId(2);
        private static readonly CheckpointId Initial = new CheckpointId(1), North = new CheckpointId(2);
        private static SimulationStep Step(ulong tick, double time = 0d) => new SimulationStep(tick, 0.02f, time);
        private static Pose Spawn(float x) => new Pose(new Vector3(x, 0, 0), Quaternion.identity);
        private static MissionSession Session()
        {
            var session = new MissionSession(Initial, new[] {
                new CheckpointSpawnSet(Initial, Spawn(1), Spawn(2), Spawn(3)),
                new CheckpointSpawnSet(North, Spawn(4), Spawn(5), Spawn(6)) });
            session.RegisterPlayer(P1);
            session.RegisterPlayer(P2);
            return session;
        }

        private sealed class PoseWorld : IPlayerPoseWorld
        {
            public readonly HashSet<float> Blocked = new HashSet<float>();
            public readonly List<float> Queries = new List<float>();
            public PlayerId LastPlayer;
            public bool IsPoseFree(PlayerId player, in Pose pose)
            { LastPlayer = player; Queries.Add(pose.position.x); return !Blocked.Contains(pose.position.x); }
        }

        [Test]
        public void ReusedPlayerIdStartsAtInitialAndCannotInheritCheckpointOrInsideState()
        {
            MissionSession session = Session();
            session.ObserveCheckpoint(P2, North, true, true, Step(1, 1));
            session.UnregisterPlayer(P2);
            Assert.That(session.GetCheckpoint(P2).IsValid, Is.False);
            Assert.That(session.TryComplete(P2, true, true, true, Step(2, 2)), Is.False);
            session.RegisterPlayer(P2);
            Assert.That(session.GetCheckpoint(P2), Is.EqualTo(Initial));
            Assert.That(session.GetCheckpoint(P1), Is.EqualTo(Initial));
            Assert.That(session.ObserveCheckpoint(P2, North, true, true, Step(3, 3)), Is.True);
        }

        [Test]
        public void RemovingAnUnknownPlayerTwiceDoesNotChangeTheOtherCheckpointOrClock()
        {
            MissionSession session = Session();
            session.ObserveCheckpoint(P1, North, true, true, Step(1, 7));
            session.Advance(Step(2, 8));
            session.UnregisterPlayer(P2); session.UnregisterPlayer(P2);
            session.UnregisterPlayer(new PlayerId(99));
            Assert.That(session.GetCheckpoint(P1), Is.EqualTo(North));
            Assert.That(session.MissionTime, Is.EqualTo(8));
            Assert.That(session.IsCompleted, Is.False);
        }

        [Test]
        public void CheckpointsAreIndividualAndOnlyActiveEntryEmitsOnce()
        {
            MissionSession session = Session();
            int events = 0;
            CheckpointReached latest = default;
            session.CheckpointReached += change => { ++events; latest = change; };
            Assert.That(session.GetCheckpoint(P1), Is.EqualTo(Initial));
            Assert.That(session.GetCheckpoint(P2), Is.EqualTo(Initial));
            session.RegisterPlayer(P1); // No reinicia el checkpoint al volver a enlazar.
            Assert.That(session.ObserveCheckpoint(P1, North, true, true, Step(5, 8)), Is.True);
            Assert.That(session.GetCheckpoint(P1), Is.EqualTo(North));
            Assert.That(session.GetCheckpoint(P2), Is.EqualTo(Initial));
            Assert.That(session.ObserveCheckpoint(P1, North, true, true, Step(6, 9)), Is.False);
            Assert.That(session.ObserveCheckpoint(P2, North, true, false, Step(6, 9)), Is.False);
            Assert.That(session.ObserveCheckpoint(P2, North, true, true, Step(7, 10)), Is.False);
            session.ObserveCheckpoint(P2, North, false, true, Step(8, 11));
            Assert.That(session.ObserveCheckpoint(P2, North, true, true, Step(9, 12)), Is.True);
            Assert.That(events, Is.EqualTo(2));
            Assert.That(latest.Player, Is.EqualTo(P2));
            Assert.That(latest.Checkpoint, Is.EqualTo(North));
            Assert.That(latest.Tick, Is.EqualTo(9UL));
            Assert.That(latest.Time, Is.EqualTo(12));
        }

        [TestCase(0, 4), TestCase(1, 5), TestCase(2, 6), TestCase(3, 1), TestCase(4, 2), TestCase(5, 3)]
        public void PosesUseCheckpointOrderThenInitialOrder(int blocked, int expected)
        {
            MissionSession session = Session();
            session.ObserveCheckpoint(P1, North, true, true, Step(0));
            var world = new PoseWorld();
            float[] order = { 4, 5, 6, 1, 2, 3 };
            for (int i = 0; i < blocked; ++i) world.Blocked.Add(order[i]);
            Assert.That(session.TryGetRespawnPose(P1, world, out Pose pose, out CheckpointId used), Is.True);
            Assert.That(pose.position.x, Is.EqualTo(expected));
            Assert.That(used, Is.EqualTo(expected <= 3 ? Initial : North));
            Assert.That(world.Queries, Is.EqualTo(new List<float>(order).GetRange(0, blocked + 1)));
            Assert.That(world.LastPlayer, Is.EqualTo(P1));
            Assert.That(session.GetCheckpoint(P1), Is.EqualTo(North)); // El fallback no borra avance.
            Assert.That(session.ObserveCheckpoint(P1, Initial, true, true, Step(1)), Is.False);
            Assert.That(session.GetCheckpoint(P1), Is.EqualTo(North));
        }

        [Test]
        public void AllOccupiedReturnsBlockedAndRetrySucceedsWithoutMovingOtherPlayer()
        {
            MissionSession session = Session();
            session.ObserveCheckpoint(P1, North, true, true, Step(0));
            var world = new PoseWorld();
            for (int i = 1; i <= 6; ++i) world.Blocked.Add(i);
            Assert.That(session.TryGetRespawnPose(P1, world, out _, out _), Is.False);
            Assert.That(world.Queries.Count, Is.EqualTo(6));
            world.Blocked.Remove(5);
            Assert.That(session.TryGetRespawnPose(P1, world, out Pose pose, out _), Is.True);
            Assert.That(pose.position.x, Is.EqualTo(5));
            Assert.That(session.GetCheckpoint(P2), Is.EqualTo(Initial));
        }

        [Test]
        public void InitialPosesAreNotQueriedTwiceAndUnknownPlayerCannotRespawn()
        {
            MissionSession session = Session();
            var world = new PoseWorld();
            world.Blocked.UnionWith(new float[] { 1, 2, 3 });
            Assert.That(session.TryGetRespawnPose(P1, world, out _, out _), Is.False);
            Assert.That(world.Queries.Count, Is.EqualTo(3));
            Assert.That(session.TryGetRespawnPose(new PlayerId(99), world, out _, out _), Is.False);
        }

        [Test]
        public void DownBeforeVictoryPreventsCompletionAndPreservesActivatedObjectives()
        {
            MissionSession session = Session();
            var life = new PlayerLife(P1, 1.5f, 1.5f);
            var objectives = new MissionObjectives(new ObjectiveId(1), new ObjectiveId(2), 0f);
            var held = new ValidatedInteraction(P1, 1, Step(0), true);
            objectives.TryInteract(new ObjectiveId(1), held);
            objectives.TryInteract(new ObjectiveId(2), held);
            life.TryDown(PlayerDownedCause.Fall, Step(0));
            Assert.That(session.TryComplete(P1, life.State == PlayerLifeState.Active, true, objectives.Snapshot.ExitOpen, Step(0)), Is.False);
            Assert.That(objectives.Snapshot.ActivatedCount, Is.EqualTo(2));
            Assert.That(session.IsCompleted, Is.False);
        }

        [Test]
        public void PlayerAlreadyInsideWinsWhenExitOpensWithoutANewTriggerEntry()
        {
            MissionSession session = Session();
            int events = 0;
            MissionCompleted latest = default;
            session.MissionCompleted += change => { ++events; latest = change; };
            Assert.That(session.TryComplete(P1, true, true, false, Step(1, 10)), Is.False);
            Assert.That(session.TryComplete(P1, true, true, true, Step(2, 65)), Is.True);
            Assert.That(session.TryComplete(P2, true, true, true, Step(3, 70)), Is.False);
            Assert.That(events, Is.EqualTo(1));
            Assert.That(latest.Player, Is.EqualTo(P1));
            Assert.That(latest.Tick, Is.EqualTo(2UL));
            Assert.That(latest.Time, Is.EqualTo(65));
            Assert.That(latest.MissionTime, Is.EqualTo(65));
        }

        [TestCase(false, true, true), TestCase(true, false, true), TestCase(true, true, false)]
        public void VictoryRequiresActivePlayerInsideOpenExit(bool active, bool inside, bool open)
            => Assert.That(Session().TryComplete(P1, active, inside, open, Step(0)), Is.False);

        [Test]
        public void VictoryIsTerminalForClockCheckpointRespawnAndObjectives()
        {
            MissionSession session = Session();
            session.TryComplete(P1, true, true, true, Step(2, 30));
            session.Advance(Step(3, 100));
            Assert.That(session.MissionTime, Is.EqualTo(30));
            Assert.That(session.ObserveCheckpoint(P1, North, true, true, Step(4, 101)), Is.False);
            Assert.That(session.TryGetRespawnPose(P2, new PoseWorld(), out _, out _), Is.False);
            Assert.That(session.GetCheckpoint(P1), Is.EqualTo(Initial));
            session.RegisterPlayer(new PlayerId(3));
            Assert.That(session.GetCheckpoint(new PlayerId(3)).IsValid, Is.False);
            var objectives = new MissionObjectives(new ObjectiveId(1), new ObjectiveId(2), 0f);
            objectives.Complete();
            objectives.TryInteract(new ObjectiveId(1), new ValidatedInteraction(P1, 1, Step(0), true));
            Assert.That(objectives.Snapshot.ActivatedCount, Is.Zero);
        }

        [Test]
        public void InvalidCheckpointConfigurationIsRejected()
        {
            var initial = new CheckpointSpawnSet(Initial, Spawn(1));
            Assert.Throws<ArgumentException>(() => new CheckpointSpawnSet(default, Spawn(1)));
            Assert.Throws<ArgumentException>(() => new CheckpointSpawnSet(Initial, Array.Empty<Pose>()));
            Assert.Throws<ArgumentException>(() => new CheckpointSpawnSet(Initial, new Pose(new Vector3(float.NaN, 0, 0), Quaternion.identity)));
            Assert.Throws<ArgumentException>(() => new MissionSession(North, new[] { initial }));
            Assert.Throws<ArgumentException>(() => new MissionSession(Initial, new[] { initial, initial }));
            Assert.Throws<ArgumentException>(() => Session().RegisterPlayer(default));
        }

        [Test]
        public void SessionsAndCapturedPoseArraysAreIndependent()
        {
            var poses = new[] { Spawn(1) };
            var set = new CheckpointSpawnSet(Initial, poses);
            poses[0] = Spawn(99);
            Assert.That(set[0].position.x, Is.EqualTo(1));
            MissionSession first = Session(), second = Session();
            first.ObserveCheckpoint(P1, North, true, true, Step(0));
            first.TryComplete(P1, true, true, true, Step(1));
            Assert.That(second.IsCompleted, Is.False);
            Assert.That(second.GetCheckpoint(P1), Is.EqualTo(Initial));
        }

        [Test]
        public void NewEpochDoesNotRecoverPreviousMissionTimeAndVictoryFreezesElapsedTime()
        {
            var initial = new CheckpointSpawnSet(Initial, Spawn(1));
            var previous = new MissionSession(Initial, new[] { initial }, 100d);
            previous.Advance(Step(1000, 175d));
            Assert.That(previous.MissionTime, Is.EqualTo(75d));
            var restarted = new MissionSession(Initial, new[] { initial }, 175d);
            restarted.RegisterPlayer(P1);
            restarted.Advance(Step(1001, 175d));
            Assert.That(restarted.MissionTime, Is.Zero);
            Assert.That(restarted.TryComplete(P1, true, true, true, Step(1002, 178d)), Is.True);
            restarted.Advance(Step(1003, 300d));
            Assert.That(restarted.MissionTime, Is.EqualTo(3d));
            Assert.That(previous.MissionTime, Is.EqualTo(75d));
        }
    }
}
