using System;
using System.Collections.Generic;
using Fracture.Networking;
using NUnit.Framework;

namespace Fracture.Tests.Networking
{
    public sealed class NetworkMissionReconcilerTests
    {
        private NetworkMissionReconciler _reconciler;
        private List<NetworkMissionUpdate> _updates;

        [SetUp]
        public void SetUp()
        {
            _reconciler = new NetworkMissionReconciler(10, 20);
            _updates = new List<NetworkMissionUpdate>();
            _reconciler.SnapshotChanged += update => _updates.Add(update);
        }

        [TestCase(0UL, 20UL), TestCase(10UL, 0UL), TestCase(10UL, 10UL)]
        public void ExpectedObjectivesMustBeValidAndDistinct(ulong first, ulong second)
            => Assert.Throws<ArgumentException>(() => new NetworkMissionReconciler(first, second));

        [TestCase(0UL, 1UL), TestCase(1UL, 0UL)]
        public void InvalidContextDoesNotClearConfirmedState(ulong session, ulong epoch)
        {
            Begin();
            _reconciler.Apply(State(revision: 7));
            Assert.Throws<ArgumentOutOfRangeException>(() => _reconciler.BeginMission(session, epoch));
            AssertUnchanged(7, 1);
        }

        [Test]
        public void NoSnapshotIsAppliedBeforeContextConfirmation()
        {
            Assert.That(_reconciler.HasMission, Is.False);
            Assert.That(_reconciler.HasSnapshot, Is.False);
            Assert.That(_reconciler.Snapshot.IsValid, Is.False);
            Assert.That(_reconciler.Apply(State()), Is.EqualTo(MissionReconcileResult.NoMission));
            Assert.That(_updates, Is.Empty);
        }

        [TestCase(0UL), TestCase(75UL), TestCase(ulong.MaxValue)]
        public void FirstSnapshotAtAnyRevisionIsInitialWithoutHistoricalTransitions(ulong revision)
        {
            Begin();
            Assert.That(_reconciler.Apply(State(revision, firstActive: true, secondActive: true,
                completed: true, time: 90d)), Is.EqualTo(MissionReconcileResult.AppliedInitial));
            Assert.That(_reconciler.HasSnapshot, Is.True);
            Assert.That(_reconciler.Snapshot.IsCompleted, Is.True);
            Assert.That(_reconciler.Snapshot.ActivatedCount, Is.EqualTo(2));
            Assert.That(_updates.Count, Is.EqualTo(1));
            Assert.That(_updates[0].IsInitial, Is.True);
            Assert.That(_updates[0].Previous.IsValid, Is.False);
            Assert.That(_updates[0].Current.Revision, Is.EqualTo(revision));
            Assert.That(_updates[0].Current.MissionTime, Is.EqualTo(90d));
        }

        [TestCase(0UL, 1UL), TestCase(1UL, 0UL)]
        public void ZeroContextInSnapshotIsInvalid(ulong session, ulong epoch)
        {
            Begin();
            Assert.That(_reconciler.Apply(State(session: session, epoch: epoch)),
                Is.EqualTo(MissionReconcileResult.InvalidSnapshot));
            Assert.That(_reconciler.HasSnapshot, Is.False);
            Assert.That(_updates, Is.Empty);
        }

        [Test]
        public void DefaultSnapshotCannotInitializeTheView()
        {
            Begin();
            Assert.That(default(NetworkObjectiveSnapshot).IsValid, Is.False);
            Assert.That(_reconciler.Apply(default), Is.EqualTo(MissionReconcileResult.InvalidSnapshot));
            Assert.That(_reconciler.HasSnapshot, Is.False);
            Assert.That(_updates, Is.Empty);
        }

        [TestCase(0UL, 20UL), TestCase(10UL, 0UL), TestCase(10UL, 10UL)]
        public void MalformedObjectiveIdsAreRejected(ulong firstId, ulong secondId)
        {
            Begin();
            Assert.That(_reconciler.Apply(State(firstId: firstId, secondId: secondId)),
                Is.EqualTo(MissionReconcileResult.InvalidSnapshot));
            Assert.That(_updates, Is.Empty);
        }

        [TestCase(30UL, 20UL), TestCase(10UL, 30UL), TestCase(20UL, 10UL)]
        public void SnapshotMustMatchConfiguredObjectiveSlots(ulong firstId, ulong secondId)
        {
            Begin();
            _reconciler.Apply(State(revision: 1));
            Assert.That(_reconciler.Apply(State(revision: 2, firstId: firstId, secondId: secondId)),
                Is.EqualTo(MissionReconcileResult.WrongObjectives));
            AssertUnchanged(1, 1);
        }

        [TestCase(-0.1f), TestCase(1.1f), TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity), TestCase(float.NegativeInfinity)]
        public void InvalidProgressInEitherSlotCannotReplaceConfirmedState(float progress)
        {
            Begin();
            _reconciler.Apply(State(revision: 1));
            Assert.That(_reconciler.Apply(State(revision: 2, firstProgress: progress)),
                Is.EqualTo(MissionReconcileResult.InvalidSnapshot));
            Assert.That(_reconciler.Apply(State(revision: 2, secondProgress: progress)),
                Is.EqualTo(MissionReconcileResult.InvalidSnapshot));
            AssertUnchanged(1, 1);
        }

        [TestCase(-1d), TestCase(double.NaN), TestCase(double.PositiveInfinity), TestCase(double.NegativeInfinity)]
        public void MissionTimeMustBeFiniteAndNonnegative(double time)
        {
            Begin();
            Assert.That(_reconciler.Apply(State(time: time)), Is.EqualTo(MissionReconcileResult.InvalidSnapshot));
            Assert.That(_reconciler.HasSnapshot, Is.False);
            Assert.That(_updates, Is.Empty);
        }

        [TestCase(false), TestCase(true)]
        public void ActivatedObjectiveRequiresFullProgress(bool second)
        {
            Begin();
            var invalid = new NetworkObjectiveSnapshot(second ? 20UL : 10UL, true, 0.5f);
            var valid = new NetworkObjectiveSnapshot(second ? 10UL : 20UL, false, 0f);
            var state = new NetworkMissionSnapshot(1, 1, 0, second ? valid : invalid, second ? invalid : valid);
            Assert.That(_reconciler.Apply(state), Is.EqualTo(MissionReconcileResult.InvalidSnapshot));
            Assert.That(_updates, Is.Empty);
        }

        [TestCase(false, false), TestCase(true, false), TestCase(false, true)]
        public void VictoryWithoutBothObjectivesIsInvalid(bool first, bool second)
        {
            Begin();
            Assert.That(_reconciler.Apply(State(firstActive: first, secondActive: second, completed: true)),
                Is.EqualTo(MissionReconcileResult.InvalidSnapshot));
            Assert.That(_updates, Is.Empty);
        }

        [TestCase(0UL), TestCase(4UL), TestCase(5UL)]
        public void OlderAndRepeatedRevisionsDoNotEmitEventsOrOverwriteState(ulong revision)
        {
            Begin();
            _reconciler.Apply(State(revision: 5, firstProgress: 0.5f, time: 10d));
            Assert.That(_reconciler.Apply(State(revision, firstActive: true, time: 11d)),
                Is.EqualTo(MissionReconcileResult.ObsoleteRevision));
            AssertUnchanged(5, 1);
            Assert.That(_reconciler.Snapshot.First.IsActivated, Is.False);
            Assert.That(_reconciler.Snapshot.First.Progress, Is.EqualTo(0.5f));
            Assert.That(_reconciler.Snapshot.MissionTime, Is.EqualTo(10d));
        }

        [TestCase(2UL, 1UL), TestCase(1UL, 2UL)]
        public void IncomingSnapshotCannotSwitchSessionOrEpoch(ulong session, ulong epoch)
        {
            Begin();
            _reconciler.Apply(State(revision: 5));
            Assert.That(_reconciler.Apply(State(revision: 100, session: session, epoch: epoch)),
                Is.EqualTo(MissionReconcileResult.WrongMission));
            AssertUnchanged(5, 1);
        }

        [Test]
        public void RevisionGapsRestoreFullStateAndPublishPreviousAndCurrentOnce()
        {
            Begin();
            _reconciler.Apply(State(revision: 1));
            _reconciler.SnapshotChanged += update =>
            {
                Assert.That(_reconciler.HasSnapshot, Is.True);
                Assert.That(_reconciler.Snapshot.Revision, Is.EqualTo(update.Current.Revision));
            };
            var victory = State(revision: 9, firstActive: true, secondActive: true, completed: true, time: 20d);
            Assert.That(_reconciler.Apply(victory), Is.EqualTo(MissionReconcileResult.AppliedUpdate));
            Assert.That(_reconciler.Apply(victory), Is.EqualTo(MissionReconcileResult.ObsoleteRevision));
            Assert.That(_updates.Count, Is.EqualTo(2));
            Assert.That(_updates[1].IsInitial, Is.False);
            Assert.That(_updates[1].Previous.Revision, Is.EqualTo(1));
            Assert.That(_updates[1].Previous.IsCompleted, Is.False);
            Assert.That(_updates[1].Current.IsCompleted, Is.True);
        }

        [Test]
        public void BothActivatedOpensExitWithoutInventingVictory()
        {
            Begin();
            _reconciler.Apply(State(firstActive: true, secondActive: true));
            Assert.That(_reconciler.Snapshot.ExitOpen, Is.True);
            Assert.That(_reconciler.Snapshot.IsCompleted, Is.False);
        }

        [Test]
        public void UnfinishedProgressCanDecreaseOnCancellation()
        {
            Begin();
            _reconciler.Apply(State(revision: 1, firstProgress: 0.8f, secondProgress: 0.5f, time: 4d));
            Assert.That(_reconciler.Apply(State(revision: 2, time: 4d)),
                Is.EqualTo(MissionReconcileResult.AppliedUpdate));
            Assert.That(_reconciler.Snapshot.First.Progress, Is.Zero);
            Assert.That(_reconciler.Snapshot.Second.Progress, Is.Zero);
        }

        [TestCase(false), TestCase(true)]
        public void ActivationCannotBeRevertedWithinAnEpoch(bool second)
        {
            Begin();
            _reconciler.Apply(State(revision: 1, firstActive: !second, secondActive: second));
            Assert.That(_reconciler.Apply(State(revision: 2)), Is.EqualTo(MissionReconcileResult.InvalidTransition));
            AssertUnchanged(1, 1);
        }

        [Test]
        public void CompletedMissionCannotReturnToPlayingWithinAnEpoch()
        {
            Begin();
            _reconciler.Apply(State(revision: 1, firstActive: true, secondActive: true, completed: true));
            Assert.That(_reconciler.Apply(State(revision: 2, firstActive: true, secondActive: true)),
                Is.EqualTo(MissionReconcileResult.InvalidTransition));
            AssertUnchanged(1, 1);
        }

        [Test]
        public void TimeCannotRegressAndRejectedRevisionRemainsUsable()
        {
            Begin();
            _reconciler.Apply(State(revision: 3, time: 10d));
            Assert.That(_reconciler.Apply(State(revision: 4, time: 9d)),
                Is.EqualTo(MissionReconcileResult.InvalidTransition));
            AssertUnchanged(3, 1);
            Assert.That(_reconciler.Apply(State(revision: 4, time: 11d)),
                Is.EqualTo(MissionReconcileResult.AppliedUpdate));
            Assert.That(_reconciler.Snapshot.MissionTime, Is.EqualTo(11d));
        }

        [Test]
        public void ClockOnlyPublicationUsesNewEnvelopeRevision()
        {
            Begin();
            _reconciler.Apply(State(revision: 0, time: 1d));
            Assert.That(_reconciler.Apply(State(revision: 1, time: 2d)),
                Is.EqualTo(MissionReconcileResult.AppliedUpdate));
            Assert.That(_updates[1].Current.First.Progress, Is.EqualTo(_updates[1].Previous.First.Progress));
            Assert.That(_updates[1].Current.MissionTime, Is.EqualTo(2d));
        }

        [Test]
        public void RepeatedLifecycleNotificationDoesNotEraseRevisionProtection()
        {
            Begin();
            _reconciler.Apply(State(revision: 10));
            Begin();
            Assert.That(_reconciler.Apply(State(revision: 1)), Is.EqualTo(MissionReconcileResult.ObsoleteRevision));
            AssertUnchanged(10, 1);
        }

        [TestCase(1UL, 2UL), TestCase(2UL, 1UL)]
        public void ConfirmedNewContextResetsViewAndRejectsDelayedPreviousMission(ulong session, ulong epoch)
        {
            Begin();
            var previous = State(revision: 20, firstActive: true, secondActive: true, completed: true, time: 60d);
            _reconciler.Apply(previous);
            _reconciler.BeginMission(session, epoch);
            Assert.That(_reconciler.HasMission, Is.True);
            Assert.That(_reconciler.HasSnapshot, Is.False);
            Assert.That(_reconciler.Snapshot.IsValid, Is.False);
            Assert.That(_reconciler.Apply(previous), Is.EqualTo(MissionReconcileResult.WrongMission));
            Assert.That(_reconciler.Apply(State(session: session, epoch: epoch)),
                Is.EqualTo(MissionReconcileResult.AppliedInitial));
            Assert.That(_reconciler.Snapshot.Revision, Is.Zero);
            Assert.That(_reconciler.Snapshot.ActivatedCount, Is.Zero);
            Assert.That(_reconciler.Snapshot.MissionTime, Is.Zero);
            Assert.That(_updates.Count, Is.EqualTo(2));
            Assert.That(_updates[1].IsInitial, Is.True);
            Assert.That(_updates[1].Previous.IsValid, Is.False);
        }

        [Test]
        public void ClearDiscardsTheViewAndBlocksDelayedPacketsUntilAnotherContextIsConfirmed()
        {
            Begin();
            _reconciler.Apply(State(revision: 1));
            _reconciler.Clear();
            _reconciler.Clear();
            Assert.That(_reconciler.HasMission, Is.False);
            Assert.That(_reconciler.HasSnapshot, Is.False);
            Assert.That(_reconciler.Snapshot.IsValid, Is.False);
            Assert.That(_reconciler.Apply(State(revision: 2)), Is.EqualTo(MissionReconcileResult.NoMission));
            Assert.That(_updates.Count, Is.EqualTo(1));
            _reconciler.BeginMission(2, 1);
            Assert.That(_reconciler.Apply(State(session: 2)), Is.EqualTo(MissionReconcileResult.AppliedInitial));
            Assert.That(_updates.Count, Is.EqualTo(2));
        }

        [Test]
        public void RevisionComparisonDoesNotWrapAtUlongLimit()
        {
            _reconciler.BeginMission(ulong.MaxValue, ulong.MaxValue);
            Assert.That(_reconciler.Apply(State(revision: ulong.MaxValue - 1,
                session: ulong.MaxValue, epoch: ulong.MaxValue)), Is.EqualTo(MissionReconcileResult.AppliedInitial));
            Assert.That(_reconciler.Apply(State(revision: ulong.MaxValue,
                session: ulong.MaxValue, epoch: ulong.MaxValue)), Is.EqualTo(MissionReconcileResult.AppliedUpdate));
            Assert.That(_reconciler.Apply(State(revision: 0,
                session: ulong.MaxValue, epoch: ulong.MaxValue)), Is.EqualTo(MissionReconcileResult.ObsoleteRevision));
            AssertUnchanged(ulong.MaxValue, 2);
        }

        private void Begin() => _reconciler.BeginMission(1, 1);

        private void AssertUnchanged(ulong revision, int eventCount)
        {
            Assert.That(_reconciler.HasSnapshot, Is.True);
            Assert.That(_reconciler.Snapshot.Revision, Is.EqualTo(revision));
            Assert.That(_updates.Count, Is.EqualTo(eventCount));
        }

        private static NetworkMissionSnapshot State(ulong revision = 0, ulong session = 1, ulong epoch = 1,
            bool firstActive = false, bool secondActive = false, float firstProgress = 0f, float secondProgress = 0f,
            bool completed = false, double time = 0d, ulong firstId = 10, ulong secondId = 20)
            => new NetworkMissionSnapshot(session, epoch, revision,
                new NetworkObjectiveSnapshot(firstId, firstActive, firstActive ? 1f : firstProgress),
                new NetworkObjectiveSnapshot(secondId, secondActive, secondActive ? 1f : secondProgress), completed, time);
    }
}
