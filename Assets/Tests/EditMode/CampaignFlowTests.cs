using System;
using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignFlowTests
    {
        private CampaignData _data;
        private CampaignFlow _flow;
        private CampaignLoaderDouble _loader;
        private bool Available(CampaignLevel level) => _loader.CanLoad(level.ScenePath);
        private void Advance(ulong tick, double time, bool victory = false, bool restart = false)
            => _flow.Step(CampaignTestObjects.Step(tick, time), victory, restart, Available);

        [SetUp]
        public void SetUp()
        {
            _data = CampaignTestObjects.Catalog();
            _loader = new CampaignLoaderDouble();
            _flow = new CampaignFlow(_data, CampaignTestObjects.Context());
        }
        [TearDown] public void TearDown() => UnityEngine.Object.DestroyImmediate(_data);

        [Test]
        public void OpenExitWithoutConfirmedVictoryDoesNotAdvanceOrLoad()
        {
            Advance(0, 0); Advance(1, 60);
            Assert.That(_flow.Snapshot.State, Is.EqualTo(CampaignState.Playing));
            Assert.That(_flow.TryTakeLoadRequest(Available, out _), Is.False);
        }

        [Test]
        public void RepeatedVictoryWaitsFiveSecondsThenEmitsExactlyOneOperation()
        {
            Advance(0, 10, victory: true);
            Assert.That(_flow.Snapshot.State, Is.EqualTo(CampaignState.VictoryCountdown));
            Assert.That(_flow.Snapshot.CountdownUntil, Is.EqualTo(15d));
            Advance(1, 14.99, victory: true);
            Assert.That(_flow.TryTakeLoadRequest(Available, out _), Is.False);
            Advance(2, 15, victory: true);
            Assert.That(_flow.TryTakeLoadRequest(Available, out CampaignLoadRequest load), Is.True);
            Assert.That(load.Target.Id, Is.EqualTo(LevelId.N2));
            Assert.That(load.Arrival.Epoch, Is.EqualTo(2UL));
            Assert.That(load.Arrival.OperationId, Is.EqualTo(1UL));
            Assert.That(load.Arrival.RequireRetryRelease, Is.True);
            Advance(2, 15, victory: true); Advance(3, 30, victory: true);
            Assert.That(_flow.TryTakeLoadRequest(Available, out _), Is.False);
        }

        [TestCase(RestartDuringCountdown.RestartsLevel, LevelId.N1)]
        [TestCase(RestartDuringCountdown.Ignored, LevelId.N2)]
        public void DataPolicyArbitratesRestartAgainstExpiryInTheSameStep(RestartDuringCountdown policy, LevelId expected)
        {
            CampaignTestObjects.Set(_data, "_restartDuringCountdown", policy);
            Advance(0, 0, victory: true);
            Advance(1, 5, victory: true, restart: true);
            Assert.That(_flow.TryTakeLoadRequest(Available, out CampaignLoadRequest load), Is.True);
            Assert.That(load.Target.Id, Is.EqualTo(expected));
            Assert.That(_flow.TryTakeLoadRequest(Available, out _), Is.False);
        }

        [TestCase(RestartDuringCountdown.RestartsLevel, CampaignState.Loading)]
        [TestCase(RestartDuringCountdown.Ignored, CampaignState.VictoryCountdown)]
        public void RestartDuringNoticeUsesDataBeforeExpiry(RestartDuringCountdown policy, CampaignState expected)
        {
            CampaignTestObjects.Set(_data, "_restartDuringCountdown", policy);
            Advance(0, 0, victory: true); Advance(1, 2, restart: true);
            Assert.That(_flow.Snapshot.State, Is.EqualTo(expected));
            Assert.That(CampaignPresentation.Format(_flow.Snapshot, 2).Contains("R:"),
                Is.EqualTo(expected != CampaignState.Loading && policy == RestartDuringCountdown.RestartsLevel));
        }

        [Test]
        public void RestartDuringPlayingWinsOverNewVictoryAndLoadingIgnoresLaterRestart()
        {
            Advance(0, 0, victory: true, restart: true);
            Assert.That(_flow.TryTakeLoadRequest(Available, out CampaignLoadRequest first), Is.True);
            Assert.That(first.Target.Id, Is.EqualTo(LevelId.N1));
            Advance(1, 10, restart: true);
            Assert.That(_flow.Snapshot.State, Is.EqualTo(CampaignState.Loading));
            Assert.That(_flow.TryTakeLoadRequest(Available, out _), Is.False);
        }

        [TestCase(true), TestCase(false)]
        public void DisabledOrAbsentNextLevelStaysVictoriousWithoutLoad(bool disabled)
        {
            if (disabled)
                CampaignTestObjects.Set(_data, "_levels", new List<CampaignLevelConfig>
                {
                    new CampaignLevelConfig(LevelId.N1, "N1", CampaignTestObjects.N1Path),
                    new CampaignLevelConfig(LevelId.N2, "N2", CampaignTestObjects.N2Path, enabled: false)
                });
            else _loader.Missing.Add(CampaignTestObjects.N2Path);
            Advance(0, 0, victory: true); Advance(1, 100, victory: true);
            Assert.That(_flow.Snapshot.State, Is.EqualTo(CampaignState.Unavailable));
            Assert.That(_flow.Snapshot.Message, Is.EqualTo("N2 aun no disponible en esta version"));
            Assert.That(_flow.TryTakeLoadRequest(Available, out _), Is.False);
            Advance(2, 101, restart: true);
            Assert.That(_flow.TryTakeLoadRequest(Available, out CampaignLoadRequest repeat), Is.True);
            Assert.That(repeat.Target.Id, Is.EqualTo(LevelId.N1));
        }

        [TestCase(false), TestCase(true)]
        public void AvailabilityIsRecheckedAtExpiryAndImmediatelyBeforeDispatch(bool afterDecision)
        {
            Advance(0, 0, victory: true);
            if (afterDecision) Advance(1, 5);
            _loader.Missing.Add(CampaignTestObjects.N2Path);
            if (!afterDecision) Advance(1, 5);
            Assert.That(_flow.TryTakeLoadRequest(Available, out _), Is.False);
            Assert.That(_flow.Snapshot.State, Is.EqualTo(CampaignState.Unavailable));
        }

        [Test]
        public void FinalLevelNeverInfersN4AndCanBeRepeated()
        {
            _flow = new CampaignFlow(_data, CampaignTestObjects.Context(LevelId.N3));
            Advance(0, 0, victory: true); Advance(1, 100, victory: true);
            Assert.That(_flow.Snapshot.State, Is.EqualTo(CampaignState.Final));
            Assert.That(_flow.TryTakeLoadRequest(Available, out _), Is.False);
            Advance(2, 101, restart: true);
            Assert.That(_flow.TryTakeLoadRequest(Available, out CampaignLoadRequest load), Is.True);
            Assert.That(load.Target.Id, Is.EqualTo(LevelId.N3));
        }

        [Test]
        public void ReplayAndStaleCallbacksCannotChangeCurrentOperationOrClosedFlow()
        {
            Advance(10, 10, victory: true);
            Advance(9, 99, restart: true); Advance(10, 10, restart: true);
            Assert.That(_flow.Snapshot.State, Is.EqualTo(CampaignState.VictoryCountdown));
            Advance(11, 15);
            _flow.TryTakeLoadRequest(Available, out CampaignLoadRequest load);
            CampaignLaunchContext c = load.Arrival;
            Assert.That(_flow.ReportLoadFailure(new CampaignLaunchContext(c.RunId, c.CampaignId, c.Level,
                c.Epoch - 1, c.OperationId)), Is.False);
            Assert.That(_flow.ReportLoadFailure(CampaignTestObjects.Context(LevelId.N2, epoch: c.Epoch,
                operation: c.OperationId)), Is.False);
            Assert.That(_flow.ReportLoadFailure(c), Is.True);
            Assert.That(_flow.ReportLoadFailure(c), Is.False);
            Advance(12, 16, restart: true);
            _flow.TryTakeLoadRequest(Available, out CampaignLoadRequest retry);
            Assert.That(retry.Arrival.OperationId, Is.GreaterThan(c.OperationId));
            Assert.That(_flow.ReportLoadFailure(c), Is.False);
            _flow.Close();
            Assert.That(_flow.ReportLoadFailure(retry.Arrival), Is.False);
            Assert.That(_flow.TryTakeLoadRequest(Available, out _), Is.False);
        }

        [Test]
        public void SnapshotsReplayOnSubscribeAndPresentationCannotAdvanceTime()
        {
            int calls = 0;
            Action<CampaignSnapshot> listener = _ => ++calls;
            _flow.Subscribe(listener);
            Advance(0, 0, victory: true);
            string notice = CampaignPresentation.Format(_flow.Snapshot, 100);
            Assert.That(notice, Does.Contain("en 0"));
            Assert.That(notice, Does.Contain("R: repetir N1"));
            Assert.That(_flow.Snapshot.State, Is.EqualTo(CampaignState.VictoryCountdown));
            Assert.That(calls, Is.EqualTo(2));
            _flow.Unsubscribe(listener);
            Advance(1, 5);
            Assert.That(calls, Is.EqualTo(2));
        }

        [Test]
        public void CountdownDurationComesFromDataIncludingZero()
        {
            CampaignTestObjects.Set(_data, "_victoryCountdownSeconds", 0f);
            Advance(0, 0, victory: true);
            Assert.That(_flow.TryTakeLoadRequest(Available, out _), Is.True);
        }

        [Test]
        public void InvalidCatalogsAreRejectedBeforeCampaignStarts()
        {
            CampaignTestObjects.Set(_data, "_levels", new List<CampaignLevelConfig>
            {
                new CampaignLevelConfig(LevelId.N1, "N1", CampaignTestObjects.N1Path),
                new CampaignLevelConfig(LevelId.N1, "Duplicado", CampaignTestObjects.N2Path)
            });
            Assert.That(_data.IsValid, Is.False);
            Assert.Throws<ArgumentException>(() => new CampaignFlow(_data, CampaignTestObjects.Context()));
        }
    }
}
