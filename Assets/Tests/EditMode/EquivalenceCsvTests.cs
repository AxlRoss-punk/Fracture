using System;
using System.Globalization;
using System.IO;
using Fracture.QA;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class EquivalenceCsvTests
    {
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
