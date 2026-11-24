using System;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class NexusLifecycleTests
    {
        private static SimulationStep Step(ulong tick) => new SimulationStep(tick, .25f, tick * .25);
        private static MissionMilestone[] Milestones() => new[] {
            new MissionMilestone(new ObjectiveId(1), "Acceso habilitado", new ObjectiveSourceId(1)),
            new MissionMilestone(new ObjectiveId(2), "Refrigeración sellada", new ObjectiveSourceId(2), new ObjectiveId(1)),
            new MissionMilestone(new ObjectiveId(3), "NEXUS detenido", new ObjectiveSourceId(2), new ObjectiveId(2)) };
        private static MissionSession Session()
        {
            var session = new MissionSession(new CheckpointId(1), new[] { new CheckpointSpawnSet(new CheckpointId(1),
                new Pose(Vector3.zero, Quaternion.identity)) });
            session.RegisterPlayer(new PlayerId(1)); session.RegisterPlayer(new PlayerId(2)); return session;
        }
        [Test]
        public void FinalImpactWithBothDownedPreservesMilestoneAndWaitsForAnActivePlayerInExit()
        {
            var mission = new MissionObjectives(Milestones()); var session = Session(); var h = new NexusTestHarness();
            mission.TryValidate(new ValidatedMilestone(new ObjectiveId(1), new ObjectiveSourceId(1), 1, 0));
            h.SealBoth();
            Assert.That(h.Rules.CoolingReached, Is.True);
            mission.TryValidate(new ValidatedMilestone(new ObjectiveId(2), new ObjectiveSourceId(2), 1, h.Tick));
            h.To(h.State.PhaseUntil);
            h.Step(impacts: new[] { h.Impact() }); h.Step(impacts: new[] { h.Impact(encounter: 2) });
            Assert.That(h.Rules.StoppedReached, Is.True);
            mission.QueueValidated(new ValidatedMilestone(new ObjectiveId(3), new ObjectiveSourceId(2), 1, h.Tick));
            mission.FlushValidated(Step(h.Tick));
            Assert.That(mission.Snapshot.ExitOpen, Is.True); Assert.That(mission.Snapshot.IsCompleted, Is.False);
            Assert.That(session.TryComplete(new PlayerId(1), false, true, true, Step(h.Tick)), Is.False);
            Assert.That(session.TryComplete(new PlayerId(2), false, true, true, Step(h.Tick)), Is.False);
            Assert.That(session.IsCompleted, Is.False);
            Assert.That(session.TryComplete(new PlayerId(2), true, true, mission.Snapshot.ExitOpen, Step(h.Tick + 1)), Is.True);
        }
        [Test]
        public void PlayerAlreadyInsideExitCountsOnFirstTickItOpensAndOnlyFirstActiveWins()
        {
            var session = Session(); int events = 0; PlayerId winner = default;
            session.MissionCompleted += completed => { ++events; winner = completed.Player; };
            Assert.That(session.TryComplete(new PlayerId(1), true, true, false, Step(1)), Is.False);
            Assert.That(session.TryComplete(new PlayerId(1), true, true, true, Step(2)), Is.True);
            Assert.That(session.TryComplete(new PlayerId(2), true, true, true, Step(2)), Is.False);
            Assert.That(events, Is.EqualTo(1)); Assert.That(winner, Is.EqualTo(new PlayerId(1)));
        }
        [Test]
        public void FullRestartWinsOverFinalMilestoneAtTheSameTick()
        {
            var objectives = new MissionObjectives(Milestones());
            objectives.TryValidate(new ValidatedMilestone(new ObjectiveId(1), new ObjectiveSourceId(1), 1, 0));
            objectives.TryValidate(new ValidatedMilestone(new ObjectiveId(2), new ObjectiveSourceId(2), 1, 1));
            objectives.QueueValidated(new ValidatedMilestone(new ObjectiveId(3), new ObjectiveSourceId(2), 1, 2));
            objectives.FlushValidated(Step(2), restarting: true);
            Assert.That(objectives.Snapshot.ExitOpen, Is.False);
            objectives.ResetCollection(2); Assert.That(objectives.Snapshot.ActivatedCount, Is.Zero);
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void LateJoinReconstructsEveryReachableF4SnapshotWithoutRunningAnyAction(int scenario)
        {
            var h = new NexusTestHarness();
            if (scenario == 0)
            {
                for (int i = 0; i < 5; ++i) h.Step(new[] { h.Grate(0) });
                h.To(32, new NexusSafety(access: true, eastOccupied: true));
                Assert.That(h.State.SealedCount, Is.EqualTo(1));
                Assert.That(h.State.EastShutter, Is.EqualTo(NexusShutter.ClosePending));
            }
            else if (scenario == 1)
            {
                h.SealBoth(); Assert.That(h.State.Phase, Is.EqualTo(NexusPhase.Transition));
                Assert.That(h.State.Screen, Is.EqualTo(NexusScreen.Warning));
            }
            else
            {
                h.F2(); h.To(h.Tick + 60); h.Step(impacts: new[] { h.Impact() });
                Assert.That(h.State.Stunned, Is.True); Assert.That(h.State.CounterweightAction, Is.EqualTo(NexusAction.Executing));
            }
            var replica = new NexusReplica(); ulong version = h.State.Version;
            Assert.That(replica.TryApply(h.State), Is.True);
            Assert.That(replica.Snapshot, Is.EqualTo(h.State));
            Assert.That(replica.TryApply(h.State), Is.False);
            Assert.That(h.State.Version, Is.EqualTo(version));
        }
        [Test]
        public void ReplicaDropsStaleEpochsRegressionsAndInvalidPayloadsAndAcceptsReset()
        {
            var h = new NexusTestHarness(); h.F2(); var replica = new NexusReplica();
            Assert.That(replica.TryApply(h.State), Is.True); var old = h.State;
            var bad = old; bad.Version++; bad.Impacts = 3; Assert.That(replica.TryApply(bad), Is.False);
            bad = old; bad.Version++; bad.Shield = true; Assert.That(replica.TryApply(bad), Is.False);
            bad = old; bad.Version++; bad.CounterweightPosition = new Vector3(float.NaN, 0, 0); Assert.That(replica.TryApply(bad), Is.False);
            h.Rules.Reset(2); Assert.That(replica.TryApply(h.State), Is.True);
            Assert.That(replica.TryApply(old), Is.False);
            Assert.That(replica.Snapshot.SealedCount, Is.Zero);
        }
        [Test]
        public void ResetRejectsOldSamplesCancelsHoldAndRestartsAllPhaseTimers()
        {
            var h = new NexusTestHarness();
            for (int i = 0; i < 4; ++i) h.Step(new[] { h.Grate(0) });
            var old = h.Grate(0); h.Rules.Reset(2); h.Step(new[] { old });
            Assert.That(h.State.WestProgress, Is.Zero);
            Assert.That(h.State.WestSealed, Is.False);
            ulong start = h.Tick; h.To(start + 51);
            Assert.That(h.State.CounterweightAction, Is.EqualTo(NexusAction.Rest));
            h.Step(); Assert.That(h.State.CounterweightAction, Is.EqualTo(NexusAction.Warning));
        }
        [Test]
        public void RepeatedAndBackwardStepsCannotApplyAnotherHitOrAdvanceTimers()
        {
            var h = new NexusTestHarness(); h.F2(); h.Step(impacts: new[] { h.Impact() }); var snapshot = h.State;
            Assert.That(h.Rules.Step(h.Tick, new NexusSafety(access: true), null, new[] { h.Impact(encounter: 2) }), Is.False);
            Assert.That(h.Rules.Step(h.Tick - 1, new NexusSafety(access: true), null, null), Is.False);
            Assert.That(h.State, Is.EqualTo(snapshot));
            Assert.Throws<ArgumentOutOfRangeException>(() => h.Rules.Reset(h.State.Epoch));
        }
        [TestCase(.02f)] [TestCase(.1f)] [TestCase(.25f)] [TestCase(.5f)]
        public void CounterweightUsesExistingGravityScaleAndCannotSweepAboveOneMeter(float delta)
        {
            var data = NexusSettings.Initial; Vector3 velocity = Vector3.zero, position = data.CounterweightRest;
            for (int i = 0; i < 100; ++i)
            {
                velocity = NexusCounterweightRules.LiftVelocity(data, position, velocity, new Vector3(0, -9.81f, 0), delta);
                Assert.That(velocity.y, Is.LessThanOrEqualTo(data.MaximumRiseSpeed * 25f / 40f));
                position += velocity * delta;
                Assert.That(position.y, Is.LessThanOrEqualTo(data.CounterweightRest.y + 1.000001f));
            }
            Assert.That(GravityMotionRules.RiseScale(25, 40, .25f), Is.EqualTo(.625f));
        }
        [TestCase(3, 0, 3)] [TestCase(-3, 0, 0)] [TestCase(0, 10, 0)]
        public void ImpactProjectionUsesNormalClosingSpeedAndIgnoresTangentialVelocity(float x, float z, float expected)
        {
            Assert.That(NexusImpactKinematics.Approach(new Vector3(x, 0, z), Vector3.left, Vector3.right), Is.EqualTo(expected));
            Assert.That(NexusImpactKinematics.Approach(new Vector3(x, 0, z), Vector3.right, Vector3.right), Is.EqualTo(expected));
        }
        [TestCase("mass")] [TestCase("speed")] [TestCase("duration")] [TestCase("geometry")]
        public void InvalidAssetsCannotCreateASimulation(string field)
        {
            var data = NexusSettings.Initial;
            if (field == "mass") data.MinimumMass = float.NaN;
            if (field == "speed") data.RailSpeed = 2.01f;
            if (field == "duration") data.WarningSeconds = -1;
            if (field == "geometry") data.MaximumLift = 1.01f;
            Assert.That(data.IsValid, Is.False);
            Assert.Throws<ArgumentException>(() => new NexusRules(data, .25f, 1));
        }
        [Test]
        public void RAtExactVictoryNoticeExpiryWinsAndN3NeverLoadsAnUncommittedFourthLevel()
        {
            var catalog = new Catalog();
            var flow = new CampaignFlow(catalog, new CampaignLaunchContext(Guid.NewGuid(), "fracture", LevelId.N2, 1, 0));
            flow.Step(new SimulationStep(0, .25f, 0), true, false, _ => true);
            flow.Step(new SimulationStep(20, .25f, 5), true, true, _ => true);
            Assert.That(flow.TryTakeLoadRequest(_ => true, out var request), Is.True);
            Assert.That(request.Target.Id, Is.EqualTo(LevelId.N2));
            flow = new CampaignFlow(catalog, new CampaignLaunchContext(Guid.NewGuid(), "fracture", LevelId.N3, 1, 0));
            flow.Step(Step(0), true, false, _ => true);
            Assert.That(flow.Snapshot.State, Is.EqualTo(CampaignState.Final));
            Assert.That(flow.TryTakeLoadRequest(_ => true, out _), Is.False);
            flow.Step(Step(1), true, true, _ => true);
            Assert.That(flow.TryTakeLoadRequest(_ => true, out request), Is.True);
            Assert.That(request.Target.Id, Is.EqualTo(LevelId.N3));
        }
        private sealed class Catalog : ICampaignCatalog
        {
            public string CampaignId => "fracture";
            public bool IsValid => true;
            public int Count => 3;
            public float VictoryCountdownSeconds => 5;
            public RestartDuringCountdown RestartDuringCountdown => RestartDuringCountdown.RestartsLevel;
            public int IndexOf(LevelId level) => level == LevelId.N1 ? 0 : level == LevelId.N2 ? 1 : level == LevelId.N3 ? 2 : -1;
            public CampaignLevel GetLevel(int index) => new CampaignLevel(index == 0 ? LevelId.N1 : index == 1 ? LevelId.N2 : LevelId.N3,
                "Nivel", "Assets/N" + (index + 1) + ".unity", index == 2, true);
        }
    }
}
