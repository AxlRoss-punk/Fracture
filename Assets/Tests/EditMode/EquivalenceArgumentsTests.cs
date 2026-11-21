using Fracture.QA;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class EquivalenceArgumentsTests
    {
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
