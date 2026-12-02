using System;
using Fracture.Contracts;
using Fracture.QA;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class EquivalenceDevicePrologueTests
    {
        private static SimulationStep Step(double time) => new SimulationStep((ulong)Math.Round(time * 64), 1f / 64, time);

        [TestCase("T1", false), TestCase("T1", true), TestCase("T12a", false), TestCase("T12a", true)]
        public void CollectionPrecedesTheUnchangedFirstShotAndScenarioClock(string scenario, bool projected)
        {
            var rules = DeviceTestData.Rules();
            var sequence = new EquivalenceInputSequence(scenario, continuous: !projected);
            sequence.RequireDevicePrologue();
            var prologue = sequence.DevicePrologue;
            var clock = new EquivalenceObservationClock();
            prologue.Observe(rules.Snapshot, Step(0), false);
            Assert.That(prologue.Target, Is.EqualTo(1001));
            for (int second = 1; second <= 8; ++second)
            {
                prologue.Observe(rules.Snapshot, Step(second), true);
                var input = projected ? sequence.SampleProjected(Step(second)) : sequence.Sample(Step(second));
                clock.Observe(0, Step(second), !sequence.PreparingDevice);
                Assert.That(input.InteractHeld, Is.True, "E se mantiene sin conceder nada localmente.");
                Assert.That(input.AbilityPressed || input.JumpPressed || input.RetryHeld, Is.False);
                Assert.That(sequence.Time, Is.Zero);
                Assert.That(sequence.ElapsedTime, Is.Zero);
                Assert.That(clock.Time, Is.Zero);
            }
            Assert.That(DeviceTestData.Collect(rules, 1001), Is.EqualTo(DevicePickupReason.Accepted));
            prologue.Observe(rules.Snapshot, Step(9), true);
            Assert.That(prologue.Target, Is.EqualTo(1002));
            Assert.That(prologue.Interact, Is.False, "No transferir el E anterior a la siguiente pieza.");
            Assert.That(sequence.PreparingDevice, Is.True);
            Assert.That(DeviceTestData.Collect(rules, 1002), Is.EqualTo(DevicePickupReason.Accepted));
            clock.Observe(0, Step(10), measuring: false);
            Assert.That(prologue.Observe(rules.Snapshot, Step(10), false), Is.EqualTo("ready"));
            Assert.That(sequence.Sample(Step(10)).AbilityPressed, Is.False);
            double fireAt = sequence.Legs[0].FireAt;
            var shot = projected ? sequence.SampleProjected(Step(10 + fireAt)) : sequence.Sample(Step(10 + fireAt));
            Assert.That(shot.AbilityPressed, Is.True);
            Assert.That(shot.AbilitySequence, Is.EqualTo(1));
            Assert.That(shot.InteractHeld, Is.False);
            Assert.That(sequence.Sample(Step(10 + fireAt + .02)).AbilityPressed, Is.False);
            sequence.Clock(Step(70)); clock.Observe(0, Step(70));
            Assert.That(clock.Time, Is.EqualTo(60));
            if (scenario == "T12a")
            {
                Assert.That(EquivalenceSequence.Duration(scenario), Is.EqualTo(60));
                Assert.That(sequence.Time, Is.EqualTo(60));
                Assert.That(sequence.Finished, Is.True);
            }
            Assert.That(sequence.Legs[0].Seconds, Is.EqualTo(3), "La recogida no amplía C1.");
        }

        [TestCase(false), TestCase(true)]
        public void ObserverWaitsForTheAuthorityPhotoIncludingClientReplication(bool clientReplica)
        {
            var rules = DeviceTestData.Rules();
            var source = new EquivalenceInputSequence("Quieto"); source.RequireDevicePrologue();
            var replica = new DeviceAssemblyReplica();
            var empty = rules.Snapshot;
            Assert.That(source.DevicePrologue.Observe(empty, Step(0), true), Is.EqualTo("waiting"));
            DeviceTestData.Collect(rules, 1001); DeviceTestData.Collect(rules, 1002);
            // La autoridad ya terminó, pero el cliente sigue viendo la foto anterior.
            source.DevicePrologue.Observe(empty, Step(5), true);
            var waiting = source.Sample(Step(5));
            Assert.That(waiting.InteractHeld || waiting.AbilityPressed, Is.False);
            Assert.That(source.DevicePrologue.Target, Is.Zero);
            Assert.That(source.PreparingDevice, Is.True);
            var state = rules.Snapshot;
            if (clientReplica)
            {
                Assert.That(replica.TryApply(state.Catalog, state.Level, state.Epoch, true,
                    state.Catalog.Signature, new ulong[] { 1001, 1002 }), Is.True);
                state = replica.Snapshot;
            }
            Assert.That(source.DevicePrologue.Observe(state, Step(6), false), Is.EqualTo("ready"));
            Assert.That(source.PreparingDevice, Is.False);
            Assert.That(source.Sample(Step(6)).InteractHeld, Is.False);
        }

        [Test]
        public void FutureTeleportPollsCannotStartTheClockOrConfirmAssembly()
        {
            var source = new EquivalenceInputSequence("T1"); source.RequireDevicePrologue();
            var rules = DeviceTestData.Rules();
            source.DevicePrologue.Observe(rules.Snapshot, Step(0), false);
            for (int second = 1; second <= 100; ++second)
            {
                var frame = source.SampleProjected(Step(second));
                Assert.That(frame.AbilityPressed || frame.InteractHeld, Is.False);
            }
            Assert.That(source.Time, Is.Zero); Assert.That(source.Index, Is.Zero);
            Assert.That(source.DevicePrologue.Elapsed, Is.Zero);
            DeviceTestData.Collect(rules, 1001); DeviceTestData.Collect(rules, 1002);
            source.DevicePrologue.Observe(rules.Snapshot, Step(4), false);
            Assert.That(source.Sample(Step(4)).AbilityPressed, Is.False);
            Assert.That(source.SampleProjected(Step(6.2)).AbilityPressed, Is.True);
        }

        [Test]
        public void ClientHoldsEWithoutWalkingAgainWhileTheAssemblyPhotoIsInTransit()
        {
            var rules = DeviceTestData.Rules(); DeviceTestData.Collect(rules, 1001);
            var source = new EquivalenceInputSequence("T1"); source.RequireDevicePrologue();
            var prologue = source.DevicePrologue;
            prologue.Observe(rules.Snapshot, Step(0), false);
            prologue.Observe(rules.Snapshot, Step(1), true);
            Assert.That(source.Sample(Step(1)).InteractHeld, Is.True);
            // Foto parcial aún vigente localmente, avatar ya colocado en C1 por el host.
            prologue.Observe(rules.Snapshot, Step(2), false);
            Assert.That(prologue.Interact, Is.True);
            Assert.That(source.PreparingDevice, Is.True);
            Assert.That(source.SampleProjected(Step(10)).AbilityPressed, Is.False);
        }

        [TestCase(0), TestCase(1), TestCase(2), TestCase(3)]
        public void UnrestrictedUninitializedWrongLevelAndMissingCatalogCannotConfirm(int invalid)
        {
            var catalog = DeviceTestData.Catalog();
            var state = invalid == 0 ? DeviceAssemblySnapshot.Unrestricted
                : new DeviceAssemblySnapshot(invalid == 3 ? null : catalog,
                    invalid == 2 ? LevelId.N2 : LevelId.N1, invalid == 1 ? 0UL : 10UL, true,
                    new ulong[] { 1001, 1002 });
            Assert.That(EquivalenceDevicePrologue.Confirmed(state), Is.False);
            var prologue = new EquivalenceDevicePrologue(false);
            prologue.Observe(state, Step(0), true);
            Assert.That(prologue.Observe(state, Step(45), true), Is.EqualTo("timeout"));
            Assert.That(prologue.Ready || prologue.Interact, Is.False);
            Assert.That(prologue.Failure, Is.EqualTo("timeout_dispositivo"));
        }

        [Test]
        public void ExistingAuthoritativeAssemblySkipsCollectionWithoutChangingTheBlock()
        {
            var rules = DeviceTestData.Rules();
            DeviceTestData.Collect(rules, 1001); DeviceTestData.Collect(rules, 1002);
            var prologue = new EquivalenceDevicePrologue(true);
            Assert.That(prologue.Observe(rules.Snapshot, Step(0), false), Is.EqualTo("ready"));
            Assert.That(prologue.Interact, Is.False);
            Assert.That(rules.Snapshot.BlockingEnabled, Is.True);
            Assert.That(rules.Snapshot.Count, Is.EqualTo(2));
        }

        [TestCase(1001UL, 1002UL), TestCase(1002UL, 1001UL)]
        public void PartialAssemblyTargetsOnlyTheMissingPieceAndWaitsForConfirmation(ulong collected, ulong missing)
        {
            var rules = DeviceTestData.Rules(); DeviceTestData.Collect(rules, collected);
            var prologue = new EquivalenceDevicePrologue(true);
            Assert.That(prologue.Observe(rules.Snapshot, Step(0), false), Is.EqualTo("waiting"));
            Assert.That(prologue.Target, Is.EqualTo(missing));
            Assert.That(prologue.Interact, Is.False);
            prologue.Observe(rules.Snapshot, Step(1), true);
            Assert.That(prologue.Interact, Is.True);
            Assert.That(rules.Snapshot.Count, Is.EqualTo(1), "Apuntar y mantener E no conceden la pieza.");
            Assert.That(prologue.Ready, Is.False);
            DeviceTestData.Collect(rules, missing);
            Assert.That(prologue.Observe(rules.Snapshot, Step(2), false), Is.EqualTo("ready"));
            Assert.That(prologue.Interact, Is.False);
        }

        [Test]
        public void UninitializedSnapshotDoesNotMoveOrInteractUntilTheAdapterPublishes()
        {
            var rules = DeviceTestData.Rules();
            var pending = new DeviceAssemblySnapshot(rules.Snapshot.Catalog, LevelId.N1, 0, true, null);
            var source = new EquivalenceInputSequence("T1"); source.RequireDevicePrologue();
            source.DevicePrologue.Observe(pending, Step(0), false);
            Assert.That(source.DevicePrologue.Target, Is.Zero);
            Assert.That(source.Sample(Step(0)).InteractHeld, Is.False);
            source.DevicePrologue.Observe(rules.Snapshot, Step(1), true);
            Assert.That(source.DevicePrologue.Target, Is.EqualTo(1001));
            Assert.That(source.Sample(Step(1)).InteractHeld, Is.False, "La llegada anterior no corresponde al nuevo destino.");
            Assert.That(source.Time, Is.Zero);
        }

        [Test]
        public void RepeatedObservationAtTheFirstTickDoesNotResetArrivalOrDuplicateWaiting()
        {
            var rules = DeviceTestData.Rules();
            var prologue = new EquivalenceDevicePrologue(true);
            Assert.That(prologue.Observe(rules.Snapshot, Step(0), false), Is.EqualTo("waiting"));
            Assert.That(prologue.Observe(rules.Snapshot, Step(0), true), Is.Null);
            Assert.That(prologue.Interact, Is.True);
            Assert.That(prologue.Observe(rules.Snapshot, Step(0), false), Is.Null);
            Assert.That(prologue.Interact, Is.True);
            Assert.That(prologue.Ready, Is.False);
        }

        [TestCase(-3.5f), TestCase(3.5f)]
        public void ApproachStaysSouthOfTheVisualAndArrivalRequiresGroundHeight(float x)
        {
            var aim = new Vector3(x, .8f, 7.5f);
            Vector3 approach = EquivalenceDevicePrologue.Approach(aim);
            Assert.That(approach.x, Is.EqualTo(x));
            Assert.That(approach.y, Is.Zero);
            Assert.That(approach.z, Is.EqualTo(5.8f).Within(.001));
            Assert.That(EquivalenceDevicePrologue.Arrived(approach, approach), Is.True);
            Assert.That(EquivalenceDevicePrologue.Arrived(approach + Vector3.up, approach), Is.False);
            Assert.That(EquivalenceDevicePrologue.Arrived(approach + Vector3.right * .1f, approach), Is.False);
        }

        [Test]
        public void RestartRevokesReadinessAndExcludesAnotherPrologueFromObservationTime()
        {
            var rules = DeviceTestData.Rules();
            var source = new EquivalenceInputSequence("T6"); source.RequireDevicePrologue();
            DeviceTestData.Collect(rules, 1001); DeviceTestData.Collect(rules, 1002);
            source.DevicePrologue.Observe(rules.Snapshot, Step(0), false);
            source.Clock(Step(0)); source.Clock(Step(3)); source.ResumeAfterRestart();
            rules.RestartLevel(11);
            var clock = new EquivalenceObservationClock(); clock.Observe(0, Step(0)); clock.Observe(0, Step(3));
            clock.Observe(1, Step(0), false); clock.Observe(1, Step(10), false);
            source.DevicePrologue.Observe(rules.Snapshot, Step(10), false);
            Assert.That(source.PreparingDevice, Is.True);
            Assert.That(source.SampleProjected(Step(20)).RetryHeld, Is.False);
            Assert.That(clock.Time, Is.EqualTo(3));
            clock.Observe(1, Step(11)); Assert.That(clock.Time, Is.EqualTo(4));
        }
    }
}
