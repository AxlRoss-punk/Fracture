using Fracture.QA;
using Fracture.Contracts;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class N1bEvidenceTests
    {
        private static SimulationStep Step(int second) => new SimulationStep((ulong)second * 64, 1f / 64, second);

        [TestCase("Offline"), TestCase("Host")]
        public void CollectionLongerThanSentinelTimeoutCannotStartPreparationOrLoseItsShot(string role)
        {
            var rules = DeviceTestData.Rules();
            var preparation = new N1bDevicePreparation(LevelId.N1, collector: role != "Cliente");
            var prologue = preparation.Input.DevicePrologue;
            prologue.Observe(rules.Snapshot, Step(0), false);
            for (int second = 1; second <= 20; ++second)
            {
                prologue.Observe(rules.Snapshot, Step(second), true);
                var frame = preparation.Input.Sample(Step(second));
                Assert.That(frame.InteractHeld, Is.True);
                Assert.That(frame.AbilityPressed || frame.JumpPressed || frame.RetryHeld, Is.False);
                Assert.That(preparation.TryStart(Step(second), 100 + second, 32, true), Is.False);
                Assert.That(preparation.Elapsed(100 + second), Is.Zero);
                Assert.That(preparation.Input.Time, Is.Zero);
            }
            DeviceTestData.Collect(rules, 1001);
            prologue.Observe(rules.Snapshot, Step(21), true);
            Assert.That(prologue.Target, Is.EqualTo(1002));
            Assert.That(prologue.Interact, Is.False);
            DeviceTestData.Collect(rules, 1002);
            prologue.Observe(rules.Snapshot, Step(22), false);
            Assert.That(preparation.TryStart(Step(22), 122, 32, true), Is.True);
            Assert.That(preparation.ScheduledTick, Is.EqualTo(22 * 64 + 32));
            Assert.That(preparation.Elapsed(122), Is.Zero);
            Assert.That(preparation.Elapsed(132), Is.EqualTo(10), "El plazo original de S1 sigue siendo 10 s.");
            var shotClock = new N1bShotClock();
            Assert.That(shotClock.Fire(Step(22).Tick, (ulong)preparation.ScheduledTick), Is.False);
            Assert.That(shotClock.Fire((ulong)preparation.ScheduledTick, (ulong)preparation.ScheduledTick), Is.True);
            Assert.That(preparation.TryStart(Step(23), 123, 32, true), Is.False, "No reiniciar plazo ni flanco.");
            Assert.That(preparation.Elapsed(133), Is.EqualTo(11));
        }

        [TestCase(LevelId.N1, "b"), TestCase(LevelId.N1, "c")]
        [TestCase(LevelId.N2, "b"), TestCase(LevelId.N2, "c")]
        [TestCase(LevelId.N3, "b"), TestCase(LevelId.N3, "c")]
        public void ClientLoadWaitsForItsOwnReplicaAndPreservesTheSharedEpoch(LevelId level, string load)
        {
            var rules = DeviceTestData.Rules(level);
            if (level == LevelId.N1) { DeviceTestData.Collect(rules, 1001); DeviceTestData.Collect(rules, 1002); }
            var preparation = new N1bDevicePreparation(level, collector: false);
            var pending = new DeviceAssemblySnapshot(rules.Snapshot.Catalog, level, 0, true, null);
            var prologue = preparation.Input.DevicePrologue;
            prologue.Observe(pending, Step(0), false);
            prologue.Observe(pending, Step(12), true);
            Assert.That(preparation.TryStart(Step(12), 112, 128, false), Is.False);
            var frame = preparation.Input.Sample(Step(12));
            Assert.That(frame.InteractHeld || frame.AbilityPressed, Is.False, "Cliente T12" + load);
            Assert.That(prologue.Target, Is.Zero);
            Assert.That(preparation.Elapsed(112), Is.Zero);
            var replica = new DeviceAssemblyReplica();
            var state = rules.Snapshot;
            var accepted = new ulong[state.Count];
            for (int i = 0; i < accepted.Length; ++i) accepted[i] = state[i];
            Assert.That(replica.TryApply(state.Catalog, level, state.Epoch, true, state.Catalog.Signature, accepted), Is.True);
            Assert.That(prologue.Observe(replica.Snapshot, Step(13), false), Is.EqualTo("ready"));
            Assert.That(preparation.TryStart(Step(13), 113, 128, false), Is.True);
            Assert.That(preparation.ScheduledTick, Is.EqualTo(128), "No desincronizar las fases del host por réplica tardía.");
            Assert.That(preparation.Elapsed(113), Is.Zero);
            Assert.That(preparation.Input.Sample(Step(13)).InteractHeld, Is.False);
        }

        [TestCase(LevelId.N2, true), TestCase(LevelId.N2, false)]
        [TestCase(LevelId.N3, true), TestCase(LevelId.N3, false)]
        public void LaterBanksUseConfirmedInheritedAbilitiesWithoutRequiringUnusedCores(LevelId level, bool collector)
        {
            var rules = DeviceTestData.Rules(level);
            Assert.That(rules.Snapshot.IsAssembled, Is.False);
            Assert.That(rules.Snapshot.Allows(level == LevelId.N2 ? AbilityKind.Magnetism : AbilityKind.Wind), Is.False);
            var preparation = new N1bDevicePreparation(level, collector);
            var prologue = preparation.Input.DevicePrologue;
            Assert.That(prologue.PickupIds, Is.Empty, "N2/N3 no contienen recogibles 1001/1002.");
            Assert.That(prologue.Observe(rules.Snapshot, Step(0), false), Is.EqualTo("ready"));
            Assert.That(preparation.TryStart(Step(0), 100, 32, true), Is.True);
            Assert.That(rules.Snapshot.BlockingEnabled, Is.True);
            Assert.That(rules.Snapshot.HasPiece(level == LevelId.N2 ? 2001UL : 3001UL), Is.False);
        }

        [TestCase(LevelId.N1), TestCase(LevelId.N2), TestCase(LevelId.N3)]
        public void MissingPermissionsCannotStartEitherPreparationOrWarmup(LevelId level)
        {
            var rules = DeviceTestData.Rules(level);
            var preparation = new N1bDevicePreparation(level, collector: true);
            var incomplete = new DeviceAssemblySnapshot(rules.Snapshot.Catalog, level, 10, true, new ulong[] { 1001 });
            var prologue = preparation.Input.DevicePrologue;
            prologue.Observe(incomplete, Step(0), false);
            Assert.That(preparation.TryStart(Step(0), 100, 32, true), Is.False);
            Assert.That(prologue.Observe(incomplete, Step(45), true), Is.EqualTo("timeout"));
            Assert.That(preparation.TryStart(Step(45), 145, 32, false), Is.False);
            Assert.That(preparation.Elapsed(145), Is.Zero);
            Assert.That(preparation.Input.Sample(Step(45)).AbilityPressed, Is.False);
            Assert.That(prologue.Failure, Is.EqualTo("timeout_dispositivo"));
        }

        [Test]
        public void ANewCommandRequiresFreshConfirmationAndConfigurationFailuresStayClosed()
        {
            var rules = DeviceTestData.Rules();
            DeviceTestData.Collect(rules, 1001); DeviceTestData.Collect(rules, 1002);
            var preparation = new N1bDevicePreparation(LevelId.N1, true);
            preparation.Input.DevicePrologue.Observe(rules.Snapshot, Step(0), false);
            Assert.That(preparation.TryStart(Step(0), 100, 32, true), Is.True);
            var load = new N1bDevicePreparation(LevelId.N1, false);
            Assert.That(load.Started, Is.False);
            Assert.That(load.TryStart(Step(1), 101, 128, false), Is.False);
            load.Input.Fail("dispositivo_sin_bloqueo_o_configuracion");
            load.Input.DevicePrologue.Observe(rules.Snapshot, Step(2), false);
            Assert.That(load.TryStart(Step(2), 102, 128, false), Is.False);
        }

        [Test]
        public void SixtySecondsOfIdleOrOnlyInputsNeverPass()
        {
            var e = new N1bLoadEvidence();
            for (int i = 0; i < 60; ++i) e.Consumed(i);
            Assert.That(e.Verdict("b", 60), Does.StartWith("FALLA"));
        }
        [Test]
        public void EffectsOutsideWindowCannotFillMissingTail()
        {
            var e = new N1bLoadEvidence();
            for (int i = 0; i < 50; ++i) { e.Consumed(i); e.Effect(i, i % 2 == 0 ? "Push" : "Gravity"); }
            e.Consumed(60); e.Effect(60, "Push"); e.Effect(double.NaN, "Gravity");
            Assert.That(e.Verdict("b", 60), Does.StartWith("FALLA"));
        }
        [Test]
        public void BothAbilitiesAndEffectiveCoverageAreRequired()
        {
            var e = new N1bLoadEvidence();
            for (int i = 0; i < 6; ++i)
            {
                e.Consumed(i * 10 + 1); e.Effect(i * 10 + 1, "Push", "p" + i);
                e.Consumed(i * 10 + 4); e.Effect(i * 10 + 4, "Gravity", "g" + i);
            }
            Assert.That(e.Verdict("b", 59.9), Does.StartWith("SIN EVIDENCIA"));
            Assert.That(e.Verdict("b", 60), Is.EqualTo("PASA"));
            e.Effect(59, "Push", "p0");
            Assert.That(e.Verdict("b", 60), Does.StartWith("FALLA"));
        }
        [Test]
        public void RecoveryLoadRequiresAllFourActualEffects()
        {
            var e = new N1bLoadEvidence();
            for (int i = 0; i < 6; ++i)
            {
                e.Consumed(i * 10 + 1); e.Effect(i * 10 + 1, "Push");
                e.Effect(i * 10 + 2, "recovered"); e.Effect(i * 10 + 4, "downed");
            }
            Assert.That(e.Verdict("c", 60), Does.StartWith("FALLA"));
            for (int i = 0; i < 6; ++i) e.Effect(i * 10 + 7, "respawn");
            Assert.That(e.Verdict("c", 60), Is.EqualTo("PASA"));
        }
        [Test]
        public void RepeatedPollAndLatePollDoNotCreateExtraCommands()
        {
            var c = new N1bShotClock();
            Assert.That(c.Fire(100, 101), Is.False);
            Assert.That(c.Fire(101, 101), Is.True);
            Assert.That(c.Fire(101, 101), Is.True);
            Assert.That(c.Sequence, Is.EqualTo(1));
            Assert.That(c.Fire(102, 101), Is.False);
            Assert.That(c.Fire(110, 110), Is.True);
            Assert.That(c.Sequence, Is.EqualTo(2));
        }
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(0)]
        [TestCase(59.999)]
        public void InvalidDurationsCannotCertifyLoad(double duration)
        {
            Assert.That(new N1bLoadEvidence().Verdict("b", duration), Does.StartWith("SIN EVIDENCIA"));
        }
        [TestCase("b", "Gravity")]
        [TestCase("c", "recovered")]
        [TestCase("c", "downed")]
        [TestCase("c", "respawn")]
        public void LargeTotalsCannotHideAMissingTypeInLastInterval(string load, string missing)
        {
            var e = new N1bLoadEvidence();
            for (int i = 0; i < 6; ++i)
            {
                e.Consumed(i * 10 + 1);
                foreach (string kind in new[] { "Push", "Gravity", "recovered", "downed", "respawn" })
                {
                    if (i < 5 || kind != missing) e.Effect(i * 10 + 2, kind);
                    if (i == 0) for (int extra = 0; extra < 10; ++extra) e.Effect(3, kind);
                }
            }
            Assert.That(e.Verdict(load, 60), Does.StartWith("FALLA: intervalo sin efecto " + missing + " 5"));
        }
        [Test]
        public void UnknownEventsDoNotStandInForPhysicalEffects()
        {
            var e = new N1bLoadEvidence();
            for (int i = 0; i < 6; ++i) { e.Consumed(i * 10); e.Effect(i * 10, "Accepted"); }
            Assert.That(e.Verdict("b", 60), Does.StartWith("FALLA"));
            Assert.That(e.Verdict("unknown", 60), Does.StartWith("SIN EVIDENCIA"));
        }
        [Test]
        public void RepeatedCommandIsDuplicateEvenWhenReplayedInAnotherInterval()
        {
            var e = new N1bLoadEvidence();
            e.Effect(1, "Push", "actor:command=1;generation=0");
            e.Effect(51, "Push", "actor:command=1;generation=0");
            Assert.That(e.Pushes, Is.EqualTo(1));
            Assert.That(e.Duplicate, Is.True);
        }
        [Test]
        public void SameSequenceInAnotherLifeOrActorIsAnotherCommand()
        {
            var e = new N1bLoadEvidence();
            e.Effect(1, "Push", "local:command=1;generation=0");
            e.Effect(2, "Push", "peer:command=1;generation=0");
            e.Effect(3, "Push", "local:command=1;generation=1");
            Assert.That(e.Pushes, Is.EqualTo(3));
            Assert.That(e.Duplicate, Is.False);
        }
    }
}
