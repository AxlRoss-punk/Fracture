using Fracture.QA;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class EquivalenceArgumentsTests
    {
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
