using System;
using System.Linq;
using Fracture.Contracts;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class D058QaClosureContractTests
    {
        private static D058QaPart[] Parts(int state = 0) => new ulong[] { 1001, 1002, 1003, 2001, 2002, 2003, 3001, 3002, 3003 }
            .Select(id => new D058QaPart { id = id, generation = 1, state = state }).ToArray();
        private static D058QaClosureSample Row(string scenario, string role, string label, int index)
        {
            return new D058QaClosureSample {
                scenario = scenario, role = role, operatorRole = role, label = label, process = "test-process",
                key = "fracture.qa.campaign.D058.synthetic." + role, room = "test", utcTicks = 10000000L * (index + 1), frame = index + 1,
                run = 58, epoch = 1, level = "N1", scene = "N1", phase = "Playing", recovery = "Playing", subject = 1,
                ready = true, compatible = true, authority = role != "Client", authorityRules = true, admission = true, focused = true,
                lives = 3, avatars = 1, runners = role == "Offline" ? 0 : 1, offline = role == "Offline" ? 1 : 0,
                actorCount = 3, inventory = "all-identities-and-generations", logical = "logical-state", world = "canonical-world",
                census = "declared-census", subscriptions = "declared-subscriptions", reserveHost = 70, reserveCompanion = 40,
                players = new[] { new D058QaActor { id = 1, local = true, active = true, generation = 1, health = 100, energy = 70 } }, parts = Parts()
            };
        }
        private static void Save(D058QaClosureSample s, ulong station = 581000)
        { s.saveRevision = s.durableRevision = 2; s.station = s.durableStation = station; s.durable = "slot-a/slot-b"; s.writeSucceeded = true; }
        private static D058QaClosureSample At(D058QaClosureSample[] rows, string label) => rows.Single(s => s.label == label);
        private static void Restore(D058QaClosureSample from, D058QaClosureSample to)
        { to.epoch = from.epoch + 1; to.anchor = to.station = from.station; to.saveRevision = from.saveRevision; to.canonical = true; to.lives = from.lives - 1; }

        // Datos fabricados: ejercitan el rechazo del contrato; no representan resultados en un Player.
        private static D058QaClosureSample[] Fixture(string scenario, string role = "Offline")
        {
            var rows = D058QaClosureContract.Steps(scenario).Select((label, i) => Row(scenario, role, label, i)).ToArray();
            if (scenario == "Q2" || scenario == "Q5a" || scenario.StartsWith("Q3", StringComparison.Ordinal) || scenario == "T1")
            {
                rows[0].players[0].energy = 100;
                foreach (var s in rows.Skip(1)) { s.permissions = 3; s.bosses = 1; s.baseShots = 1; s.trapChanges = 1; }
            }
            if (scenario == "Q2")
            {
                Save(At(rows, "savedN1")); Save(At(rows, "beforeExit")); Save(At(rows, "arrivedN2"));
                var n2 = At(rows, "arrivedN2"); n2.level = "N2"; n2.epoch = 2;
                n2 = At(rows, "savedN2"); Save(n2, 582000); n2.saveRevision = n2.durableRevision = 3; n2.level = "N2"; n2.epoch = 2;
            }
            if (scenario.StartsWith("Q3", StringComparison.Ordinal))
            {
                var end = At(rows, "returned"); end.epoch = 2; end.lives = 2; end.cause = "LevelRestart"; end.recoveryId = 1;
                var press = Row(scenario, role, "q3_press", 2); press.utcTicks += 100; press.deadline = 100;
                press.inputTick = scenario == "Q3early" ? 92 : scenario == "Q3late" ? 108 : 100;
                var request = Row(scenario, role, "restart_request", 2); request.utcTicks += 200;
                var check = Row(scenario, role, "q3_checked", 2); check.utcTicks += 300;
                rows = rows.Concat(new[] { press, request, check }).OrderBy(s => s.utcTicks).ToArray();
            }
            if (scenario == "Q4a")
            {
                foreach (var s in rows.Skip(1)) { s.ready = false; s.admission = false; }
                At(rows, "closedVictory").phase = "VictoryCountdown"; At(rows, "closedLoading").phase = "Loading";
                At(rows, "closedRestore").recovery = "Restoring"; At(rows, "closedGameOver").recovery = "GameOver";
            }
            if (scenario == "Q4b" || scenario == "Q6a")
            {
                var saved = At(rows, "saved"); Save(saved, 582001);
                var end = At(rows, scenario == "Q4b" ? "restored" : "resumed"); Restore(saved, end);
                if (scenario == "Q4b")
                {
                    var joined = At(rows, "joined"); Restore(saved, joined); joined.avatars = 2;
                    joined.players = new[] { joined.players[0], new D058QaActor { id = 2, active = true, generation = 1, energy = 40, health = 100 } };
                }
                else
                {
                    var changed = At(rows, "mutated"); changed.inventory = "other-generation"; changed.world = "moved"; changed.players[0].energy = 20;
                }
            }
            if (scenario == "Q5a")
            {
                Save(At(rows, "savedN1")); var cut = At(rows, "beforeClose"); Save(cut); cut.phase = "Loading"; cut.ready = false;
                var resumed = At(rows, "resumed"); Restore(At(rows, "savedN1"), resumed); resumed.process = "reopened";
                var extra = Row(scenario, role, "", 4); extra.process = "reopened"; rows = rows.Concat(new[] { extra }).ToArray();
            }
            if (scenario == "Q5b")
            {
                Save(At(rows, "saved")); At(rows, "clientSeed").durable = "existing-local-save";
                var end = At(rows, "clientMenu"); end.menu = true; end.ready = false; end.runners = end.avatars = end.offline = 0;
                end.players = new D058QaActor[0]; end.durable = "existing-local-save";
            }
            if (scenario == "Q6b")
            {
                for (int i = 1; i <= 10; ++i)
                {
                    var play = At(rows, "play" + i); play.run = (ulong)(58 + i); play.players[0].energy = 100;
                    var menu = At(rows, "menu" + i); menu.ready = false; menu.menu = true; menu.runners = menu.avatars = menu.offline = 0;
                    menu.players = new D058QaActor[0];
                }
            }
            if (scenario == "T1")
            {
                var grenade = At(rows, "grenadeReady"); grenade.grenade = true; grenade.parts[0].state = grenade.parts[1].state = 2;
                var recovered = At(rows, "grenadeRecovered"); foreach (var p in recovered.parts.Take(2)) { p.state = 1; p.generation = 2; p.bank = 1; }
                var flight = Row(scenario, role, "", 2); flight.utcTicks += 100; flight.flight = true;
                Save(At(rows, "saved")); var defeated = At(rows, "defeated"); defeated.lives = 2; defeated.epoch = 2; defeated.cause = "TeamDown";
                var n2 = At(rows, "N2boss"); n2.level = "N2"; n2.bosses = 3; n2.permissions = 7;
                var n3 = At(rows, "N3boss"); n3.level = "N3"; n3.bosses = 7; n3.permissions = 15;
                var final = At(rows, "final"); final.level = "N3"; final.phase = "Final"; final.weapons = 7; final.parts = Parts(3);
                rows = rows.Concat(new[] { flight }).OrderBy(s => s.utcTicks).ToArray();
            }
            if (scenario == "T1Synthetic") { foreach (var s in rows) { s.synthetic = true; s.level = "N2"; } rows.Last().charged = rows.Last().movingBodies = 1; }
            if (scenario == "Camouflage")
            {
                foreach (var s in rows) { s.inCamouflageVolume = true; s.players[0].camouflage = 2; }
                foreach (string label in new[] { "exit", "sprint", "fire" }) At(rows, label).players[0].camouflage = 0;
                At(rows, "fire").baseShots = 1; At(rows, "chase").chasingLocal = At(rows, "chaseHidden").chasingLocal = true;
                At(rows, "chase").pursuers = At(rows, "chaseHidden").pursuers = "1";
                At(rows, "near").canCatchLocal = true; At(rows, "caught").players[0].health = 75; At(rows, "caught").players[0].damageCause = "Sentinel";
            }
            if (scenario == "FPSb" || scenario == "FPSc")
            {
                var first = At(rows, "window"); var end = At(rows, "windowEnd"); end.utcTicks = first.utcTicks + 600000000L;
                var middle = Enumerable.Range(1, 599).Select(i => {
                    var s = Row(scenario, role, "", i + 1); s.utcTicks = first.utcTicks + i * 1000000L; s.charged = s.movingBodies = i;
                    s.players[0].retrySeconds = 2; s.players[0].checkpointSeconds = 1.5f; s.players[0].restartSeconds = 4;
                    return s;
                });
                end.charged = end.movingBodies = 600; end.bodyRecoveries = end.retryCheckpoints = 2;
                rows = rows.Concat(middle).OrderBy(s => s.utcTicks).ToArray();
            }
            for (int i = 0; i < rows.Length; ++i) rows[i].frame = i + 1;
            return rows;
        }

        [TestCase("Q2")] [TestCase("Q3early")] [TestCase("Q3edge")] [TestCase("Q3late")]
        [TestCase("Q4a")] [TestCase("Q4b")] [TestCase("Q5a")] [TestCase("Q6a")]
        [TestCase("Q6b")] [TestCase("T1")] [TestCase("T1Synthetic")] [TestCase("FPSb")]
        [TestCase("FPSc")] [TestCase("Camouflage")]
        public void CompleteSyntheticObservationPassesOnlyItsOwnScenario(string scenario)
        { Assert.DoesNotThrow(() => D058QaClosureContract.Validate(scenario, "Offline", Fixture(scenario))); }

        [Test] public void HostExitPreservesTheExistingClientSave()
        {
            var rows = Fixture("Q5b", "Client"); D058QaClosureContract.Validate("Q5b", "Client", rows);
            At(rows, "clientMenu").durable = "host-overwrite";
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Q5b", "Client", rows));
        }
        [TestCase("Q2")] [TestCase("Q4b")] [TestCase("Q5a")] [TestCase("Q6a")] [TestCase("T1")]
        public void MissingOrDuplicateMarksAreNeverProof(string scenario)
        {
            var rows = Fixture(scenario);
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate(scenario, "Offline", rows.Skip(1).ToArray()));
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate(scenario, "Offline", rows.Concat(new[] { rows[0] }).OrderBy(s => s.utcTicks).ToArray()));
        }
        [TestCase("arrival-save")] [TestCase("new-run")] [TestCase("inventory")] [TestCase("no-durable-write")]
        public void ArrivalCannotPretendToBeAStationSaveOrLoseState(string defect)
        {
            var rows = Fixture("Q2"); var arrival = At(rows, "arrivedN2");
            if (defect == "arrival-save") arrival.saveRevision++;
            if (defect == "new-run") arrival.run++;
            if (defect == "inventory") arrival.inventory = "same-count-different-parts";
            if (defect == "no-durable-write") At(rows, "savedN1").durableRevision = 0;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Q2", "Offline", rows));
        }
        [TestCase("Q3early")] [TestCase("Q3edge")] [TestCase("Q3late")]
        public void Q3RequiresCorrectTickAndExactlyOneLife(string scenario)
        {
            var rows = Fixture(scenario); At(rows, "q3_press").inputTick = 0;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate(scenario, "Offline", rows));
            rows = Fixture(scenario); At(rows, "returned").lives = 1;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate(scenario, "Offline", rows));
        }
        [TestCase("closedVictory")] [TestCase("closedLoading")] [TestCase("closedRestore")] [TestCase("closedGameOver")]
        public void EveryClosedPhaseRejectsPartiallyAdmittedAvatars(string label)
        {
            var rows = Fixture("Q4a"); At(rows, label).avatars = 2;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Q4a", "Offline", rows));
        }
        [TestCase("anchor")] [TestCase("pose")] [TestCase("energy")] [TestCase("logical")] [TestCase("lives")]
        public void ContinueRequiresTheSavedStateAndCanonicalPlacement(string defect)
        {
            var rows = Fixture("Q6a"); var end = At(rows, "resumed");
            if (defect == "anchor") end.anchor++;
            if (defect == "pose") end.canonical = false;
            if (defect == "energy") end.players[0].energy = 100;
            if (defect == "logical") end.logical = "lost-receiver";
            if (defect == "lives") end.lives = 4;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Q6a", "Offline", rows));
        }
        [Test] public void LateJoinUsesTheReservedCompanionEnergy()
        {
            var rows = Fixture("Q4b"); At(rows, "joined").players[1].energy = 100;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Q4b", "Offline", rows));
        }
        [TestCase("census")] [TestCase("subscriptions")] [TestCase("pending-writes")] [TestCase("old-run")]
        public void TenCyclesMustActuallyConverge(string defect)
        {
            var rows = Fixture("Q6b");
            if (defect == "census") At(rows, "play10").census += ";leak";
            if (defect == "subscriptions") At(rows, "menu10").subscriptions += ";leak";
            if (defect == "pending-writes") At(rows, "menu10").pendingWrites = true;
            if (defect == "old-run") At(rows, "play10").run = At(rows, "play1").run;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Q6b", "Offline", rows));
        }
        [TestCase("seed")] [TestCase("grenade")] [TestCase("parts")] [TestCase("defeat")]
        public void ContinuousT1NeedsTheRealPrologueGrenadeNinePartsAndDefeat(string defect)
        {
            var rows = Fixture("T1");
            if (defect == "seed") rows[0].synthetic = true;
            if (defect == "grenade") At(rows, "grenadeRecovered").parts[0].generation = 1;
            if (defect == "parts") At(rows, "final").parts[8].state = 0;
            if (defect == "defeat") At(rows, "defeated").lives = 3;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("T1", "Offline", rows));
        }
        [TestCase("fire")] [TestCase("chase")] [TestCase("capture")] [TestCase("other-damage")]
        public void CamouflageCannotErasePursuitOrNearbyCapture(string defect)
        {
            var rows = Fixture("Camouflage");
            if (defect == "fire") At(rows, "fire").baseShots = 0;
            if (defect == "chase") At(rows, "chaseHidden").chasingLocal = false;
            if (defect == "capture") At(rows, "caught").players[0].health = 100;
            if (defect == "other-damage") At(rows, "caught").players[0].damageCause = "Void";
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Camouflage", "Offline", rows));
        }
        [TestCase("FPSb")] [TestCase("FPSc")]
        public void FpsRequiresFocusedLoadedMinuteAndSeparateRecovery(string scenario)
        {
            var rows = Fixture(scenario); D058QaClosureContract.ValidateFps(scenario, rows); D058QaClosureContract.ValidateLoad(scenario, rows);
            rows[30].focused = false;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.ValidateFps(scenario, rows));
            rows = Fixture(scenario); rows[30].lives--;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.ValidateFps(scenario, rows));
            rows = Fixture(scenario); foreach (var s in rows) s.movingBodies = 0;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.ValidateLoad(scenario, rows));
        }
        [Test] public void PairChecksReplicaResourcesAndDistinctInputAuthority()
        {
            var host = Fixture("Q2", "Host"); var client = Fixture("Q2", "Client");
            foreach (var s in host) { s.avatars = 2; s.players = new[] { s.players[0], new D058QaActor { id = 2, health = 100, energy = 50, generation = 1 } }; }
            foreach (var s in client) { s.avatars = 2; s.players[0].local = false; s.players = new[] { s.players[0], new D058QaActor { id = 2, local = true, health = 100, energy = 50, generation = 1 } }; }
            D058QaClosureContract.ValidatePair(host, client, new[] { "savedN1", "arrivedN2" });
            At(client, "arrivedN2").players[1].energy = 100;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.ValidatePair(host, client, new[] { "arrivedN2" }));
        }
        [Test] public void FramesAreComparedWithinEachProcessAfterReopening()
        {
            var rows = Fixture("Q5a"); At(rows, "resumed").frame = 1; rows.Last().frame = 2;
            D058QaClosureContract.Validate("Q5a", "Offline", rows);
            rows.Last().frame = 1;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Q5a", "Offline", rows));
        }
        [TestCase(10, 10, 100, 25, 0)] [TestCase(11, 10, 100, 25, 1)] [TestCase(20, 10, 0, 25, 8)]
        public void OptionalCapsuleBudgetRoundsUpWithoutFreeEnergy(int actions, float cost, float initial, float capsule, int expected)
        { Assert.That(D058QaClosureContract.CapsulesNeeded(actions, cost, initial, capsule), Is.EqualTo(expected)); }
        [Test] public void InvalidEvidenceAndNonFiniteBudgetsFailClosed()
        {
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Q2", "Offline", null));
            Assert.Throws<ArgumentException>(() => D058QaClosureContract.CapsulesNeeded(1, float.NaN, 0, 10));
            var rows = Fixture("Q2"); rows[0].key = "production-save";
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Q2", "Offline", rows));
        }
    }
}
