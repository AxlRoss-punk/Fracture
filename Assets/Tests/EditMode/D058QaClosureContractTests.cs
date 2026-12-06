using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using EntityId = Fracture.Contracts.EntityId;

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
                run = 58, epoch = 1, campaignEpoch = 1, operation = 1, level = "N1", scene = "N1", phase = "Playing", recovery = "Playing", subject = 1,
                simulationTime = index, regenerationCeiling = 40, regenerationRate = 5,
                ready = true, compatible = true, authority = role != "Client", authorityRules = true, admission = true, focused = true,
                lives = 3, avatars = 1, runners = role == "Offline" ? 0 : 1, offline = role == "Offline" ? 1 : 0,
                actorCount = 6 /* D-063: N1 con 3 microrrobots de emboscada */, inventory = "all-identities-and-generations", logical = "logical-state", world = "canonical-world",
                census = "declared-census", subscriptions = "declared-subscriptions", reserveHost = 70, reserveCompanion = 40,
                players = new[] { new D058QaActor { id = 1, playerRole = "Host", local = true, active = true, generation = 1, health = 100, energy = 70, charged = 0 } }, parts = Parts()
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
                var departure = Row(scenario, role, "q2_departure", 3); departure.utcTicks += 100; departure.phase = "Loading"; departure.operation = 2;
                var frozen = Row(scenario, role, "q2_frozen", 3); frozen.utcTicks += 50; frozen.phase = "VictoryCountdown";
                var entry = Row(scenario, role, "q2_entry", 3); entry.utcTicks += 200; entry.level = "N2"; entry.epoch = entry.campaignEpoch = 2; entry.operation = 2;
                rows = rows.Concat(new[] { frozen, departure, entry }).OrderBy(s => s.utcTicks).ToArray();
            }
            if (scenario.StartsWith("Q3", StringComparison.Ordinal))
            {
                bool late = scenario == "Q3late";
                var end = At(rows, "returned"); end.epoch = end.campaignEpoch = late ? 3UL : 2UL; end.operation = late ? 3UL : 2UL;
                end.level = late ? "N2" : "N1"; end.lives = 2; end.cause = "LevelRestart"; end.recoveryId = 1;
                var origin = Row(scenario, role, "q3_countdown", 2); origin.utcTicks += 10; origin.phase = "VictoryCountdown";
                origin.target = "N2"; origin.deadline = 100; origin.canRestart = true;
                var press = Row(scenario, role, "q3_press", 2); press.utcTicks += late ? 40 : 20; press.deadline = 100;
                press.inputTick = scenario == "Q3early" ? 92 : late ? 108 : 100;
                var request = Row(scenario, role, "restart_request", 2); request.utcTicks += 30; request.requestTick = request.tick = press.inputTick;
                request.phase = "VictoryCountdown"; request.canRestart = true;
                var decision = Row(scenario, role, "q3_decision", 2); decision.utcTicks += late ? 30 : 40;
                decision.phase = "Loading"; decision.target = end.level; decision.operation = 2;
                decision.decisionTick = decision.tick = late ? 100 : press.inputTick + 2; decision.requestTick = late ? -1 : press.inputTick;
                var arrival = Row(scenario, role, "q3_arrival", 2); arrival.utcTicks += 50; arrival.level = end.level;
                arrival.epoch = arrival.campaignEpoch = 2; arrival.operation = 2; arrival.lives = late ? 3 : 2;
                var check = Row(scenario, role, "q3_checked", 2); check.utcTicks += 60;
                var extra = new[] { origin, press, decision, arrival, check };
                if (late)
                {
                    request.utcTicks = arrival.utcTicks + 20; request.phase = "Playing"; request.level = "N2";
                    request.epoch = request.campaignEpoch = 2; request.operation = 2; request.requestTick = request.tick = 400;
                    var fresh = Row(scenario, role, "q3_decision", 2); fresh.utcTicks = request.utcTicks + 10;
                    fresh.epoch = fresh.campaignEpoch = 2; fresh.operation = 3; fresh.level = fresh.target = "N2";
                    fresh.phase = "Loading"; fresh.requestTick = 400; fresh.decisionTick = fresh.tick = 402;
                    extra = extra.Concat(new[] { fresh }).ToArray();
                }
                rows = rows.Concat(extra).Concat(new[] { request }).OrderBy(s => s.utcTicks).ToArray();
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
                defeated.campaignEpoch = 2; defeated.operation = 2;
                var n2 = At(rows, "N2boss"); n2.level = "N2"; n2.bosses = 3; n2.permissions = 7; n2.epoch = n2.campaignEpoch = 3; n2.operation = 3; n2.lives = 2;
                var n3 = At(rows, "N3boss"); n3.level = "N3"; n3.bosses = 7; n3.permissions = 15; n3.epoch = n3.campaignEpoch = 4; n3.operation = 4; n3.lives = 2;
                var final = At(rows, "final"); final.level = "N3"; final.phase = "Final"; final.weapons = 7; final.parts = Parts(3);
                final.epoch = final.campaignEpoch = 4; final.operation = 4; final.lives = 2;
                rows = rows.Concat(new[] { flight }).OrderBy(s => s.utcTicks).ToArray();
            }
            if (scenario == "T1Synthetic")
            {
                foreach (var s in rows) { s.synthetic = true; s.level = "N2"; }
                rows.Last().players[0].charged = rows.Last().charged = rows.Last().movingBodies = 1;
            }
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

        private static D058QaClosureSample[] AutoFixture(string scenario, string role = "Offline")
        {
            var rows = Fixture(scenario, role).ToList();
            if (scenario == "Q6b")
            {
                for (int cycle = 1; cycle <= 10; ++cycle)
                {
                    var command = Row(scenario, role, "auto-menu", 0);
                    command.utcTicks = At(rows.ToArray(), "play" + cycle).utcTicks + 1;
                    rows.Add(command);
                    if (cycle == 10) continue;
                    command = Row(scenario, role, role == "Client" ? "auto-join" : "auto-new", 0);
                    command.utcTicks = At(rows.ToArray(), "menu" + cycle).utcTicks + 1; rows.Add(command);
                }
            }
            if (scenario == "T1Synthetic" || (scenario == "Q5b" && role != "Client"))
            {
                var command = Row(scenario, role, scenario == "Q5b" ? "auto-save" : "auto-push", 0);
                command.utcTicks = rows[0].utcTicks + 1; rows.Add(command);
            }
            rows = rows.OrderBy(s => s.utcTicks).ToList();
            for (int i = 0; i < rows.Count; ++i) { rows[i].provenance = "auto-script"; rows[i].frame = i + 1; }
            return rows.ToArray();
        }

        [TestCase("Q6b", "Offline")] [TestCase("Q6b", "Host")] [TestCase("Q6b", "Client")]
        [TestCase("T1Synthetic", "Offline")] [TestCase("T1Synthetic", "Host")] [TestCase("T1Synthetic", "Client")]
        [TestCase("Q5b", "Client")]
        public void AutoUsesTheSameStateContract(string scenario, string role)
        { Assert.DoesNotThrow(() => D058QaClosureContract.Validate(scenario, role, AutoFixture(scenario, role))); }

        [TestCase("Q3early")] [TestCase("Q3edge")] [TestCase("Q3late")] [TestCase("Q4a")]
        [TestCase("Q5a")] [TestCase("Q2")] [TestCase("T1")] [TestCase("FPSb")] [TestCase("FPSc")] [TestCase("Camouflage")]
        public void UnsupportedRoutesCannotBeRelabeledAuto(string scenario)
        {
            var rows = Fixture(scenario); foreach (var s in rows) s.provenance = "auto-script";
            Assert.IsFalse(D058QaClosureContract.CanAuto(scenario));
            Assert.IsNotEmpty(D058QaClosureContract.AutoUnavailableReason(scenario));
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate(scenario, "Offline", rows));
        }

        private static D058QaClosureSample Copy(D058QaClosureSample source, string label, long ticks)
        {
            var copy = new D058QaClosureSample();
            foreach (var field in typeof(D058QaClosureSample).GetFields()) field.SetValue(copy, field.GetValue(source));
            copy.players = source.players.Select(p => {
                var a = new D058QaActor(); foreach (var f in typeof(D058QaActor).GetFields()) f.SetValue(a, f.GetValue(p)); return a;
            }).ToArray();
            copy.parts = source.parts.Select(p => new D058QaPart { id = p.id, generation = p.generation, bank = p.bank, state = p.state }).ToArray();
            copy.label = label; copy.utcTicks = ticks; return copy;
        }
        private static D058QaClosureSample[] RestoreAutoFixture(string scenario, string role = "Offline")
        {
            var rows = Fixture(scenario, role).ToList();
            var start = rows[0]; var saved = At(rows.ToArray(), "saved");
            foreach (var row in rows) {row.level = "N2"; row.permissions = 3; row.synthetic = true;}
            saved.players[0].energy = saved.reserveHost = 60; saved.players[0].charged = 1;
            saved.parts[3].state = 1; saved.inventory = "part1"; saved.movingBodies = 1;
            Action<D058QaClosureSample, string, D058QaClosureSample, int> command = (from, label, to, offset) => {
                rows.Add(Copy(from, label, from.utcTicks + offset));
                rows.Add(Copy(to, "auto-done", from.utcTicks + offset + 100));
            };
            var part = Copy(start, "", start.utcTicks); part.parts[3].state = 1; part.inventory = "part1";
            var pushed = Copy(part, "", start.utcTicks); pushed.players[0].charged = 1; pushed.players[0].energy = 60; pushed.movingBodies = 1;
            command(start, "auto-part", part, 1000); command(part, "auto-push", pushed, 2000); command(pushed, "auto-save-s1", saved, 3000);
            var end = At(rows.ToArray(), scenario == "Q6a" ? "resumed" : "restored");
            end.players[0].energy = 60; end.parts[3].state = 1; end.inventory = "part1";
            if (scenario == "Q6a")
            {
                var mutated = At(rows.ToArray(), "mutated");
                mutated.inventory = "part2"; mutated.parts[3].state = mutated.parts[4].state = 1;
                mutated.players[0].charged = 2; mutated.players[0].energy = 50; mutated.movingBodies = 2;
                mutated.saveRevision = saved.saveRevision; mutated.station = saved.station;
                part = Copy(saved, "", saved.utcTicks); part.inventory = "part2"; part.parts[4].state = 1;
                command(saved, "auto-part", part, 1000); command(part, "auto-push", mutated, 2000);
                end.process = "resume";
                rows.Add(Copy(end, "watch-resumed", end.utcTicks - 1000));
                rows.Add(Copy(end, "", end.utcTicks + 1000));
            }
            else
            {
                end.cause = "TeamDown";
                command(saved, "auto-defeat", end, 1000);
                var down = Copy(saved, "recovery", saved.utcTicks + 1050); down.players[0].health = 0; down.ready = false; rows.Add(down);
                var joined = At(rows.ToArray(), "joined"); joined.players[0].energy = 60; joined.parts[3].state = 1; joined.inventory = "part1";
            }
            rows = rows.OrderBy(s => s.utcTicks).ToList();
            for (int i = 0; i < rows.Count; ++i) {rows[i].provenance = "auto-script"; rows[i].frame = i+1;}
            return rows.ToArray();
        }
        [TestCase("Q6a", "Offline")] [TestCase("Q6a", "Host")] [TestCase("Q4b", "Host")]
        public void AutoRestoreKeepsTheOriginalStateContract(string scenario, string role)
        { Assert.DoesNotThrow(() => D058QaClosureContract.Validate(scenario, role, RestoreAutoFixture(scenario, role))); }
        [TestCase("Offline")] [TestCase("Host")]
        public void GuidedQ6aCanCollectOnly2001AfterSavingWithoutChangingB8b(string role)
        {
            var rows = Fixture("Q6a", role);
            foreach (var s in rows) s.level = "N2";
            var saved = At(rows, "saved"); var mutated = At(rows, "mutated"); var resumed = At(rows, "resumed");
            mutated.parts.Single(p => p.id == 2001).state = 1;
            mutated.inventory = "only-2001-collected";
            Assert.That(saved.parts.All(p => p.state == 0), Is.True);
            Assert.That(resumed.parts.All(p => p.state == 0), Is.True);
            Assert.DoesNotThrow(() => D058QaClosureContract.Validate("Q6a", role, rows));
        }
        [TestCase("inventory")] [TestCase("energy")] [TestCase("world")]
        public void GuidedQ6aStillRequiresAllThreeMutationDimensions(string unchanged)
        {
            var rows = Fixture("Q6a"); var saved = At(rows, "saved"); var mutated = At(rows, "mutated");
            if (unchanged == "inventory") mutated.inventory = saved.inventory;
            if (unchanged == "energy") mutated.players[0].energy = saved.players[0].energy;
            if (unchanged == "world") mutated.world = saved.world;
            var error = Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Q6a", "Offline", rows));
            Assert.That(error.Message, Does.Contain("Q6a no modificó partes, energía y mundo"));
        }
        [TestCase("Q6a", "N1", "Host")] [TestCase("Q6a", "N3", "Offline")]
        [TestCase("Q6a", "N2", "Client")] [TestCase("Q4b", "N2", "Offline")] [TestCase("Q4b", "N3", "Host")]
        [TestCase("Q6a", "N2", "Offline")] [TestCase("Q6a", "N2", "Host")]
        [TestCase("Q4b", "N2", "Host")] [TestCase("Q4b", "N2", "Client")]
        public void UnsupportedAutoVariantsHaveConcreteReasons(string scenario, string level, string actor)
        {
            Assert.IsFalse(D058QaClosureContract.CanAuto(scenario, level, actor));
            Assert.IsFalse(D058QaClosureContract.CanAuto(scenario));
            Assert.IsNotEmpty(D058QaClosureContract.AutoUnavailableReason(scenario, level, actor));
        }
        [TestCase("Host")] [TestCase("Client")]
        public void ContinueArmsCanonicalObservationInEachReopenedPeer(string role)
        {
            var tail = RestoreAutoFixture("Q6a", "Host").Where(s => s.process == "resume").ToArray();
            foreach (var s in tail) {s.role = role; s.authority = role == "Host";}
            Assert.DoesNotThrow(() => D058QaClosureContract.ValidateProvenance("Q6a", "auto-script", tail));
            At(tail, "watch-resumed").label = "";
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.ValidateProvenance("Q6a", "auto-script", tail));
        }

        [TestCase("missing-part")] [TestCase("missing-save")] [TestCase("wrong-order")] [TestCase("no-done")]
        [TestCase("no-pickup")] [TestCase("companion-cost")] [TestCase("saved-again")] [TestCase("wrong-generation")]
        [TestCase("no-motion")] [TestCase("noncanonical")] [TestCase("wrong-inventory")]
        [TestCase("undeclared-seed")] [TestCase("wrong-level")] [TestCase("client-operator")]
        public void AutoQ6aRejectsUnprovedPreparationMutationOrRestoration(string defect)
        {
            var rows = RestoreAutoFixture("Q6a"); var saved = At(rows, "saved"); var mutated = At(rows, "mutated");
            if (defect == "missing-part") rows.First(s => s.label == "auto-part").label = "";
            if (defect == "missing-save") At(rows, "auto-save-s1").label = "";
            if (defect == "wrong-order") rows.First(s => s.label == "auto-push").utcTicks = rows[0].utcTicks;
            if (defect == "no-done") foreach (var s in rows.Where(s => s.label == "auto-done")) s.label = "";
            if (defect == "no-pickup") foreach (var s in rows.Where(s => s.label == "auto-done")) s.parts = Parts();
            if (defect == "companion-cost") mutated.players[0].charged = saved.players[0].charged;
            if (defect == "saved-again") mutated.saveRevision++;
            if (defect == "wrong-generation") mutated.players[0].generation++;
            if (defect == "no-motion") foreach (var s in rows) s.movingBodies = 0;
            if (defect == "noncanonical") At(rows, "resumed").canonical = false;
            if (defect == "wrong-inventory") At(rows, "resumed").inventory = mutated.inventory;
            if (defect == "undeclared-seed") foreach (var s in rows) s.synthetic = false;
            if (defect == "wrong-level") foreach (var s in rows) s.level = "N3";
            if (defect == "client-operator") foreach (var s in rows) s.operatorRole = "Client";
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Q6a", "Offline", rows));
        }
        [TestCase("no-defeat")] [TestCase("no-zero-health")] [TestCase("restart")] [TestCase("two-lives")]
        [TestCase("bad-anchor")] [TestCase("bad-permissions")] [TestCase("bad-reserve")] [TestCase("not-canonical")]
        public void AutoQ4bRequiresRealDefeatAndCorrectLateAdmission(string defect)
        {
            var rows = RestoreAutoFixture("Q4b", "Host"); var done = rows.Last(s => s.label == "auto-done"); var joined = At(rows, "joined");
            if (defect == "no-defeat") At(rows, "auto-defeat").label = "";
            if (defect == "no-zero-health") rows.First(s => s.label == "recovery").players[0].health = 100;
            if (defect == "restart") done.cause = "LevelRestart";
            if (defect == "two-lives") done.lives--;
            if (defect == "bad-anchor") joined.anchor++;
            if (defect == "bad-permissions") joined.permissions = 0;
            if (defect == "bad-reserve") joined.players[1].energy = 100;
            if (defect == "not-canonical") joined.canonical = false;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Q4b", "Host", rows));
        }

        [TestCase("mixed")] [TestCase("absent")] [TestCase("missing-order")] [TestCase("restarted-process")]
        [TestCase("out-of-order")] [TestCase("extra-command")] [TestCase("leaked-runner")]
        public void AutoMenuProvenanceRequiresObservedCycles(string defect)
        {
            var rows = AutoFixture("Q6b");
            if (defect == "mixed") rows[0].provenance = "guiado";
            if (defect == "absent") rows[0].provenance = "";
            if (defect == "missing-order") rows.First(s => s.label == "auto-new").label = "";
            if (defect == "restarted-process") At(rows, "play5").process = "another-player";
            if (defect == "out-of-order") rows.First(s => s.label == "auto-menu").utcTicks = rows[0].utcTicks;
            if (defect == "extra-command") rows = rows.Concat(new[] { rows.First(s => s.label == "auto-menu") }).ToArray();
            if (defect == "leaked-runner") At(rows, "menu10").runners = 1;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Q6b", "Offline", rows));
        }

        [TestCase("no-order")] [TestCase("no-cost")] [TestCase("no-motion")]
        public void AutoSyntheticStillRequiresInputCostAndMotion(string defect)
        {
            var rows = AutoFixture("T1Synthetic");
            if (defect == "no-order") At(rows, "auto-push").label = "";
            if (defect == "no-cost") At(rows, "regression").charged = 0;
            if (defect == "no-motion") At(rows, "regression").movingBodies = 0;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("T1Synthetic", "Offline", rows));
        }

        private static D058QaClosureSample[][] AutoSyntheticPair(string actorRole)
        {
            var pair = new[] { AutoFixture("T1Synthetic", "Host"), AutoFixture("T1Synthetic", "Client") };
            foreach (var rows in pair)
            {
                Companion(rows, rows[0].role == "Client");
                foreach (var s in rows)
                {
                    s.operatorRole = actorRole; s.subject = actorRole == "Host" ? 1 : 2;
                    foreach (var p in s.players) p.charged = 0;
                }
                At(rows, "regression").players.Single(p => p.id == rows[0].subject).charged = 1;
            }
            return pair;
        }
        [TestCase("Host")] [TestCase("Client")]
        public void AutoSyntheticProvesTheSamePlayerInActorAndAuthority(string actorRole)
        {
            var pair = AutoSyntheticPair(actorRole);
            foreach (var rows in pair) D058QaClosureContract.Validate("T1Synthetic", rows[0].role, rows);
            D058QaClosureContract.ValidatePair(pair[0], pair[1], new[] { "start", "regression" });
        }
        [TestCase("Host", "companion-only")] [TestCase("Client", "companion-only")]
        [TestCase("Host", "unknown-counter")] [TestCase("Client", "unknown-counter")]
        [TestCase("Host", "old-cost")] [TestCase("Client", "old-cost")]
        [TestCase("Host", "generation")] [TestCase("Client", "generation")]
        public void AutoSyntheticRejectsOtherPlayersOrUnprovedPersonalCost(string actorRole, string defect)
        {
            foreach (var rows in AutoSyntheticPair(actorRole))
            {
                var start = At(rows, "start"); var end = At(rows, "regression");
                var actor = end.players.Single(p => p.id == start.subject);
                if (defect == "companion-only")
                {
                    actor.charged = 0; end.players.Single(p => p.id != start.subject).charged = 1;
                    Assert.That(end.charged, Is.GreaterThan(start.charged), "El agregado engañoso sí aumentó");
                }
                if (defect == "unknown-counter") start.players.Single(p => p.id == start.subject).charged = -1;
                if (defect == "old-cost") start.players.Single(p => p.id == start.subject).charged = 1;
                if (defect == "generation") actor.generation++;
                Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("T1Synthetic", rows[0].role, rows));
            }
        }
        [TestCase("Host")] [TestCase("Client")]
        public void AutoSyntheticRejectsDifferentActorIdsBetweenPeers(string actorRole)
        {
            var pair = AutoSyntheticPair(actorRole);
            At(pair[1], "regression").subject = actorRole == "Host" ? 2 : 1;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.ValidatePair(pair[0], pair[1], new[] { "regression" }));
        }

        [Test] public void AutoSeedRequiresARealSaveOrderAndClientHashesStillMustMatch()
        {
            var seed = new[] { Row("Q5b", "Offline", "auto-save", 0) }; seed[0].provenance = "auto-script";
            Assert.DoesNotThrow(() => D058QaClosureContract.ValidateProvenance("Q5b", "auto-script", seed));
            seed[0].label = "";
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.ValidateProvenance("Q5b", "auto-script", seed));
            var client = AutoFixture("Q5b", "Client"); At(client, "clientMenu").durable = "overwritten";
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Q5b", "Client", client));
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
        [TestCase("Q3early")] [TestCase("Q3edge")] [TestCase("Q3late")]
        public void Q3RejectsTheWrongDestinationEvenWithOneLifeSpent(string scenario)
        {
            var rows = Fixture(scenario); At(rows, "returned").level = scenario == "Q3late" ? "N1" : "N2";
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate(scenario, "Offline", rows));
        }
        [TestCase("target")] [TestCase("deadline")] [TestCase("early-received-late")] [TestCase("late-received-early")]
        [TestCase("decision-before-request")] [TestCase("unrelated-request")] [TestCase("operation")] [TestCase("arrival")]
        [TestCase("requester")] [TestCase("request-level")] [TestCase("request-operation")] [TestCase("request-policy")]
        [TestCase("decision-level")] [TestCase("arrival-phase")] [TestCase("arrival-epoch")] [TestCase("end-phase")]
        public void Q3RequiresAuthoritativeArbitrationRatherThanScheduledInput(string defect)
        {
            string scenario = defect == "late-received-early" || defect == "deadline" ? "Q3late" : "Q3early";
            var rows = Fixture(scenario); var d = rows.First(s => s.label == "q3_decision"); var r = At(rows, "restart_request");
            if (defect == "target") d.target = "N2";
            if (defect == "deadline") d.decisionTick = d.tick = 101;
            if (defect == "early-received-late") r.requestTick = r.tick = 101;
            if (defect == "late-received-early") { r.campaignEpoch = 1; r.phase = "VictoryCountdown"; r.requestTick = r.tick = 99; }
            if (defect == "decision-before-request") d.decisionTick = d.tick = 91;
            if (defect == "unrelated-request") d.requestTick = 91;
            if (defect == "operation") d.operation++;
            if (defect == "arrival") At(rows, "q3_arrival").level = "N2";
            if (defect == "requester") r.subject++;
            if (defect == "request-level") r.level = "N2";
            if (defect == "request-operation") r.operation++;
            if (defect == "request-policy") r.canRestart = false;
            if (defect == "decision-level") d.level = "N2";
            if (defect == "arrival-phase") At(rows, "q3_arrival").phase = "Loading";
            if (defect == "arrival-epoch") At(rows, "q3_arrival").epoch = 1;
            if (defect == "end-phase") At(rows, "returned").phase = "Loading";
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate(scenario, "Offline", rows));
        }
        [Test] public void Q3EdgeOfflineRejectsAMissingSameTickRequestThatAdvancesToN2()
        {
            // Fixture late reclasificada como edge (entrada en el deadline): sin la solicitud del mismo tick, Offline debía conservar N1.
            var rows = Fixture("Q3late"); foreach (var s in rows) s.scenario = "Q3edge";
            At(rows, "q3_press").inputTick = 100;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Q3edge", "Offline", rows));
            D058QaClosureContract.Validate("Q3edge", "Offline", Fixture("Q3edge"));
        }
        [Test] public void Q3EdgeUsesTheReceivedTickWhenClientLatencyCrossesTheDeadline()
        {
            var host = Fixture("Q3late", "Host"); var client = Fixture("Q3late", "Client");
            foreach (var s in host.Concat(client)) { s.scenario = "Q3edge"; s.operatorRole = "Client"; }
            At(client, "q3_press").inputTick = 100; // Entrada edge, entrega después del deadline: N2.
            D058QaClosureContract.ValidateQ3Pair("Q3edge", host, client);
            At(client, "q3_press").deadline++;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.ValidateQ3Pair("Q3edge", host, client));
        }
        private static void Companion(D058QaClosureSample[] rows, bool client)
        {
            foreach (var s in rows)
            {
                s.avatars = 2; s.players[0].local = !client;
                s.players = new[] { s.players[0], new D058QaActor { id = 2, playerRole = "Companion", local = client,
                    active = true, health = 100, energy = s.label == "start" ? 100 : 70, generation = 1 } };
            }
        }
        [TestCase("Offline", "Host")] [TestCase("Host", "Host")] [TestCase("Host", "Companion")]
        [TestCase("Client", "Host")] [TestCase("Client", "Companion")]
        public void Q2RejectsEnergyRefillFromSeventyToOneHundred(string role, string playerRole)
        {
            var rows = Fixture("Q2", role); if (role != "Offline") Companion(rows, role == "Client");
            D058QaClosureContract.Validate("Q2", role, rows);
            At(rows, "arrivedN2").players.Single(p => p.playerRole == playerRole).energy = 100;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Q2", role, rows));
        }
        [Test] public void MatchingPeersCannotHideAnIncorrectEnergyCarry()
        {
            var host = Fixture("Q2", "Host"); var client = Fixture("Q2", "Client"); Companion(host, false); Companion(client, true);
            foreach (var rows in new[] { host, client }) At(rows, "arrivedN2").players[1].energy = 100;
            D058QaClosureContract.ValidatePair(host, client, new[] { "arrivedN2" });
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Q2", "Host", host));
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Q2", "Client", client));
        }
        [TestCase("regeneration")] [TestCase("load-time")] [TestCase("countdown-regeneration")] [TestCase("role-swap")] [TestCase("loss")]
        public void Q2OnlyAllowsTimedRegenerationWithinTheCeiling(string defect)
        {
            var rows = Fixture("Q2");
            At(rows, "beforeExit").players[0].energy = At(rows, "q2_departure").players[0].energy = 20;
            At(rows, "q2_frozen").players[0].energy = 20;
            var entry = At(rows, "q2_entry"); entry.simulationTime = entry.sceneStartTime = 0; entry.players[0].energy = 20;
            var arrival = At(rows, "arrivedN2"); arrival.simulationTime = 1; arrival.players[0].energy = 25;
            D058QaClosureContract.Validate("Q2", "Offline", rows);
            if (defect == "regeneration") arrival.players[0].energy = 26;
            if (defect == "load-time") { entry.players[0].energy = 25; entry.utcTicks += 500000; }
            if (defect == "countdown-regeneration") At(rows, "q2_departure").players[0].energy = 25;
            if (defect == "role-swap") arrival.players[0].playerRole = "Companion";
            if (defect == "loss") arrival.players[0].energy = 19;
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("Q2", "Offline", rows));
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
        [TestCase("new-run")] [TestCase("transient-run")] [TestCase("world-epoch")] [TestCase("campaign-epoch")] [TestCase("epoch-jump")]
        [TestCase("no-new-epoch")] [TestCase("operation")] [TestCase("game-over")] [TestCase("menu")] [TestCase("back-to-N1")]
        public void ContinuousT1CannotSpliceCampaignsInTheSameProcess(string defect)
        {
            var rows = Fixture("T1"); var n2 = At(rows, "N2boss");
            if (defect == "new-run") foreach (var s in rows.Where(s => s.utcTicks >= n2.utcTicks)) s.run++;
            if (defect == "transient-run") rows[3].run++;
            if (defect == "world-epoch") n2.epoch = 1;
            if (defect == "campaign-epoch") n2.campaignEpoch = 8;
            if (defect == "epoch-jump") foreach (var s in rows.Where(s => s.utcTicks >= n2.utcTicks)) s.epoch += 20;
            if (defect == "no-new-epoch") n2.epoch = n2.campaignEpoch = 2;
            if (defect == "operation") n2.operation = 1;
            if (defect == "game-over") n2.recovery = "GameOver";
            if (defect == "menu") n2.menu = true;
            if (defect == "back-to-N1") { var transient = rows[3]; transient.level = "N2"; transient.epoch = transient.campaignEpoch = 2; transient.operation = 2; }
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("T1", "Offline", rows));
        }
        [Test] public void MatchingPeersCannotSpliceAnotherCampaignIntoContinuousT1()
        {
            var host = Fixture("T1", "Host"); var client = Fixture("T1", "Client"); Companion(host, false); Companion(client, true);
            foreach (var rows in new[] { host, client })
            {
                long cutoff = At(rows, "N2boss").utcTicks;
                foreach (var s in rows.Where(s => s.utcTicks >= cutoff)) s.run++;
            }
            D058QaClosureContract.ValidatePair(host, client, new[] { "start", "N2boss", "N3boss", "final" });
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("T1", "Host", host));
            Assert.Throws<InvalidOperationException>(() => D058QaClosureContract.Validate("T1", "Client", client));
        }
        [Test] public void ContinuousT1AllowsTheMenuBeforeTheMeasuredPrologue()
        {
            var rows = Fixture("T1"); var menu = Row("T1", "Offline", "", 0); menu.utcTicks = 1; menu.frame = 0;
            menu.menu = true; menu.ready = false; menu.run = menu.epoch = menu.campaignEpoch = 0;
            D058QaClosureContract.Validate("T1", "Offline", new[] { menu }.Concat(rows).ToArray());
        }
        [Test] public void ContinuousT1AllowsTheOutgoingReadyFlagWhilePublishingALoad()
        {
            var rows = Fixture("T1"); var loading = Row("T1", "Offline", "", 5);
            loading.phase = "Loading"; loading.utcTicks = At(rows, "N2boss").utcTicks - 1;
            loading.epoch = loading.campaignEpoch = 2; loading.operation = 3; loading.lives = 2;
            rows = rows.Concat(new[] { loading }).OrderBy(s => s.utcTicks).ToArray();
            for (int i = 0; i < rows.Length; ++i) rows[i].frame = i + 1;
            D058QaClosureContract.Validate("T1", "Offline", rows);
        }
        [TestCase("campaign-epoch")] [TestCase("operation")]
        public void ContinuousT1ChecksEpochsWhileTheWorldIsNotReady(string defect)
        {
            var rows = Fixture("T1"); var loading = Row("T1", "Offline", "", 6);
            loading.ready = false; loading.phase = "Loading"; loading.lives = 2; loading.level = "N2";
            loading.utcTicks = At(rows, "N3boss").utcTicks - 1;
            loading.epoch = loading.campaignEpoch = 3; loading.operation = 4;
            rows = rows.Concat(new[] { loading }).OrderBy(s => s.utcTicks).ToArray();
            for (int i = 0; i < rows.Length; ++i) rows[i].frame = i + 1;
            D058QaClosureContract.Validate("T1", "Offline", rows);
            if (defect == "campaign-epoch") loading.campaignEpoch = 1; else loading.operation = 1;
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

    // Requieren Unity: el lanzador puro externo solo ejecuta la clase de contrato anterior.
    // Reflexión porque QA pertenece a Assembly-CSharp y EditMode tiene referencias asmdef explícitas.
    public sealed class D058QaClosureRuntimeTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static Type RuntimeType => Type.GetType("Fracture.QA.D058QaClosureRuntime, Assembly-CSharp", true);
        private static void Set(object target, string field, object value) => target.GetType().GetField(field, Private).SetValue(target, value);
        private sealed class InputDouble : IScriptedPlayerInput
        { public PlayerInputFrame Sample(in SimulationStep step) => default; }
        [TestCase("Q5b")] [TestCase("Q6a")] [TestCase("Q4b")]
        public void AutoRestoreIdleUsesBaseSelectionWithoutRequestingAnUnownedAbility(string scenario)
        {
            var root = new GameObject("D058-B8h-idle"); root.SetActive(false);
            try
            {
                var observer = root.AddComponent(RuntimeType); Set(observer, "_scenario", scenario);
                var frame = (PlayerInputFrame)RuntimeType.GetMethod("AutoInput", Private).Invoke(observer, null);
                Assert.That(frame.SelectedAbility, Is.EqualTo(AbilityKind.BaseShot));
                Assert.IsFalse(frame.AbilityPressed); Assert.IsFalse(frame.InteractHeld); Assert.That(frame.Move, Is.EqualTo(Vector2.zero));
            }
            finally {UnityEngine.Object.DestroyImmediate(root);}
        }
        [TestCase(false)] [TestCase(true)]
        public void AutoPushCompletionCountsOnlyTheLocalActor(bool spent)
        {
            var root = new GameObject("D058-B8h-cost"); root.SetActive(false);
            try
            {
                var observer = root.AddComponent(RuntimeType); Set(observer, "_autoAction", "push"); Set(observer, "_autoCharged", 1); Set(observer, "_autoMotion", 2);
                var sample = new D058QaClosureSample {ready = true, movingBodies = 3, charged = 100, players = new[] {
                    new D058QaActor {local = true, charged = spent ? 2 : 1}, new D058QaActor {charged = 99} } };
                Assert.That(RuntimeType.GetMethod("AutoEffectObserved", Private).Invoke(observer, new object[] {sample}), Is.EqualTo(spent));
            }
            finally {UnityEngine.Object.DestroyImmediate(root);}
        }
        [TestCase("Q6a", "resumed")] [TestCase("Q4b", "joined")]
        public void AutoCanonicalCaptureWaitsForBothPlayersAndOccursOnce(string scenario, string label)
        {
            var root = new GameObject("D058-B8h-canonical"); root.SetActive(false);
            try
            {
                var observer = root.AddComponent(RuntimeType); Set(observer, "_scenario", scenario); Set(observer, "_auto", true);
                Set(observer, "_autoAvatars", 2); Set(observer, "_watch", label);
                var sample = new D058QaClosureSample {ready = true, canonical = true, avatars = 1};
                var capture = RuntimeType.GetMethod("Automatic", Private);
                capture.Invoke(observer, new object[] {sample});
                var emitted = (HashSet<string>)RuntimeType.GetField("_automatic", Private).GetValue(observer);
                Assert.IsEmpty(emitted);
                sample.avatars = 2; sample.canonical = false; capture.Invoke(observer, new object[] {sample}); Assert.IsEmpty(emitted);
                sample.canonical = true;
                LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^\\[QA-D058-Closure\\] .*\\\"label\\\":\\\"" + label + "\\\""));
                capture.Invoke(observer, new object[] {sample}); capture.Invoke(observer, new object[] {sample});
                Assert.That(emitted, Is.EquivalentTo(new[] {label}));
            }
            finally {UnityEngine.Object.DestroyImmediate(root);}
        }
        [TestCase(false)] [TestCase(true)]
        public void AutoPartCompletesOnlyWhenTheTargetPartWasCollected(bool collected)
        {
            var root = new GameObject("D058-B8h-part"); root.SetActive(false);
            try
            {
                var observer = root.AddComponent(RuntimeType);
                Set(observer, "_autoAction", "part"); Set(observer, "_autoInventory", "before"); Set(observer, "_autoPartId", 2001UL);
                var sample = new D058QaClosureSample {ready = true, inventory = "changed", parts = new[] {
                    new D058QaPart {id = 2001, state = collected ? 1 : 0}, new D058QaPart {id = 2002, state = 1} } };
                var check = RuntimeType.GetMethod("AutoEffectObserved", Private);
                Assert.That(check.Invoke(observer, new object[] {sample}), Is.EqualTo(collected));
                sample.ready = false;
                Assert.That(check.Invoke(observer, new object[] {sample}), Is.False);
            }
            finally {UnityEngine.Object.DestroyImmediate(root);}
        }
        [TestCase("ok")] [TestCase("restart")] [TestCase("no-epoch")] [TestCase("no-life")] [TestCase("noncanonical")]
        public void AutoDefeatWaitsForOneRealRestoration(string variant)
        {
            var root = new GameObject("D058-B8h-defeat"); root.SetActive(false);
            try
            {
                var observer = root.AddComponent(RuntimeType);
                Set(observer, "_autoAction", "defeat"); Set(observer, "_autoEpoch", 1UL); Set(observer, "_autoLives", 3);
                var sample = new D058QaClosureSample {ready = true, canonical = variant != "noncanonical", epoch = variant == "no-epoch" ? 1UL : 2UL,
                    lives = variant == "no-life" ? 3 : 2, cause = variant == "restart" ? "LevelRestart" : "TeamDown"};
                Assert.That(RuntimeType.GetMethod("AutoEffectObserved", Private).Invoke(observer, new object[] {sample}), Is.EqualTo(variant == "ok"));
            }
            finally {UnityEngine.Object.DestroyImmediate(root);}
        }
        [Test] public void RepeatedPlayingSnapshotsDoNotEmitPerTickPhaseCaptures()
        {
            var root = new GameObject("D058-QA-phase-test"); root.SetActive(false);
            try
            {
                var observer = root.AddComponent(RuntimeType);
                var changed = RuntimeType.GetMethod("PhaseChanged", Private);
                var run = Guid.NewGuid();
                for (int tick = 0; tick < 10000; ++tick)
                {
                    var snapshot = new CampaignSnapshot(CampaignState.Playing, default, default, run, 1, 0, tick * .02, true);
                    Assert.That(changed.Invoke(observer, new object[] { snapshot }), Is.EqualTo(tick == 0));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        [TestCase("phase")] [TestCase("epoch")] [TestCase("operation")] [TestCase("run")]
        public void BriefTransitionsAndRecoveryEpochsKeepTheirImmediateCapture(string change)
        {
            var root = new GameObject("D058-QA-transition-test"); root.SetActive(false);
            try
            {
                var observer = root.AddComponent(RuntimeType); var run = Guid.NewGuid();
                var changed = RuntimeType.GetMethod("PhaseChanged", Private);
                var playing = new CampaignSnapshot(CampaignState.Playing, default, default, run, 1, 0, 0, true);
                var next = new CampaignSnapshot(change == "phase" ? CampaignState.Loading : CampaignState.Playing,
                    default, default, change == "run" ? Guid.NewGuid() : run, change == "epoch" ? 2UL : 1UL,
                    change == "operation" ? 1UL : 0UL, 0, true);
                Assert.That(changed.Invoke(observer, new object[] { playing }), Is.True);
                Assert.That(changed.Invoke(observer, new object[] { next }), Is.True);
                Assert.That(changed.Invoke(observer, new object[] { next }), Is.False);
                // Una transición que regrese antes del sondeo periódico también se conserva.
                Assert.That(changed.Invoke(observer, new object[] { playing }), Is.True);
                Set(observer, "_hasPhaseSnapshot", false); // Reasociación al entrar en otra composición/escena.
                Assert.That(changed.Invoke(observer, new object[] { playing }), Is.True);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        [Test]
        public void ControlRetriesOnlySharingConflictsAndHasABoundedLimit()
        {
            var transient = RuntimeType.GetMethod("TransientControlConflict", BindingFlags.Public | BindingFlags.Static);
            Func<System.IO.IOException, bool> check = e => (bool)transient.Invoke(null, new object[] { e });
            Assert.IsTrue(check(new System.IO.IOException("Sharing violation on path x.control")));
            Assert.IsTrue(check(new System.IO.IOException("bloqueado", unchecked((int)0x80070020))));
            Assert.IsTrue(check(new System.IO.IOException("bloqueo", unchecked((int)0x80070021))));
            Assert.IsTrue(check(new System.IO.FileNotFoundException("hueco de File.Replace")));
            Assert.IsFalse(check(new System.IO.IOException("disco lleno", unchecked((int)0x80070070))));
            Assert.IsFalse(check(new System.IO.IOException("error genérico")));
            var limit = (int)RuntimeType.GetField("MaxControlConflicts", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Assert.That(limit, Is.InRange(1, 100), "los reintentos del .control deben estar acotados");
        }
        [TestCase(false, false)] [TestCase(false, true)] [TestCase(true, false)] [TestCase(true, true)]
        public void CanonicalBodiesCheckRotationAndTheCapturedMechanismPosition(bool captured, bool displaced)
        {
            var root = new GameObject("D058-QA-pose-test"); root.SetActive(false);
            var profile = ScriptableObject.CreateInstance<SafeRestoreProfileData>();
            var data = ScriptableObject.CreateInstance<SaveStationData>();
            try
            {
                var config = root.AddComponent<CampaignSaveSceneConfig>(); var station = root.AddComponent<SaveStation>();
                Set(data, "_stationId", 582001UL); Set(data, "_restoreProfile", profile); Set(station, "_data", data);
                Set(config, "_stations", new[] { station });
                var child = new GameObject("body"); child.transform.SetParent(root.transform);
                child.transform.SetPositionAndRotation(Vector3.one, Quaternion.identity);
                var body = child.AddComponent<ManipulableBody>();
                typeof(ManipulableBody).GetProperty("Id").SetValue(body, new EntityId(1));
                var recoveryType = typeof(ManipulableBody).Assembly.GetType("Fracture.Physics.BodyRecovery", true);
                var recovery = Activator.CreateInstance(recoveryType, new object[] { child.GetComponent<Rigidbody>() });
                // En EditMode, un Rigidbody en un objeto inactivo no expone su pose: fijar el origen capturado como en Play.
                recoveryType.GetField("_position", Private).SetValue(recovery, Vector3.one);
                recoveryType.GetField("_rotation", Private).SetValue(recovery, Quaternion.identity);
                Set(body, "_recovery", recovery);
                Vector3 expected = captured ? new Vector3(4, 1, 2) : Vector3.one;
                var canonical = RuntimeType.GetMethod("CanonicalBodies", BindingFlags.Static | BindingFlags.NonPublic);
                Func<bool> check = () => (bool)canonical.Invoke(null, new object[] { config, 582001UL, new MonoBehaviour[] { body } });
                if (captured)
                {
                    var mechanism = root.AddComponent<MagnetismSaveBinding>();
                    var capturedPose = new GameObject("capture-pose"); capturedPose.transform.SetParent(root.transform); capturedPose.transform.position = expected;
                    var template = new GameObject("template"); template.transform.SetParent(root.transform); var magneticTemplate = template.AddComponent<MagnetismBody>();
                    var live = child.AddComponent<MagnetismBody>();
                    Set(mechanism, "_mechanismId", 10UL); Set(mechanism, "_poseId", 20UL); Set(mechanism, "_capturedPose", capturedPose.transform);
                    Set(mechanism, "_items", new[] { new MagnetismSaveBinding.Item { Id = 101, Template = magneticTemplate } });
                    Set(mechanism, "_resolve", (Func<MagnetismBody, MagnetismBody>)(t => t == magneticTemplate ? live : null));
                    Set(config, "_mechanisms", new MonoBehaviour[] { mechanism });
                    Set(profile, "_mechanisms", new[] { new SafeRestoreProfileData.Mechanism {
                        Id = 10, Item = 101, Pose = 20, Polarity = -1, Position = expected, Euler = Vector3.zero } });
                    check = () =>
                    {
                        var args = new object[] { config, 582001UL, new CampaignMechanismState(10, 1, 101, -1, 20), null, default(Pose) };
                        Assert.That(RuntimeType.GetMethod("TryMechanismPose", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args), Is.True);
                        Assert.That(args[3], Is.SameAs(body)); // ID persistente 101 != ID de registro 1; resolver el clon vivo.
                        return (bool)RuntimeType.GetMethod("PoseMatches", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null,
                            new object[] { (Pose)args[4], new Pose(child.transform.position, child.transform.rotation), .5f });
                    };
                }
                child.transform.SetPositionAndRotation(expected, Quaternion.identity);
                Assert.That(check(), Is.True);
                if (displaced) child.transform.position = captured ? Vector3.one : Vector3.one + Vector3.right;
                else child.transform.rotation = Quaternion.Euler(0, 0, 90); // Misma posición, caja volcada.
                Assert.That(check(), Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(data); UnityEngine.Object.DestroyImmediate(profile); }
        }
        [Test] public void PlayerPoseWithTheRightPositionAndWrongYawIsNotCanonical()
        {
            var check = RuntimeType.GetMethod("PoseMatches", BindingFlags.Static | BindingFlags.NonPublic);
            var expected = new Pose(Vector3.one, Quaternion.Euler(0, 45, 0));
            Assert.That(check.Invoke(null, new object[] { expected, expected, .8f }), Is.True);
            Assert.That(check.Invoke(null, new object[] { expected, new Pose(Vector3.one, Quaternion.identity), .8f }), Is.False);
        }
        [TestCase("disable")] [TestCase("failure")] [TestCase("another-owner")]
        public void DisableAndFailureRestoreTheInputAndReleaseSubscriptionsOnce(string reason)
        {
            var root = new GameObject("D058-QA-cleanup-test");
            var inputObject = new GameObject("inactive-input"); inputObject.SetActive(false);
            var catalog = CampaignTestObjects.Catalog();
            try
            {
                var observer = (MonoBehaviour)root.AddComponent(RuntimeType); Set(observer, "_scenario", "Q3early");
                var input = inputObject.AddComponent<PlayerInputReader>(); var previous = new InputDouble();
                Set(observer, "_input", input); Set(observer, "_previous", previous); input.ScriptedInput = (IScriptedPlayerInput)observer;
                Set(input, "_scriptedRetry", true);
                Set(observer, "_auto", true); Set(observer, "_autoAction", "save");
                var flow = new CampaignFlow(catalog, CampaignTestObjects.Context()); Set(observer, "_observedFlow", flow);
                var callback = (Action<CampaignSnapshot>)Delegate.CreateDelegate(typeof(Action<CampaignSnapshot>), observer,
                    RuntimeType.GetMethod("FlowChanged", Private)); flow.SnapshotChanged += callback;
                int released = 0;
                var unsub = (List<Action>)RuntimeType.GetField("_unsub", Private).GetValue(observer); unsub.Add(() => ++released);
                var other = new InputDouble(); if (reason == "another-owner") input.ScriptedInput = other;
                if (reason == "failure")
                {
                    LogAssert.Expect(LogType.Error, "[QA-D058-Closure-Failure] forced-test");
                    RuntimeType.GetMethod("Guard", Private).Invoke(observer, new object[] { (Action)(() => { throw new InvalidOperationException("forced-test"); }) });
                }
                else
                {
                    observer.enabled = false;
                    // En EditMode Unity no llama a OnDisable de un MonoBehaviour sin ExecuteAlways: invocarlo como en Play.
                    RuntimeType.GetMethod("OnDisable", Private).Invoke(observer, null);
                }
                Assert.That(input.ScriptedInput, Is.SameAs(reason == "another-owner" ? other : previous));
                Assert.That(typeof(PlayerInputReader).GetField("_scriptedRetry", Private).GetValue(input), Is.False);
                Assert.That(typeof(CampaignFlow).GetField("SnapshotChanged", Private).GetValue(flow), Is.Null);
                Assert.That(unsub.Count, Is.Zero); Assert.That(released, Is.EqualTo(1));
                Assert.That(RuntimeType.GetField("_autoAction", Private).GetValue(observer), Is.Null);
                RuntimeType.GetMethod("OnDestroy", Private).Invoke(observer, null);
                Assert.That(released, Is.EqualTo(1)); // OnDisable + OnDestroy son idempotentes.
            }
            finally { UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(inputObject); UnityEngine.Object.DestroyImmediate(catalog); }
        }
        [TestCase("Q6a")] [TestCase("Q4b")]
        public void RestoreAutoCommandsRejectUnaccreditedRoutesBeforeLookingForAnAvatar(string scenario)
        {
            var root = new GameObject("D058-B8h-fix1-route-gate"); root.SetActive(false);
            try
            {
                var observer = root.AddComponent(RuntimeType); Set(observer, "_auto", true); Set(observer, "_scenario", scenario);
                var error = Assert.Throws<TargetInvocationException>(() => RuntimeType.GetMethod("AutoCommand", Private)
                    .Invoke(observer, new object[] { "auto-part" }));
                Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
                Assert.That(error.InnerException.Message, Is.EqualTo(D058QaClosureContract.AutoUnavailableReason(scenario)));
                Assert.That(error.InnerException.Message, Does.Contain("barridos de cápsula"));
                Assert.That(RuntimeType.GetField("_autoAction", Private).GetValue(observer), Is.Null);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        [TestCase(false, "Q6b")] [TestCase(true, "Q3early")]
        public void AutoCommandsRequireTheExplicitFlagAndASupportedScenario(bool auto, string scenario)
        {
            var root = new GameObject("D058-QA-auto-gate-test"); root.SetActive(false);
            try
            {
                var observer = root.AddComponent(RuntimeType); Set(observer, "_auto", auto); Set(observer, "_scenario", scenario);
                var error = Assert.Throws<TargetInvocationException>(() => RuntimeType.GetMethod("AutoCommand", Private).Invoke(observer, new object[] { "auto-menu" }));
                Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
