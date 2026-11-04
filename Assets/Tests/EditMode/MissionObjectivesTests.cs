using System;
using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Missions;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class MissionObjectivesTests
    {
        private static readonly ObjectiveId A = new ObjectiveId(1), B = new ObjectiveId(2);
        private static readonly PlayerId P1 = new PlayerId(1), P2 = new PlayerId(2);
        private static SimulationStep Step(ulong tick, float delta = 0.25f)
            => new SimulationStep(tick, delta, tick * (double)delta);
        private static ValidatedInteraction Held(PlayerId player, ulong tick, ulong generation = 1,
            bool held = true) => new ValidatedInteraction(player, generation, Step(tick), held);

        [Test]
        public void InitialSnapshotHasBothIdsZeroProgressClosedExitAndRevisionZero()
        {
            var mission = new MissionObjectives(A, B, 1f);
            MissionSnapshot snapshot = mission.Snapshot;
            Assert.That(snapshot.First.Id, Is.EqualTo(A));
            Assert.That(snapshot.Second.Id, Is.EqualTo(B));
            Assert.That(snapshot.First.Progress, Is.Zero);
            Assert.That(snapshot.Second.Progress, Is.Zero);
            Assert.That(snapshot.ActivatedCount, Is.Zero);
            Assert.That(snapshot.ExitOpen, Is.False);
            Assert.That(snapshot.Revision, Is.Zero);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BothOrdersOpenOnlyAfterSecondObjective(bool reversed)
        {
            var mission = new MissionObjectives(A, B, 0f);
            mission.TryInteract(reversed ? B : A, Held(P1, 0));
            Assert.That(mission.Snapshot.ActivatedCount, Is.EqualTo(1));
            Assert.That(mission.Snapshot.ExitOpen, Is.False);
            mission.TryInteract(reversed ? A : B, Held(P1, 1));
            Assert.That(mission.Snapshot.ActivatedCount, Is.EqualTo(2));
            Assert.That(mission.Snapshot.ExitOpen, Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TwoPlayersInSameStepAreResolvedOncePerObjective(bool sameObjective)
        {
            var mission = new MissionObjectives(A, B, 0f);
            int changes = 0;
            mission.ObjectiveStateChanged += _ => ++changes;
            Assert.That(mission.TryInteract(A, Held(P1, 0)).Reason, Is.EqualTo(InteractionReason.Activated));
            InteractionResult result = mission.TryInteract(sameObjective ? A : B, Held(P2, 0));
            mission.EndStep(Step(0));
            Assert.That(result.Reason, Is.EqualTo(sameObjective ? InteractionReason.AlreadyActive : InteractionReason.Activated));
            Assert.That(changes, Is.EqualTo(sameObjective ? 1 : 2));
            Assert.That(mission.Snapshot.ActivatedCount, Is.EqualTo(changes));
        }

        [Test]
        public void PlayerProgressIsIndependentAndNeverAddedTogether()
        {
            var mission = new MissionObjectives(A, B, 1f);
            for (ulong tick = 0; tick < 2; ++tick)
            {
                mission.TryInteract(A, Held(P1, tick));
                mission.TryInteract(A, Held(P2, tick));
                mission.EndStep(Step(tick));
            }
            Assert.That(mission.GetState(A, P1).Progress, Is.EqualTo(0.5f));
            Assert.That(mission.GetState(A, P2).Progress, Is.EqualTo(0.5f));
            Assert.That(mission.Snapshot.First.Progress, Is.EqualTo(0.5f));
            Assert.That(mission.Snapshot.First.IsActivated, Is.False);
            mission.TryInteract(A, Held(P2, 2));
            mission.EndStep(Step(2));
            Assert.That(mission.GetState(A, P1).Progress, Is.Zero);
            Assert.That(mission.GetState(A, P2).Progress, Is.EqualTo(0.75f));
            mission.TryInteract(A, Held(P2, 3));
            Assert.That(mission.Snapshot.First.IsActivated, Is.True);
        }

        [Test]
        public void DuplicateDoesNotAdvanceHoldOrEmitAnotherEvent()
        {
            var mission = new MissionObjectives(A, B, 1f);
            int changes = 0;
            mission.ObjectiveStateChanged += _ => ++changes;
            mission.TryInteract(A, Held(P1, 0));
            for (int i = 0; i < 10; ++i)
                Assert.That(mission.TryInteract(A, Held(P1, 0)).Reason, Is.EqualTo(InteractionReason.Obsolete));
            Assert.That(mission.GetState(A, P1).Progress, Is.EqualTo(0.25f));
            Assert.That(changes, Is.EqualTo(1));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void MissingStepReleaseOrCancellationRestartsOnlyThatPlayer(int interruption)
        {
            var mission = new MissionObjectives(A, B, 1f);
            mission.TryInteract(A, Held(P1, 0));
            mission.TryInteract(A, Held(P2, 0));
            mission.EndStep(Step(0));
            mission.TryInteract(A, Held(P2, 1));
            if (interruption == 1) mission.TryInteract(A, Held(P1, 1, held: false));
            if (interruption == 2) mission.CancelInteraction(A, P1, 1);
            mission.EndStep(Step(1));
            Assert.That(mission.GetState(A, P1).Progress, Is.Zero);
            Assert.That(mission.GetState(A, P2).Progress, Is.EqualTo(0.5f));
            mission.TryInteract(A, Held(P1, 2));
            Assert.That(mission.GetState(A, P1).Progress, Is.EqualTo(0.25f));
        }

        [Test]
        public void SkippedTicksCannotCompleteEvenWithoutEndStep()
        {
            var mission = new MissionObjectives(A, B, 1f);
            mission.TryInteract(A, Held(P1, 0));
            mission.TryInteract(A, Held(P1, 100));
            Assert.That(mission.GetState(A, P1).Progress, Is.EqualTo(0.25f));
        }

        [Test]
        public void NewGenerationRestartsAndOldGenerationCannotCancelOrAdvance()
        {
            var mission = new MissionObjectives(A, B, 1f);
            mission.TryInteract(A, Held(P1, 0));
            mission.TryInteract(A, Held(P1, 1, 2));
            Assert.That(mission.GetState(A, P1).Progress, Is.EqualTo(0.25f));
            Assert.That(mission.TryInteract(A, Held(P1, 2, 1)).Reason, Is.EqualTo(InteractionReason.Obsolete));
            mission.CancelInteraction(A, P1, 1);
            Assert.That(mission.GetState(A, P1).Progress, Is.EqualTo(0.25f));
        }

        [Test]
        public void ClosedStepAndBackwardTimeCannotMutateProgress()
        {
            var mission = new MissionObjectives(A, B, 1f);
            mission.TryInteract(A, Held(P1, 2));
            var backward = new ValidatedInteraction(P1, 1, new SimulationStep(3, 0.25f, 0), true);
            Assert.That(mission.TryInteract(A, backward).Reason, Is.EqualTo(InteractionReason.Obsolete));
            mission.EndStep(Step(2));
            Assert.That(mission.TryInteract(B, Held(P2, 2)).Reason, Is.EqualTo(InteractionReason.Obsolete));
            Assert.That(mission.Snapshot.Second.Progress, Is.Zero);
        }

        [Test]
        public void CompletionIsPermanentAndIdempotentAfterInterruptions()
        {
            var mission = new MissionObjectives(A, B, 0f);
            mission.TryInteract(A, Held(P1, 0));
            ulong revision = mission.Snapshot.Revision;
            mission.CancelInteraction(A, P1, 1);
            mission.EndStep(Step(1));
            Assert.That(mission.TryInteract(A, Held(P2, 2)).Reason, Is.EqualTo(InteractionReason.AlreadyActive));
            Assert.That(mission.TryInteract(A, Held(P1, 3, held: false)).Reason, Is.EqualTo(InteractionReason.AlreadyActive));
            Assert.That(mission.Snapshot.First.Progress, Is.EqualTo(1f));
            Assert.That(mission.Snapshot.Revision, Is.EqualTo(revision));
        }

        [Test]
        public void ZeroDurationStillRequiresHeldAndValidPlayer()
        {
            var mission = new MissionObjectives(A, B, 0f);
            Assert.That(mission.TryInteract(A, Held(default, 0)).Reason, Is.EqualTo(InteractionReason.Invalid));
            Assert.That(mission.TryInteract(A, Held(P1, 0, 0)).Reason, Is.EqualTo(InteractionReason.Invalid));
            Assert.That(mission.TryInteract(A, Held(P1, 0, held: false)).Reason, Is.EqualTo(InteractionReason.Interrupted));
            Assert.That(mission.Snapshot.ActivatedCount, Is.Zero);
            Assert.That(mission.TryInteract(A, Held(P1, 1)).Reason, Is.EqualTo(InteractionReason.Activated));
        }

        [Test]
        public void FiftyFixedStepsCompleteOneSecondWithoutExtraHoldDelay()
        {
            var mission = new MissionObjectives(A, B, 1f);
            for (ulong tick = 0; tick < 50; ++tick)
            {
                mission.TryInteract(A, new ValidatedInteraction(P1, 1, Step(tick, 0.02f), true));
                mission.EndStep(Step(tick, 0.02f));
                Assert.That(mission.Snapshot.First.IsActivated, Is.EqualTo(tick == 49));
            }
        }

        [Test]
        public void EventsAndSnapshotsOnlyDescribeRealVisibleChangesWithIncreasingRevision()
        {
            var mission = new MissionObjectives(A, B, 1f);
            var changes = new List<ObjectiveStateChanged>();
            var snapshots = new List<MissionSnapshot>();
            mission.ObjectiveStateChanged += changes.Add;
            mission.SnapshotChanged += snapshots.Add;
            mission.EndStep(Step(0)); // No progreso: ningún cambio.
            mission.TryInteract(A, Held(P1, 1));
            mission.TryInteract(A, Held(P2, 1)); // Mismo máximo visible: ningún cambio extra.
            mission.EndStep(Step(1));
            mission.EndStep(Step(1));
            mission.EndStep(Step(2)); // Ambos interrumpidos: un único reinicio visible.
            mission.CancelInteraction(A, P1, 1);
            Assert.That(changes.Count, Is.EqualTo(2));
            Assert.That(snapshots.Count, Is.EqualTo(2));
            Assert.That(changes[0].Previous.Progress, Is.Zero);
            Assert.That(changes[0].Current.Progress, Is.EqualTo(0.25f));
            Assert.That(changes[1].Current.Progress, Is.Zero);
            for (int i = 0; i < changes.Count; ++i)
            {
                Assert.That(changes[i].Revision, Is.EqualTo((ulong)i + 1));
                Assert.That(snapshots[i].Revision, Is.EqualTo(changes[i].Revision));
            }
        }

        [Test]
        public void UnknownObjectiveIsRejectedAndSnapshotIsAValueCopy()
        {
            var mission = new MissionObjectives(A, B, 0f);
            MissionSnapshot initial = mission.Snapshot;
            Assert.That(mission.TryInteract(new ObjectiveId(999), Held(P1, 0)).Reason,
                Is.EqualTo(InteractionReason.UnknownObjective));
            Assert.That(mission.Snapshot.Revision, Is.Zero);
            mission.TryInteract(A, Held(P1, 0));
            Assert.That(initial.ActivatedCount, Is.Zero);
            Assert.That(initial.Revision, Is.Zero);
        }

        [TestCase(0UL, 2UL)]
        [TestCase(1UL, 0UL)]
        [TestCase(1UL, 1UL)]
        public void InvalidOrRepeatedIdsAreRejected(ulong first, ulong second)
            => Assert.Throws<ArgumentException>(() => new MissionObjectives(new ObjectiveId(first), new ObjectiveId(second), 1f));

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void InvalidDurationsAreRejected(float duration)
            => Assert.Throws<ArgumentOutOfRangeException>(() => new MissionObjectives(A, B, duration));

        [Test]
        public void UninitializedStepIsRejected()
        {
            var mission = new MissionObjectives(A, B, 1f);
            Assert.That(mission.TryInteract(A, new ValidatedInteraction(P1, 1, default, true)).Reason,
                Is.EqualTo(InteractionReason.Invalid));
            Assert.Throws<ArgumentException>(() => mission.EndStep(default));
        }
    }
}
