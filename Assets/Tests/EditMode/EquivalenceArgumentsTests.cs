using Fracture.QA;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class EquivalenceArgumentsTests
    {
        [TestCase("E1")][TestCase("E2")][TestCase("E3")][TestCase("E4")]
        [TestCase("E5")][TestCase("E6")][TestCase("E7")][TestCase("E8")]
        [TestCase("F1")][TestCase("F2")][TestCase("F3")][TestCase("F4")][TestCase("F5")][TestCase("G")]
        public void N2SelectsOnlyItsOwnController(string scenario)
        {
            Assert.That(EquivalenceArguments.TryParse(new[] { "game.exe", EquivalenceArguments.N2Flag, scenario,
                "-fracture-qa-out", "QA_Salida/N2 con espacios/Host", "-fracture-host", "n2-room",
                "-fracture-scene", "Campana/N2_CampoMagnetico" }, out var c, out var error), Is.True, error);
            Assert.That(c.N2Requested, Is.True); Assert.That(c.N2Case, Is.EqualTo(scenario));
            Assert.That(c.Scenario, Is.Null); Assert.That(c.AdhesionRequested, Is.False);
            Assert.That(System.IO.Path.IsPathRooted(c.Output), Is.True);
        }
        [TestCase("-fracture-qa-adhere")][TestCase("-fracture-qa-run")]
        [TestCase("-fracture-qa-campaign")][TestCase("-fracture-qa-n2")]
        [TestCase("-fracture-qa-out")][TestCase("-fracture-qa-n2-typo")]
        [TestCase("-fracture-windqa")][TestCase("-fracture-windqa-role")]
        [TestCase("-fracture-automag")][TestCase("-fracture-autowalk")]
        [TestCase("-fracture-nosentinel")][TestCase("-fracture-n1b")]
        [TestCase("-fracture-yaw")][TestCase("-fracture-pitch")]
        public void N2RejectsConflictingUnknownAndDuplicateOptions(string extra)
        {
            Assert.That(EquivalenceArguments.TryParse(new[] { EquivalenceArguments.N2Flag, "E1",
                "-fracture-qa-out", "QA_Salida/N2", extra, "E1" }, out var c, out var error), Is.False);
            Assert.That(c, Is.Null); Assert.That(error, Is.Not.Empty);
        }
        [Test]
        public void D058ClosureFlagsDoNotActivateNorBreakTheLegacyN1Harness()
        {
            // Línea real de los automáticos B8e: el observador D058 consume sus flags; N1 no se activa ni registra error.
            Assert.That(EquivalenceArguments.TryParse(new[] { "game.exe", Fracture.Contracts.CampaignQaCommandLine.ProfileFlag, "D058",
                Fracture.Contracts.CampaignQaCommandLine.CampaignFlag, "new", "sala", Fracture.Contracts.CampaignQaCommandLine.ProgressFlag, "clave",
                "-fracture-qa-d058-scenario", "Q6b", "-fracture-qa-d058-control", "QA_Salida/x.control",
                "-fracture-qa-d058-operator", "Host", "-fracture-qa-d058-auto", "-fracture-qa-d058-cut", "Loading",
                Fracture.Contracts.CampaignQaCommandLine.SeedFlag, "N2",
                Fracture.Contracts.CampaignQaCommandLine.OfflineFlag },
                out var c, out var error), Is.False);
            Assert.That(c, Is.Null); Assert.That(error, Is.Null);
            // Una opción QA ajena sigue exigiendo el plan N1 completo.
            Assert.That(EquivalenceArguments.TryParse(new[] { "game.exe", "-fracture-qa-d058-auto", "-fracture-qa-plan", "x" },
                out _, out error), Is.False);
            Assert.That(error, Is.Not.Empty);
        }
        [TestCase("-fracture-qa-d058-run")][TestCase("-fracture-qa-d058-scenairo")][TestCase("-fracture-qa-d058-")][TestCase("-fracture-qa-d058-auto-avatars")]
        public void UnknownD058LookalikeFlagsStillFailClosed(string flag)
        {
            Assert.That(EquivalenceArguments.TryParse(new[] { "game.exe", "-fracture-qa-d058-scenario", "Q6b", flag, "x" },
                out var c, out var error), Is.False);
            Assert.That(c, Is.Null); Assert.That(error, Is.Not.Empty);
        }
        [TestCase("E0")][TestCase("E9")][TestCase("F6")][TestCase("e1")][TestCase("All")][TestCase("")]
        public void N2UnknownCasesFailClosed(string scenario)
        {
            Assert.That(EquivalenceArguments.TryParse(new[] { EquivalenceArguments.N2Flag, scenario,
                "-fracture-qa-out", "QA_Salida/N2" }, out _, out var error), Is.False);
            Assert.That(error, Is.Not.Empty);
        }
        [Test]
        public void N2RequiresBothValuesAndRejectsTemp()
        {
            foreach (var args in new[] { new[] { EquivalenceArguments.N2Flag },
                new[] { EquivalenceArguments.N2Flag, "E1" },
                new[] { "-fracture-qa-out", "QA_Salida/N2", EquivalenceArguments.N2Flag },
                new[] { EquivalenceArguments.N2Flag, "E1", "-fracture-qa-out" },
                new[] { EquivalenceArguments.N2Flag, "E1", "-fracture-qa-out", "Temp/N2" },
                new[] { EquivalenceArguments.N2Flag, "E1", "-fracture-qa-out", "QA_Salida/../tEmP/N2" } })
            {
                Assert.That(EquivalenceArguments.TryParse(args, out var c, out var error), Is.False);
                Assert.That(c, Is.Null); Assert.That(error, Is.Not.Empty);
            }
        }
        [TestCase("+", Fracture.Contracts.MagneticPolarity.Positive)]
        [TestCase("-", Fracture.Contracts.MagneticPolarity.Negative)]
        [TestCase("observe", Fracture.Contracts.MagneticPolarity.None)]
        public void AdhesionHasAnExplicitIndependentMode(string sign, Fracture.Contracts.MagneticPolarity expected)
        {
            Assert.That(EquivalenceArguments.TryParse(new[] { "-fracture-qa-adhere", sign,
                "-fracture-scene", "Campana/N2_CampoMagnetico", "-fracture-join", "qa-adh" }, out var config, out var error), Is.True, error);
            Assert.That(config.AdhesionRequested, Is.True); Assert.That(config.AdhesionSign, Is.EqualTo(expected));
            Assert.That(config.Scenario, Is.Null); Assert.That(config.Output, Is.Null);
        }
        [TestCase("-fracture-qa-run")] [TestCase("-fracture-windqa")]
        [TestCase("-fracture-automag")] [TestCase("-fracture-n1b")]
        [TestCase("-fracture-nosentinel")] [TestCase("-fracture-autofire")]
        [TestCase("-fracture-qa-campaign")] [TestCase("-fracture-qa-adhere")]
        public void AdhesionRejectsConflictingOrDuplicateScripts(string extra)
        {
            Assert.That(EquivalenceArguments.TryParse(new[] { "-fracture-qa-adhere", "+", extra, "+" },
                out var config, out var error), Is.False);
            Assert.That(config, Is.Null); Assert.That(error, Is.Not.Empty);
        }
        [TestCase(null)] [TestCase("")] [TestCase("x")] [TestCase("-fracture-host")]
        public void AdhesionRejectsMissingOrUnknownSign(string sign)
        {
            var args = sign == null ? new[] { "-fracture-qa-adhere" } : new[] { "-fracture-qa-adhere", sign };
            Assert.That(EquivalenceArguments.TryParse(args, out var config, out var error), Is.False);
            Assert.That(config, Is.Null); Assert.That(error, Is.Not.Empty);
        }
        [TestCase(WindQaOptions.DirectoryFlag)][TestCase(WindQaOptions.RoleFlag)]
        public void WindQaFlagsAreExplicitlyKnownAndNeverEnableEquivalence(string flag)
        {
            var args = new[] { WindQaOptions.DirectoryFlag, "Temp/QA espacio", WindQaOptions.RoleFlag, "Host" };
            Assert.That(WindQaOptions.IsFlag(flag), Is.True);
            Assert.That(WindQaOptions.TryParse(args, out var options, out var error), Is.True, error);
            Assert.That(System.IO.Path.IsPathRooted(options.Directory), Is.True);
            Assert.That(EquivalenceArguments.TryParse(args, out _, out error), Is.False);
            Assert.That(error, Is.Null);
        }
        [TestCase("-fracture-windqa")][TestCase("-fracture-windqa-role")][TestCase("-fracture-windqa-typo")]
        public void PartialWindQaCannotActivate(string flag)
        {
            Assert.That(WindQaOptions.TryParse(new[] { flag }, out _, out var error), Is.False);
            Assert.That(error, Is.Not.Empty);
        }
        [TestCase("-fracture-automag")][TestCase("-fracture-n1b")][TestCase("-fracture-qa-run")]
        [TestCase("-fracture-qa-campaign")][TestCase("-fracture-windqa")][TestCase("-fracture-windqa-role")]
        [TestCase("-fracture-autofire")][TestCase("-fracture-autofire-gravity")][TestCase("-fracture-autowalk")]
        [TestCase("-fracture-autointeract")][TestCase("-fracture-autoretry")][TestCase("-fracture-yaw")][TestCase("-fracture-pitch")]
        public void WindQaRejectsOtherScriptsAndDuplicateOptions(string extra)
        {
            var args = new[] { WindQaOptions.DirectoryFlag, "Temp/QA", WindQaOptions.RoleFlag, "Host", extra, "Host" };
            Assert.That(WindQaOptions.TryParse(args, out _, out var error), Is.False);
            Assert.That(error, Is.Not.Empty);
            Assert.That(EquivalenceArguments.TryParse(args, out _, out error), Is.False);
            Assert.That(error, Is.Not.Empty);
        }
        [Test]
        public void NoArgumentsAndNormalLaunchFlagsNeverEnableQA()
        {
            foreach (var args in new[] { null, new string[0], new[] { "game.exe", "-fracture-individual" },
                new[] { "-fracture-host", "qa-room" }, new[] { "-fracture-join", "qa-room" } })
            {
                Assert.That(EquivalenceArguments.TryParse(args, out var config, out string error), Is.False);
                Assert.That(config, Is.Null); Assert.That(error, Is.Null);
            }
        }
        [TestCase("-fracture-qa-out", "out")]
        [TestCase("-fracture-qa-run", "T1")]
        [TestCase("-fracture-qa-run", "inventado")]
        public void IncompleteArgumentsCannotActivate(string key, string value)
        {
            Assert.That(EquivalenceArguments.TryParse(new[] { key, value }, out var config, out string error), Is.False);
            Assert.That(config, Is.Null); Assert.That(error, Is.Not.Empty);
        }
        [Test]
        public void ExplicitPairSelectsScenarioOutputAndIndependentPeer()
        {
            Assert.That(EquivalenceArguments.TryParse(new[] { "-fracture-qa-run", "T12b", "-fracture-qa-out", "Temp/QA con espacios",
                "-fracture-qa-peer-run", "T12c", "-fracture-qa-id", "r_01", "-fracture-qa-teleport" }, out var c, out var error), Is.True);
            Assert.That(error, Is.Null); Assert.That(c.Scenario, Is.EqualTo("T12b"));
            Assert.That(c.PeerScenario, Is.EqualTo("T12c")); Assert.That(c.Teleport, Is.True);
            Assert.That(System.IO.Path.IsPathRooted(c.Output), Is.True);
        }
        [TestCase("-fracture-qa-run", "T2")]
        [TestCase("-fracture-qa-id", "../otro")]
        [TestCase("-fracture-qa-unknown", "x")]
        public void DuplicateUnknownOrUnsafeIdentifierFailsClosed(string key, string value)
        {
            Assert.That(EquivalenceArguments.TryParse(new[] { "-fracture-qa-run", "T1", "-fracture-qa-out", "Temp/QA", key, value },
                out var config, out var error), Is.False);
            Assert.That(config, Is.Null); Assert.That(error, Is.Not.Empty);
        }
    }
}
