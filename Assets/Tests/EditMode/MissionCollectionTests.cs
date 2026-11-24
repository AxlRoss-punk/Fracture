using System;
using System.Linq;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class MissionCollectionTests
    {
        private static ObjectiveId Id(int value) => new ObjectiveId((ulong)value);
        private static ObjectiveSourceId Source(int value) => new ObjectiveSourceId((ulong)value);
        private static MissionMilestone Milestone(int id, int dependency = 0)
            => new MissionMilestone(Id(id), "Hito " + id, Source(id), Id(dependency));
        private static MissionMilestone[] Chain(int count = 3)
            => Enumerable.Range(1, count).Select(i => Milestone(i, i - 1)).ToArray();
        private static ValidatedMilestone Signal(int id, ulong tick = 1, ulong epoch = 1, int? source = null)
            => new ValidatedMilestone(Id(id), Source(source ?? id), epoch, tick);
        private static ObjectiveId[] Ids(MissionMilestone[] definitions) => definitions.Select(d => d.Id).ToArray();

        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(8)]
        public void CollectionOpensExitOnlyWhenEveryMilestoneIsValidated(int count)
        {
            var mission = new MissionObjectives(Chain(count));
            Assert.That(mission.Snapshot.Count, Is.EqualTo(count));
            Assert.That(mission.Snapshot.UsesCollection, Is.True);
            for (int i = 1; i <= count; ++i)
            {
                Assert.That(mission.Snapshot.ExitOpen, Is.False);
                Assert.That(mission.TryValidate(Signal(i)), Is.True);
                Assert.That(mission.Snapshot.ActivatedCount, Is.EqualTo(i));
            }
            Assert.That(mission.Snapshot.ExitOpen, Is.True);
        }

        [TestCase(0)] [TestCase(9)]
        public void CollectionRejectsOutOfBoundsCount(int count)
            => Assert.Throws<ArgumentException>(() => new MissionObjectives(Chain(count)));

        [Test]
        public void InvalidCatalogsFailBeforeStarting()
        {
            MissionMilestone[][] invalid = {
                new[] { Milestone(0) }, new[] { Milestone(1), Milestone(1) },
                new[] { Milestone(1, 9), Milestone(2) }, new[] { Milestone(1, 1) },
                new[] { Milestone(1, 2), Milestone(2, 1) },
                new[] { new MissionMilestone(Id(1), " ", Source(1)) },
                new[] { new MissionMilestone(Id(1), "Hito", default) }
            };
            foreach (var definitions in invalid) Assert.Throws<ArgumentException>(() => new MissionObjectives(definitions));
            Assert.Throws<ArgumentException>(() => new MissionObjectives(null));
            Assert.Throws<ArgumentException>(() => new MissionObjectives(Chain(), 0));
        }

        [Test]
        public void DependencyCanReferToLaterCatalogEntryAndOneSourceCanOwnSeveralMilestones()
        {
            var mission = new MissionObjectives(new[] {
                new MissionMilestone(Id(2), "Segundo", Source(1), Id(1)), Milestone(1) });
            Assert.That(mission.TryValidate(Signal(2, source: 1)), Is.False);
            Assert.That(mission.TryValidate(Signal(1)), Is.True);
            Assert.That(mission.TryValidate(Signal(2, source: 1)), Is.True);
            Assert.That(mission.Snapshot.ExitOpen, Is.True);
        }

        [Test]
        public void PrematureWrongSourceUnknownOldEpochAndOldStepSignalsNeverCredit()
        {
            var mission = new MissionObjectives(Chain());
            Assert.That(mission.TryValidate(Signal(2)), Is.False);
            Assert.That(mission.TryValidate(Signal(1, source: 2)), Is.False);
            Assert.That(mission.TryValidate(Signal(9)), Is.False);
            Assert.That(mission.TryValidate(Signal(1, epoch: 2)), Is.False);
            mission.EndStep(new SimulationStep(10, .02f, .2d));
            Assert.That(mission.TryValidate(Signal(1, tick: 9)), Is.False);
            Assert.That(mission.TryValidate(Signal(1, tick: 10)), Is.True);
            Assert.That(mission.Snapshot.ActivatedCount, Is.EqualTo(1)); // El evento prematuro de 2 no se encola.
        }

        [Test]
        public void PermanentMilestonesSurviveReleaseLifeChangeAndDisconnectionWithoutRepeatingEvents()
        {
            var mission = new MissionObjectives(Chain());
            int changes = 0, snapshots = 0;
            mission.ObjectiveStateChanged += _ => ++changes;
            mission.SnapshotChanged += _ => ++snapshots;
            mission.TryValidate(Signal(1));
            mission.CancelInteraction(Id(1), new PlayerId(1), 2);
            mission.UnregisterPlayer(new PlayerId(1));
            mission.EndStep(new SimulationStep(20, .02f, .4d));
            Assert.That(mission.TryValidate(Signal(1, tick: 20)), Is.False);
            Assert.That(mission.GetState(Id(1), new PlayerId(2)).IsActivated, Is.True);
            Assert.That(changes, Is.EqualTo(1)); Assert.That(snapshots, Is.EqualTo(1));
            Assert.That(mission.Snapshot.Revision, Is.EqualTo(1));
        }

        [Test]
        public void FullResetClearsMilestonesAndRejectsPriorEpochEvenOnSameTick()
        {
            var mission = new MissionObjectives(Chain());
            mission.TryValidate(Signal(1, tick: 100));
            MissionSnapshot old = mission.Snapshot;
            mission.ResetCollection(2);
            Assert.That(mission.Snapshot.ActivatedCount, Is.Zero);
            Assert.That(mission.Snapshot.Epoch, Is.EqualTo(2));
            Assert.That(mission.TryValidate(Signal(1, tick: 100)), Is.False);
            Assert.That(mission.TryValidate(Signal(1, tick: 1, epoch: 2)), Is.True);
            Assert.That(old.First.IsActivated, Is.True);
            Assert.Throws<ArgumentException>(() => mission.ResetCollection(2));
        }

        [TestCase(false)] [TestCase(true)]
        public void AuthoritativeSignalsPublishOnlyAfterFullRestartArbitration(bool restarting)
        {
            var mission = new MissionObjectives(Chain());
            int events = 0;
            mission.ObjectiveStateChanged += _ => ++events;
            Assert.That(mission.QueueValidated(Signal(1)), Is.True);
            Assert.That(mission.QueueValidated(Signal(1)), Is.False);
            Assert.That(mission.Snapshot.ActivatedCount, Is.Zero);
            mission.FlushValidated(new SimulationStep(1, .02f, .02d), restarting);
            Assert.That(mission.Snapshot.First.IsActivated, Is.EqualTo(!restarting));
            Assert.That(events, Is.EqualTo(restarting ? 0 : 1));
        }

        [Test]
        public void FullResetAndStepBoundaryDiscardQueuedSignalsInsteadOfReplayingThem()
        {
            var mission = new MissionObjectives(Chain());
            mission.QueueValidated(Signal(1)); mission.ResetCollection(2);
            mission.FlushValidated(new SimulationStep(1, .02f, .02d));
            Assert.That(mission.Snapshot.ActivatedCount, Is.Zero);
            mission.QueueValidated(Signal(1, epoch: 2));
            mission.FlushValidated(new SimulationStep(2, .02f, .04d));
            Assert.That(mission.Snapshot.ActivatedCount, Is.Zero);
        }

        [Test]
        public void QueuedSignalsStillRequireTheirAuthoritativeSourceAndDependencyInOrder()
        {
            var mission = new MissionObjectives(Chain());
            Assert.That(mission.QueueValidated(Signal(1, source: 2)), Is.False);
            Assert.That(mission.QueueValidated(Signal(1, epoch: 2)), Is.False);
            Assert.That(mission.QueueValidated(Signal(2)), Is.True);
            Assert.That(mission.QueueValidated(Signal(1)), Is.True);
            mission.FlushValidated(new SimulationStep(1, .02f, .02d));
            Assert.That(mission.Snapshot.ActivatedCount, Is.EqualTo(1));
            Assert.That(mission.QueueValidated(Signal(2, tick: 2)), Is.True);
            Assert.That(mission.QueueValidated(Signal(3, tick: 2)), Is.True);
            mission.FlushValidated(new SimulationStep(2, .02f, .04d));
            Assert.That(mission.Snapshot.ExitOpen, Is.True);
        }

        [Test]
        public void SnapshotOwnsItsValueAndCompletionFreezesFurtherSignals()
        {
            var definitions = Chain();
            var mission = new MissionObjectives(definitions);
            definitions[0] = Milestone(8);
            Assert.That(mission.TryValidate(Signal(1)), Is.True);
            var states = new[] { mission.Snapshot.First };
            var snapshot = new MissionSnapshot(states, 1, 1);
            states[0] = default;
            Assert.That(snapshot.First.Id, Is.EqualTo(Id(1)));
            mission.Complete();
            Assert.That(mission.TryValidate(Signal(2)), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => { var ignored = snapshot[1]; });
        }

        [Test]
        public void LateJoinRestoresAllEightStatesLabelsAndDependenciesWithoutAValidationEvent()
        {
            var definitions = Chain(8);
            var mission = new MissionObjectives(definitions);
            int events = 0;
            mission.ObjectiveStateChanged += _ => ++events;
            for (int i = 1; i <= 7; ++i) mission.TryValidate(Signal(i));
            var replica = new MissionCollectionReplica();
            Assert.That(replica.TryApply(definitions, Ids(definitions), 127, 1, 7), Is.True);
            Assert.That(replica.Snapshot.ActivatedCount, Is.EqualTo(7));
            Assert.That(replica.Snapshot[7].Dependency, Is.EqualTo(Id(7)));
            Assert.That(replica.Snapshot[7].Source, Is.EqualTo(Source(8)));
            Assert.That(replica.Snapshot[7].Label, Is.EqualTo("Hito 8"));
            Assert.That(replica.Snapshot.ExitOpen, Is.False);
            Assert.That(events, Is.EqualTo(7));
        }

        [Test]
        public void ReplicaAcceptsNewEpochAndRejectsOldOrRegressingOrIncoherentSnapshots()
        {
            var definitions = Chain(); var ids = Ids(definitions);
            var replica = new MissionCollectionReplica();
            Assert.That(replica.TryApply(definitions, ids, 3, 1, 4), Is.True);
            Assert.That(replica.TryApply(definitions, ids, 1, 1, 3), Is.False);
            Assert.That(replica.TryApply(definitions, ids, 7, 1, 4), Is.False);
            Assert.That(replica.TryApply(definitions, ids, 1, 1, 5), Is.False);
            Assert.That(replica.TryApply(definitions, ids, 0, 2, 0), Is.True);
            Assert.That(replica.TryApply(definitions, ids, 7, 1, 999), Is.False);
            Assert.That(replica.TryApply(definitions, ids, 2, 2, 1), Is.False); // Dependencia sin acreditar.
            Assert.That(replica.TryApply(definitions, ids, 8, 2, 1), Is.False); // Bits fuera de la colección.
            Assert.That(replica.TryApply(definitions, ids, 3, 2, 1, completed: true), Is.False);
            ids[0] = Id(9);
            Assert.That(replica.TryApply(definitions, ids, 1, 2, 1), Is.False);
            Assert.That(replica.Snapshot.ActivatedCount, Is.Zero);
        }

        [Test]
        public void CollectionHudListsEachLabelAndExitWaitsForLastMilestone()
        {
            var mission = new MissionObjectives(Chain());
            mission.TryValidate(Signal(1));
            string text = HudPresentation.Objective(mission.Snapshot);
            Assert.That(text, Does.Contain("Objetivos 1/3\n[x] Hito 1\n[ ] Hito 2\n[ ] Hito 3"));
            Assert.That(text, Does.Not.Contain("Llega a la salida"));
            mission.TryValidate(Signal(2)); mission.TryValidate(Signal(3));
            Assert.That(HudPresentation.Objective(mission.Snapshot), Does.Contain("Llega a la salida"));
        }

        [TestCase(false)] [TestCase(true)]
        public void OriginalTwoSlotsKeepIndependentOrderHoldProgressAndExactHud(bool reversed)
        {
            var mission = new MissionObjectives(Id(1), Id(2), .5f);
            var a = reversed ? Id(2) : Id(1); var b = reversed ? Id(1) : Id(2);
            Assert.That(mission.Snapshot.UsesCollection, Is.False);
            for (ulong tick = 0; tick < 2; ++tick)
            {
                mission.TryInteract(a, new ValidatedInteraction(new PlayerId(1), 1, new SimulationStep(tick, .25f, tick * .25d), true));
                mission.EndStep(new SimulationStep(tick, .25f, tick * .25d));
            }
            Assert.That(HudPresentation.Objective(mission.Snapshot), Is.EqualTo("Estabilizadores 1/2"));
            Assert.That(mission.TryValidate(Signal(2)), Is.False);
            for (ulong tick = 2; tick < 4; ++tick)
                mission.TryInteract(b, new ValidatedInteraction(new PlayerId(2), 1, new SimulationStep(tick, .25f, tick * .25d), true));
            Assert.That(HudPresentation.Objective(mission.Snapshot), Is.EqualTo("Estabilizadores 2/2 — Llega a la salida"));
        }
    }
}
