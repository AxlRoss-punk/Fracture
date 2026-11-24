using System;
using System.Reflection;
using NUnit.Framework;

namespace Fracture.Tests
{
    /// <summary>-fracture-region (solo QA): región fija para host y cliente lanzados por separado (Claude, 23-nov).</summary>
    public sealed class QaRegionArgumentTests
    {
        private static bool Parse(string[] args, out string region)
        {
            var type = Type.GetType("Fracture.Networking.FusionAdapter.FusionSessionGateway, Fracture.Networking.Fusion", true);
            var method = type.GetMethod("TryQaRegion", BindingFlags.NonPublic | BindingFlags.Static, null,
                new[] { typeof(string[]), typeof(string).MakeByRefType() }, null);
            Assert.That(method, Is.Not.Null);
            var parameters = new object[] { args, null };
            bool ok = (bool)method.Invoke(null, parameters);
            region = (string)parameters[1];
            return ok;
        }

        [TestCase(new[] { "-fracture-host", "sala", "-fracture-region", "sa" }, "sa")]
        [TestCase(new[] { "-fracture-region", "usw" }, "usw")]
        public void AcceptsLowercaseRegion(string[] args, string expected)
        {
            Assert.That(Parse(args, out string region), Is.True);
            Assert.That(region, Is.EqualTo(expected));
        }

        [TestCase("")]
        [TestCase("-fracture-region")]
        [TestCase("-fracture-region SA")]
        [TestCase("-fracture-region s")]
        [TestCase("-fracture-region toolongx")]
        [TestCase("-fracture-region s-a")]
        public void IgnoresMissingOrInvalidRegion(string line)
        {
            var args = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            Assert.That(Parse(args, out string region), Is.False);
            Assert.That(region, Is.Null);
        }

        [Test]
        public void IgnoresNullArguments() => Assert.That(Parse(null, out _), Is.False);
    }
}
