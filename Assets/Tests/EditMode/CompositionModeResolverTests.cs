using Fracture.Contracts;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class CompositionModeResolverTests
    {
        [Test]
        public void NullArgumentsWithoutRequestSelectOffline()
            => Assert.That(CompositionModeResolver.Resolve(SessionRole.None, null), Is.EqualTo(CompositionMode.Offline));

        [Test]
        public void EmptyArgumentsWithoutRequestSelectOffline()
            => Assert.That(CompositionModeResolver.Resolve(SessionRole.None, new string[0]), Is.EqualTo(CompositionMode.Offline));

        [Test]
        public void UnrelatedArgumentsSelectOffline()
            => Assert.That(CompositionModeResolver.Resolve(SessionRole.None, new[] { "Fracture.exe", "-fracture-fps" }),
                Is.EqualTo(CompositionMode.Offline));

        [Test]
        public void IndividualArgumentSelectsOffline()
            => Assert.That(CompositionModeResolver.Resolve(SessionRole.None, new[] { "-fracture-individual" }),
                Is.EqualTo(CompositionMode.Offline));

        [TestCase(SessionRole.Host)]
        [TestCase(SessionRole.Client)]
        public void PendingMenuRequestSelectsNetwork(SessionRole role)
        {
            Assert.That(CompositionModeResolver.Resolve(role, null), Is.EqualTo(CompositionMode.Network));
            Assert.That(CompositionModeResolver.Resolve(role, new[] { "-fracture-individual" }), Is.EqualTo(CompositionMode.Network));
        }

        [TestCase("-fracture-host")]
        [TestCase("-fracture-join")]
        public void ValidRoomArgumentSelectsNetwork(string option)
            => Assert.That(CompositionModeResolver.Resolve(SessionRole.None, new[] { "Fracture.exe", option, "  sala de prueba  " }),
                Is.EqualTo(CompositionMode.Network));

        [TestCase("-fracture-host", null)]
        [TestCase("-fracture-host", "")]
        [TestCase("-fracture-host", "   ")]
        [TestCase("-fracture-host", "sala\n1")]
        [TestCase("-fracture-host", "sala\u20281")]
        [TestCase("-fracture-host", "sala\u20291")]
        [TestCase("-fracture-join", null)]
        [TestCase("-fracture-join", "")]
        [TestCase("-fracture-join", "   ")]
        [TestCase("-fracture-join", "sala\n1")]
        [TestCase("-fracture-join", "sala\u20281")]
        [TestCase("-fracture-join", "sala\u20291")]
        public void InvalidRoomArgumentSelectsOffline(string option, string room)
            => Assert.That(CompositionModeResolver.Resolve(SessionRole.None, new[] { option, room }),
                Is.EqualTo(CompositionMode.Offline));

        [TestCase("-fracture-host")]
        [TestCase("-fracture-join")]
        public void OptionWithoutRoomSelectsOffline(string option)
            => Assert.That(CompositionModeResolver.Resolve(SessionRole.None, new[] { "Fracture.exe", option }),
                Is.EqualTo(CompositionMode.Offline));

        [Test]
        public void InvalidEarlierOptionDoesNotHideLaterValidRequest()
            => Assert.That(CompositionModeResolver.Resolve(SessionRole.None,
                new[] { "-fracture-host", " ", "-fracture-join", "sala" }), Is.EqualTo(CompositionMode.Network));
    }
}
