using System;
using Fracture.Contracts;
using Fracture.Missions;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignSaveSessionTests
    {
        private static CampaignSaveSession Session(CampaignSaveDocument resume = null, ulong floor = 0)
            => new CampaignSaveSession(new CampaignSaveRules(CampaignSaveTestData.Content()),
                CampaignSaveTestData.RunGuid, 1, floor, resume);
        [Test] public void NewRunHasThreeLivesAndNoConfirmedStation()
        {
            var s = Session(floor: 90);
            Assert.That(s.Run.Lives, Is.EqualTo(3)); Assert.That(s.NextStorageRevision, Is.EqualTo(91));
            Assert.That(s.ConfirmedRevision, Is.Zero); Assert.That(s.RestoreDocument, Is.Null);
        }
        [Test] public void FailedCaptureKeepsConfirmedRecoveryStation()
        {
            var s = Session(CampaignSaveTestData.Document());
            s.Restored(new CampaignRunSnapshot(s.Run.RunId, 2, 2, 3, CampaignRecoveryPhase.Restoring, s.Run.LastSaveId));
            var candidate = CampaignSaveTestData.Document(revision: 3, stationRevision: 3, epoch: 2, station: 20);
            s.Adopt(candidate); s.Confirm(candidate, false);
            Assert.That(s.Latest.Station.StationId, Is.EqualTo(20));
            Assert.That(s.RestoreDocument.Station.StationId, Is.EqualTo(21));
            Assert.That(s.ConfirmedRevision, Is.EqualTo(1)); Assert.That(s.LastWriteSucceeded, Is.False);
        }
        [Test] public void LateIoConfirmationNeverReplacesCurrentLivesOrEpoch()
        {
            var initial = CampaignSaveTestData.Document(); var s = Session(); s.SetInitialStation(initial);
            var live = new CampaignRunSnapshot(s.Run.RunId, 2, 2, 2, CampaignRecoveryPhase.Preparing, s.Run.LastSaveId);
            var lives = s.UpdateRun(live); s.Confirm(initial, true);
            Assert.That(s.Run.Lives, Is.EqualTo(2)); Assert.That(s.Run.WorldEpoch, Is.EqualTo(2));
            Assert.That(s.Latest, Is.SameAs(lives)); Assert.That(s.RestoreDocument.Run.Lives, Is.EqualTo(2));
        }
        [Test] public void LivesOnlyDocumentUsesLastConfirmedPhotoAndRejectsDuplicateCounter()
        {
            var s = Session(); var initial = CampaignSaveTestData.Document(); s.SetInitialStation(initial);
            var run = new CampaignRunSnapshot(s.Run.RunId, 1, 2, 2, CampaignRecoveryPhase.Playing, s.Run.LastSaveId);
            var doc = s.UpdateRun(run);
            Assert.That(doc.Station, Is.SameAs(initial.Station)); Assert.That(doc.Run.Lives, Is.EqualTo(2));
            Assert.That(doc.Revision, Is.GreaterThan(initial.Revision));
            Assert.Throws<ArgumentException>(() => s.UpdateRun(run));
        }
        [Test] public void LivesWriteAfterPendingStationChoosesTheSamePhotoAsDurableLoad()
        {
            var s = Session(); var initial = CampaignSaveTestData.Document(); s.SetInitialStation(initial); s.Confirm(initial, true);
            var pending = CampaignSaveTestData.Document(revision: 2, stationRevision: 2, station: 20);
            s.Adopt(pending);
            var lives = s.UpdateRun(new CampaignRunSnapshot(s.Run.RunId, 1, s.Run.Revision + 1, 2,
                CampaignRecoveryPhase.Playing, s.Run.LastSaveId));
            s.Confirm(pending, true); s.Confirm(lives, true);
            Assert.That(s.RestoreDocument.Station.SaveId, Is.EqualTo(lives.Station.SaveId));
            Assert.That(s.RestoreDocument.Station.StationId, Is.EqualTo(initial.Station.StationId));
            Assert.That(s.RestoreDocument.Run.Lives, Is.EqualTo(2));
        }
        [Test] public void ReloadUsesCurrentLivesAndKeepsOnePlanForPrepareRetry()
        {
            var s = Session(CampaignSaveTestData.Document(lives: 2)); s.EnterEpoch(20);
            var document = s.RestoreDocument;
            var planner = new CampaignRestoreRules(s.Rules, s.Run.RunId);
            var context = CampaignSaveTestData.Context(epoch: 20);
            Assert.That(planner.TryPlan(context, s.Run, document, new PlayerId(1), 1, new PlayerId(1), 1, 1,
                out var plan, out _), Is.True);
            Assert.That(plan.Request.Run.Lives, Is.EqualTo(2));
            Assert.That(plan.Arrival(10).WritesProgress, Is.False);
            Assert.That(planner.TryPlan(context, s.Run, document, new PlayerId(1), 1, new PlayerId(1), 1, 1, out _, out _), Is.False);
            s.Restored(plan.Request.Run); Assert.That(s.RestorePending, Is.False);
        }
        [Test] public void GameOverRemainsPersistableAndCannotRestore()
        {
            var s = Session(); s.SetInitialStation(CampaignSaveTestData.Document());
            var doc = s.UpdateRun(new CampaignRunSnapshot(s.Run.RunId, 1, 2, 0, CampaignRecoveryPhase.GameOver, s.Run.LastSaveId));
            Assert.That(s.Rules.Validate(doc, out _), Is.True); Assert.Throws<InvalidOperationException>(s.RequestRestore);
        }
        [TestCase(CampaignRecoveryPhase.Playing), TestCase(CampaignRecoveryPhase.Preparing), TestCase(CampaignRecoveryPhase.Restoring)]
        public void ContinueAfterInterruptedRecoveryReplansFromPreparingWithoutRefundingLives(CampaignRecoveryPhase phase)
        {
            var saved = CampaignSaveTestData.Document(lives: 2);
            var interrupted = new CampaignSaveDocument(saved.Revision, saved.Station, new CampaignRunSnapshot(
                saved.Run.RunId, saved.Run.WorldEpoch, saved.Run.Revision, 2, phase, saved.Run.LastSaveId));
            var session = Session(interrupted);
            Assert.That(session.Run.Recovery, Is.EqualTo(CampaignRecoveryPhase.Preparing));
            Assert.That(session.Run.Revision, Is.EqualTo(interrupted.Run.Revision));
            var rules = new CampaignRestoreRules(session.Rules, session.Run.RunId);
            Assert.That(rules.TryPlan(CampaignSaveTestData.Context(), session.Run, session.RestoreDocument,
                new PlayerId(1), 1, new PlayerId(1), 1, 1, out var plan, out _), Is.True);
            Assert.That(plan.Request.Run.Lives, Is.EqualTo(2));
            Assert.Throws<InvalidOperationException>(session.RequestRestore);
        }
        [Test] public void ArrivalDoesNotPublishStorageAndHighWorldRevisionCannotBreakNextCapture()
        {
            var s = Session(); s.SetInitialStation(CampaignSaveTestData.Document());
            for (ulong epoch = 2; epoch < 20; ++epoch) s.EnterEpoch(epoch);
            Assert.That(s.ConfirmedRevision, Is.Zero);
            Assert.That(s.RestoreDocument.Run.WorldEpoch, Is.EqualTo(19));
            Assert.That(s.NextStorageRevision, Is.GreaterThan(s.Run.Revision));
        }
        [Test] public void LogicalRestoreChecksDependenciesWithoutHistoricalObjectiveEvents()
        {
            var rules = new MissionObjectives(new ObjectiveId(1), new ObjectiveId(2), 1);
            int historical = 0, photos = 0;
            rules.ObjectiveStateChanged += _ => ++historical; rules.SnapshotChanged += _ => ++photos;
            rules.Restore(new ulong[] { 1 });
            Assert.That(rules.Snapshot.First.IsActivated, Is.True); Assert.That(rules.Snapshot.Second.IsActivated, Is.False);
            Assert.That(historical, Is.Zero); Assert.That(photos, Is.EqualTo(1));
            Assert.Throws<ArgumentException>(() => rules.Restore(new ulong[] { 99 }));
        }
    }
}
