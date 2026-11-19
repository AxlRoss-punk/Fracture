using System;
using System.Globalization;
using System.IO;
using Fracture.Contracts;
using Fracture.QA;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class EquivalenceCsvTests
    {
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
