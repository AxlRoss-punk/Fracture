using System;
using System.Globalization;
using System.IO;
using Fracture.Contracts;
using Fracture.QA;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class EquivalenceCsvTests
    {
        [TestCase(2449UL), TestCase(2508UL)]
        public void GravityConfirmationPreservesObservedTickAndDoesNotReplaceLocalGravity(ulong arrival)
        {
            // fix9m-tp/T4-10: host 2408/64=37.625; snapshot cliente 2446/64=38.21875.
            // El comparador debe seguir evaluando los 38 ticks, con confirmación aparte.
            const float dt = 1f / 64;
            double observedTime = 27.15625 + (arrival - 2449) * (double)dt;
            var writer = new StringWriter();
            using (var csv = new EquivalenceCsv(writer, "r", "Quieto", "T4", "Cliente", "N1_Experimento"))
            {
                var observed = new SimulationStep(arrival, dt, arrival * (double)dt);
                csv.Row(0, 27.109375, 2446, dt, "event", "gravity", target: "C4", value: "1");
                var message = new QaObservationMessage("gravity_confirmed", "", "C4", "1", Vector3.zero,
                    "source_epoch=0;source_dt=0.015625", 2408, 56);
                csv.RelayedGravity(0, observedTime, observed, message, arrival);
            }
            string[] rows = writer.ToString().Split('\n');
            Assert.That(rows[1], Does.Contain("\"2446\",\"0.015625\",\"event\",\"gravity\""));
            Assert.That(rows[2], Does.Contain("\"" + EquivalenceCsv.N(observedTime) + "\",\"" + arrival
                + "\",\"0.015625\",\"event\",\"gravity_confirmed\""));
            Assert.That(rows[2], Does.Contain("source_tick=2408;source_seq=56;observation_tick=" + arrival + ";arrival_tick=" + arrival));
            Assert.That((arrival - 2408) * (double)dt, Is.GreaterThan(.55), "No borrar ni reducir el retraso observado.");
        }

        [Test]
        public void SnapshotCannotBeUsedAsAuthorityGravityConfirmation()
        {
            using (var csv = new EquivalenceCsv(new StringWriter(), "r", "Quieto", "T4", "Cliente", "N1_Experimento"))
            {
                var snapshot = new QaObservationMessage("gravity", "", "C4", "1", Vector3.zero, "", 2446, 56);
                Assert.Throws<ArgumentException>(() => csv.RelayedGravity(0, 27.109375,
                    new SimulationStep(2446, 1f / 64, 2446 / 64d), snapshot, 2446));
            }
        }

        [TestCase(2442UL, "C4", "1", "PASA")]
        [TestCase(2443UL, "C4", "1", "PASA")]
        [TestCase(2444UL, "C4", "1", "FALLA")]
        [TestCase(2446UL, "C4", "1", "FALLA")]
        [TestCase(0UL, "C4", "1", "SIN EVIDENCIA")]
        [TestCase(2442UL, "C5", "1", "FALLA")]
        [TestCase(2442UL, "C4", "0", "FALLA")]
        public void ComparatorJudgesLocalGravityEvenWithCorrectAuthorityConfirmation(
            ulong snapshotTick, string target, string value, string expected)
        {
            // Ejecutar el comparador real sobre el CSV escrito por producción. Una confirmación
            // correcta no rescata un snapshot tardío, ausente o de otra identidad/valor.
            string directory = Path.Combine(Path.GetTempPath(), "fracture-gravity-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            string host = Path.Combine(directory, "Host.csv"), client = Path.Combine(directory, "Cliente.csv");
            try
            {
                const float dt = 1f / 64;
                using (var csv = new EquivalenceCsv(host, "r", "T4", "Quieto", "Host", "N1_Experimento"))
                    csv.Row(0, 26.5625, 2408, dt, "event", "gravity", target: "C4", value: "1");
                using (var csv = new EquivalenceCsv(client, "r", "Quieto", "T4", "Cliente", "N1_Experimento"))
                {
                    if (snapshotTick != 0)
                        csv.Row(0, 27.109375, snapshotTick, dt, "event", "gravity", target: target, value: value);
                    csv.RelayedGravity(0, 27.15625, new SimulationStep(2449, dt, 2449 / 64d),
                        new QaObservationMessage("gravity_confirmed", "", "C4", "1", Vector3.zero, "", 2408, 56), 2449);
                }
                // La raíz se obtiene del archivo de prueba, también al ejecutarlo fuera de Unity.
                string root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(TestSource()), "../../.."));
                string comparator = Path.Combine(root, "tools", "Compare-Equiv.ps1");
                Assert.That(File.Exists(comparator), Is.True, comparator);
                string Quote(string path) => "'" + path.Replace("'", "''") + "'";
                // Leer la biblioteca como texto, igual que Run-N1Qa: no cambia ExecutionPolicy.
                string command = "$ErrorActionPreference='Stop'\n. ([scriptblock]::Create([IO.File]::ReadAllText("
                    + Quote(comparator) + "))) -LibraryOnly -ToolsDirectory " + Quote(Path.GetDirectoryName(comparator))
                    + "\n$a=@(Import-Csv -LiteralPath " + Quote(host) + ")\n$b=@(Import-Csv -LiteralPath "
                    + Quote(client) + ")\nCompare-EquivSequence $a $b 'local' 'peer' $true\n";
                using (var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "powershell.exe", Arguments = "-NoProfile -NonInteractive -EncodedCommand "
                        + Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(command)),
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
                }))
                {
                    if (!process.WaitForExit(30000))
                    {
                        process.Kill();
                        process.WaitForExit();
                        Assert.Fail("Timeout del comparador.");
                    }
                    string output = process.StandardOutput.ReadToEnd().Trim();
                    string error = process.StandardError.ReadToEnd();
                    Assert.That(process.ExitCode, Is.Zero, error);
                    Assert.That(output, Is.EqualTo(expected), error);
                }
            }
            finally
            {
                foreach (string path in new[] { host, client }) if (File.Exists(path)) File.Delete(path);
                Directory.Delete(directory);
            }
        }

        private static string TestSource([System.Runtime.CompilerServices.CallerFilePath] string path = "") => path;

        [TestCase("Host", 631UL, 632UL)]
        [TestCase("Cliente", 639UL, 641UL)]
        public void FutureInputBatchDoesNotRewindCsvObservationClock(string role, ulong simulated, ulong polled)
        {
            const float dt = 1f / 64;
            var source = new EquivalenceInputSequence("T4");
            var clock = new EquivalenceObservationClock();
            var writer = new StringWriter();
            using (var csv = new EquivalenceCsv(writer, "regresion", "T4", "Quieto", role, "N1_Experimento"))
            {
                var start = new SimulationStep(simulated - 1, dt, (simulated - 1) * (double)dt);
                clock.Observe(0, start);
                source.Clock(start);
                // Fusion recoge TODO el lote antes de simularlo. El plan debe avanzar
                // por InputTick para conservar fix9l, pero ese no es el reloj de emisión.
                for (ulong tick = simulated; tick <= polled; ++tick)
                {
                    source.Sample(new SimulationStep(tick, dt, tick * (double)dt));
                    csv.Row(0, clock.Time, tick, dt, "event", "input_submitted", "local");
                }
                double future = source.ElapsedTime;
                for (ulong tick = simulated; tick <= polled; ++tick)
                {
                    var step = new SimulationStep(tick, dt, tick * (double)dt);
                    source.Clock(step);
                    if (tick == simulated) Assert.That(source.ElapsedTime, Is.LessThan(future), "Reproduce la causa original.");
                    clock.Observe(0, step);
                    csv.Row(0, clock.Time, tick, dt, "event", role == "Host" ? "input_consumed" : "stage");
                    clock.Observe(0, step); // Before/Consumed/After no triplican el tiempo.
                    csv.Row(0, clock.Time, tick, dt, "frame", "frame");
                }
            }
            double previous = -1;
            int sequence = 0;
            foreach (string line in writer.ToString().Split('\n'))
            {
                if (!line.StartsWith("\"1\",")) continue;
                string[] columns = line.TrimEnd('\r').Split(',');
                double time = double.Parse(columns[8].Trim('"'), CultureInfo.InvariantCulture);
                Assert.That(int.Parse(columns[6].Trim('"')), Is.EqualTo(++sequence));
                Assert.That(time, Is.GreaterThanOrEqualTo(previous));
                previous = time;
            }
            Assert.That(clock.Time, Is.EqualTo((polled - simulated + 1) * (double)dt));
            Assert.That(writer.ToString(), Does.Contain("\"" + polled + "\",\"0.015625\",\"event\",\"input_submitted\""),
                "Conservar el tick real del input anticipado.");
        }

        [Test]
        public void ObservationClockSurvivesEpochReloadWithoutCountingLoadTimeOrRepeatingTicks()
        {
            var clock = new EquivalenceObservationClock();
            clock.Observe(0, new SimulationStep(100, .02f, 2));
            clock.Observe(0, new SimulationStep(101, .02f, 2.02));
            clock.Observe(0, new SimulationStep(100, .02f, 2));
            Assert.That(clock.Time, Is.EqualTo(.02).Within(1e-10));
            clock.Observe(1, new SimulationStep(0, .02f, 0));
            clock.Observe(1, new SimulationStep(1, .02f, .02));
            Assert.That(clock.Time, Is.EqualTo(.04).Within(1e-10));
        }

        [Test]
        public void RestartLogicalSkipDoesNotCountAsObservedSimulationDuration()
        {
            var source = new EquivalenceInputSequence("T6");
            var clock = new EquivalenceObservationClock();
            const float dt = 1f / 64;
            double start = 0;
            foreach (var leg in source.Legs)
            { if (leg.Name == "R_larga") break; start += leg.Seconds; }
            source.Clock(new SimulationStep(0, dt, 0));
            clock.Observe(0, new SimulationStep(0, dt, 0));
            var restart = new SimulationStep(896, dt, start + 4);
            source.Clock(restart);
            clock.Observe(0, restart);
            source.ResumeAfterRestart();
            source.Clock(new SimulationStep(0, dt, 0));
            clock.Observe(1, new SimulationStep(0, dt, 0));
            Assert.That(source.ElapsedTime, Is.GreaterThan(clock.Time + .29), "El plan salta el resto de R_larga.");
            Assert.That(clock.Time, Is.EqualTo(start + 4));
        }

        [Test]
        public void CsvHasRoleSceneSchemaAndEscapesCommaQuoteAndNewlineWithInvariantNumbers()
        {
            var previous = CultureInfo.CurrentCulture;
            var writer = new StringWriter();
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-ES");
                using (var csv = new EquivalenceCsv(writer, "r1", "T1", "Quieto", "Host", "N1_Experimento"))
                    csv.Row(0, 1.25, 10, .02, "event", "probe", detail: "a,\"b\"\nc");
                string text = writer.ToString();
                Assert.That(text.StartsWith(EquivalenceCsv.Header), Is.True);
                Assert.That(text, Does.Contain("\"Host\",\"N1_Experimento\""));
                Assert.That(text, Does.Contain("\"1.25\""));
                Assert.That(text, Does.Contain("\"a,\"\"b\"\"\nc\""));
            }
            finally { CultureInfo.CurrentCulture = previous; }
        }
        [Test]
        public void CsvNeverOverwritesPreviousRun()
        {
            string path = Path.Combine(Path.GetTempPath(), "fracture-qa-" + Guid.NewGuid().ToString("N") + ".csv");
            try
            {
                using (new EquivalenceCsv(path, "r", "T1", "Quieto", "Offline", "N1_Experimento")) { }
                Assert.Throws<IOException>(() => new EquivalenceCsv(path, "r", "T1", "Quieto", "Offline", "N1_Experimento"));
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }
        [Test]
        public void CsvRejectsNonfiniteValuesAndUnknownRoles()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => EquivalenceCsv.N(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => EquivalenceCsv.N(double.PositiveInfinity));
            Assert.Throws<ArgumentException>(() => new EquivalenceCsv(new StringWriter(), "r", "T1", "Quieto", "otro", "N1"));
        }
    }
}
