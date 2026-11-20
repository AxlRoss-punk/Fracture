using System;
using Fracture.Contracts;
using Fracture.Missions;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignQaQ3Tests
    {
        private sealed class Catalog : ICampaignCatalog
        {
            public string CampaignId => "q3";
            public bool IsValid => true;
            public int Count => 2;
            public float VictoryCountdownSeconds => 5;
            public RestartDuringCountdown RestartDuringCountdown { get; set; }
            public CampaignLevel GetLevel(int index) => new CampaignLevel(index == 0 ? LevelId.N1 : LevelId.N2,
                "Q3", index == 0 ? "Assets/N1.unity" : "Assets/N2.unity", false, true);
            public int IndexOf(LevelId level) => level == LevelId.N1 ? 0 : level == LevelId.N2 ? 1 : -1;
        }
        private static SimulationStep Step(int tick) => new SimulationStep((ulong)tick, .01f, tick / 100d);
        private static CampaignFlow Countdown(RestartDuringCountdown policy)
        {
            var flow = new CampaignFlow(new Catalog { RestartDuringCountdown = policy },
                new CampaignLaunchContext(Guid.NewGuid(), "q3", LevelId.N1, 1, 1, true));
            flow.Step(Step(100), true, false, _ => true);
            Assert.That(flow.Snapshot.State, Is.EqualTo(CampaignState.VictoryCountdown));
            Assert.That(flow.Snapshot.CountdownUntil, Is.EqualTo(6d));
            return flow;
        }

        [TestCase(RestartDuringCountdown.RestartsLevel, 599, LevelId.N1)]
        [TestCase(RestartDuringCountdown.RestartsLevel, 600, LevelId.N1)]
        [TestCase(RestartDuringCountdown.Ignored, 599, LevelId.N2)]
        [TestCase(RestartDuringCountdown.Ignored, 600, LevelId.N2)]
        public void ValidRequestUsesPolicyBeforeExpiry(RestartDuringCountdown policy, int receivedTick, LevelId target)
        {
            var flow = Countdown(policy);
            int decision = 0;
            int executingTick = receivedTick;
            flow.SnapshotChanged += snapshot => { if (snapshot.State == CampaignState.Loading) decision = executingTick; };
            flow.Step(Step(receivedTick), true, true, _ => true);
            if (flow.Snapshot.State != CampaignState.Loading)
            {
                executingTick = 600;
                flow.Step(Step(600), true, false, _ => true);
            }
            Assert.That(decision, Is.EqualTo(policy == RestartDuringCountdown.RestartsLevel ? receivedTick : 600));
            Assert.That(flow.TryTakeLoadRequest(_ => true, out var load), Is.True);
            Assert.That(load.Target.Id, Is.EqualTo(target));
            Assert.That(load.Arrival.RequireRetryRelease, Is.True);
            Assert.That(flow.TryTakeLoadRequest(_ => true, out _), Is.False);
        }

        [TestCase(RestartDuringCountdown.RestartsLevel)]
        [TestCase(RestartDuringCountdown.Ignored)]
        public void LoadingCannotBeCancelledByLaterRequest(RestartDuringCountdown policy)
        {
            var flow = Countdown(policy);
            flow.Step(Step(600), true, false, _ => true);
            flow.Step(Step(601), true, true, _ => true);
            Assert.That(flow.Snapshot.CanRestart, Is.False);
            Assert.That(flow.TryTakeLoadRequest(_ => true, out var load), Is.True);
            Assert.That(load.Target.Id, Is.EqualTo(LevelId.N2));
        }

        [TestCase(RestartDuringCountdown.RestartsLevel)]
        [TestCase(RestartDuringCountdown.Ignored)]
        public void IncompleteHoldIsNotARequest(RestartDuringCountdown policy)
        {
            var flow = Countdown(policy);
            flow.Step(Step(599), true, false, _ => true);
            Assert.That(flow.Snapshot.State, Is.EqualTo(CampaignState.VictoryCountdown));
            flow.Step(Step(600), true, false, _ => true);
            Assert.That(flow.TryTakeLoadRequest(_ => true, out var load), Is.True);
            Assert.That(load.Target.Id, Is.EqualTo(LevelId.N2));
        }
    }
}
