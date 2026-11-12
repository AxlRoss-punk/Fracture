using Fracture.Contracts;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    // SessionLaunch es un buzón estático entre escenas: cada caso deja el buzón vacío.
    public sealed class SessionLaunchTests
    {
        [SetUp]
        public void SetUp() => SessionLaunch.Set(SessionRole.None, null);

        [TearDown]
        public void TearDown() => SessionLaunch.Set(SessionRole.None, null);

        [Test]
        public void EmptyMailboxCannotBeConsumed()
        {
            Assert.That(SessionLaunch.HasPending, Is.False);
            Assert.That(SessionLaunch.TryConsume(out SessionRole role, out string room), Is.False);
            Assert.That(role, Is.EqualTo(SessionRole.None));
            Assert.That(room, Is.Empty);
        }

        [TestCase(SessionRole.Host)]
        [TestCase(SessionRole.Client)]
        public void ValidRequestIsNormalizedAndConsumedExactlyOnce(SessionRole requestedRole)
        {
            SessionLaunch.Set(requestedRole, "  sala de prueba  ");
            Assert.That(SessionLaunch.HasPending, Is.True);
            Assert.That(SessionLaunch.TryConsume(out SessionRole role, out string room), Is.True);
            Assert.That(role, Is.EqualTo(requestedRole));
            Assert.That(room, Is.EqualTo("sala de prueba"));
            Assert.That(SessionLaunch.HasPending, Is.False);

            Assert.That(SessionLaunch.TryConsume(out role, out room), Is.False);
            Assert.That(role, Is.EqualTo(SessionRole.None));
            Assert.That(room, Is.Empty);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("sala\n1")]
        [TestCase("sala\t1")]
        [TestCase("sala\u00001")]
        [TestCase("sala\u20281")]
        [TestCase("sala\u20291")]
        public void InvalidNameIsRejectedAndRemovedFromMailbox(string invalidRoom)
        {
            SessionLaunch.Set(SessionRole.Host, invalidRoom);
            Assert.That(SessionLaunch.TryConsume(out _, out _), Is.False);
            Assert.That(SessionLaunch.HasPending, Is.False);
            Assert.That(SessionLaunch.TryConsume(out _, out _), Is.False);
        }

        [Test]
        public void RoleNoneCancelsPendingRequestEvenWithValidName()
        {
            SessionLaunch.Set(SessionRole.Client, "anterior");
            SessionLaunch.Set(SessionRole.None, "sala válida");
            Assert.That(SessionLaunch.HasPending, Is.False);
            Assert.That(SessionLaunch.TryConsume(out SessionRole role, out _), Is.False);
            Assert.That(role, Is.EqualTo(SessionRole.None));
            Assert.That(SessionLaunch.HasPending, Is.False);
        }

        [Test]
        public void LatestRequestReplacesPreviousRoleAndRoom()
        {
            SessionLaunch.Set(SessionRole.Host, "anterior");
            SessionLaunch.Set(SessionRole.Client, "nueva");
            Assert.That(SessionLaunch.TryConsume(out SessionRole role, out string room), Is.True);
            Assert.That(role, Is.EqualTo(SessionRole.Client));
            Assert.That(room, Is.EqualTo("nueva"));
            Assert.That(SessionLaunch.TryConsume(out _, out _), Is.False);
        }
    }
}
