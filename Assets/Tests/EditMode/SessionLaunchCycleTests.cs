using Fracture.Contracts;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class SessionLaunchCycleTests
    {
        [SetUp, TearDown]
        public void Clear() => SessionLaunch.Set(SessionRole.None, null);

        [TestCase("-fracture-host", SessionRole.Host, 0f)]
        [TestCase("-fracture-join", SessionRole.Client, 6.5f)]
        public void DirectSceneAndMenuShareNormalizedLaunchAndSingleUseDelay(string argument, SessionRole expected, float delay)
        {
            Assert.That(SessionLaunch.QueueCommandLine(new[] { argument, " sala ", "-fracture-join-delay", "6.5" }), Is.True);
            Assert.That(CompositionModeResolver.Resolve(SessionLaunch.PendingRole, null), Is.EqualTo(CompositionMode.Network));
            Assert.That(SessionLaunch.TryConsume(out SessionRole role, out string room, out float actualDelay), Is.True);
            Assert.That(role, Is.EqualTo(expected)); Assert.That(room, Is.EqualTo("sala")); Assert.That(actualDelay, Is.EqualTo(delay));
            Assert.That(SessionLaunch.TryConsume(out _, out _, out actualDelay), Is.False);
            Assert.That(actualDelay, Is.Zero);
            Assert.That(CompositionModeResolver.Resolve(SessionLaunch.PendingRole, null), Is.EqualTo(CompositionMode.Offline));
        }

        [TestCase("NaN"), TestCase("Infinity"), TestCase("-1"), TestCase("invalido"), TestCase("0")]
        public void InvalidDelayCannotPreventJoiningOrPolluteNextLaunch(string delay)
        {
            SessionLaunch.QueueCommandLine(new[] { "-fracture-join", "sala", "-fracture-join-delay", delay });
            Assert.That(SessionLaunch.TryConsume(out _, out _, out float actual), Is.True);
            Assert.That(actual, Is.Zero);
        }

        [TestCase("-fracture-host"), TestCase("-fracture-join")]
        public void IndividualHasSamePriorityInMenuAndDirectScene(string network)
        {
            Assert.That(SessionLaunch.QueueCommandLine(new[] { network, "sala", "-fracture-individual" }), Is.False);
            Assert.That(SessionLaunch.HasPending, Is.False);
        }

        [Test]
        public void ExplicitMenuChoiceSurvivesQaAndCanBeCancelledForIndividual()
        {
            SessionLaunch.Set(SessionRole.Host, "nueva");
            Assert.That(SessionLaunch.QueueCommandLine(new[] { "-fracture-join", "vieja" }), Is.False);
            Assert.That(SessionLaunch.TryConsume(out SessionRole role, out string room), Is.True);
            Assert.That(role, Is.EqualTo(SessionRole.Host)); Assert.That(room, Is.EqualTo("nueva"));
            SessionLaunch.Set(SessionRole.Client, "otra", 10);
            SessionLaunch.Set(SessionRole.None, null);
            Assert.That(SessionLaunch.PendingRole, Is.EqualTo(SessionRole.None));
            Assert.That(SessionLaunch.TryConsume(out _, out _, out float delay), Is.False);
            Assert.That(delay, Is.Zero);
        }

        [TestCase(SessionRole.None), TestCase((SessionRole)99)]
        public void UnknownRoleNeverActivatesNetworkComposition(SessionRole role)
        {
            SessionLaunch.Set(role, "sala");
            Assert.That(SessionLaunch.HasPending, Is.False);
            Assert.That(SessionLaunch.TryConsume(out _, out _), Is.False);
        }

        [Test]
        public void EmptyOrMalformedCommandLineDoesNotQueueAnything()
        {
            foreach (string[] args in new[] { null, new string[0], new[] { "-fracture-join" }, new[] { "-fracture-host", "  " } })
                Assert.That(SessionLaunch.QueueCommandLine(args), Is.False);
            Assert.That(SessionLaunch.HasPending, Is.False);
        }
    }
}
