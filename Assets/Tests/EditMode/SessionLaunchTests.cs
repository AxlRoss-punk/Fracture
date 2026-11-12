using Fracture.Contracts;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    // SessionLaunch es un buzón estático entre escenas: cada caso deja el buzón vacío.
    public sealed class SessionLaunchTests
    {
        [SetUp]
        public void SetUp() => ClearMailboxes();

        [TearDown]
        public void TearDown() => ClearMailboxes();

        // Relevo 2 (8f54b97): el aviso y la solicitud son buzones independientes entre escenas.
        private static void ClearMailboxes()
        {
            SessionLaunch.Set(SessionRole.None, null);
            SessionLaunch.SetNotice(null);
        }

        [Test]
        public void EmptyNoticeCanBeConsumedRepeatedly()
        {
            Assert.That(SessionLaunch.Notice, Is.Empty);
            Assert.That(SessionLaunch.ConsumeNotice(), Is.Empty);
            Assert.That(SessionLaunch.ConsumeNotice(), Is.Empty);
        }

        [Test]
        public void HostLeftNoticeIsConsumedExactlyOnce()
        {
            const string notice = "El host salió de la sala. Has vuelto al menú.";
            SessionLaunch.SetNotice(notice);
            Assert.That(SessionLaunch.Notice, Is.EqualTo(notice));
            Assert.That(SessionLaunch.ConsumeNotice(), Is.EqualTo(notice));
            Assert.That(SessionLaunch.Notice, Is.Empty);
            Assert.That(SessionLaunch.ConsumeNotice(), Is.Empty);
        }

        [TestCase(null)]
        [TestCase("")]
        public void EmptyNoticeClearsPreviousMessage(string emptyNotice)
        {
            SessionLaunch.SetNotice("anterior");
            SessionLaunch.SetNotice(emptyNotice);
            Assert.That(SessionLaunch.Notice, Is.Empty);
            Assert.That(SessionLaunch.ConsumeNotice(), Is.Empty);
        }

        [Test]
        public void LatestNoticeReplacesPreviousMessage()
        {
            SessionLaunch.SetNotice("anterior");
            SessionLaunch.SetNotice("Se perdió la conexión con la sala.");
            Assert.That(SessionLaunch.ConsumeNotice(), Is.EqualTo("Se perdió la conexión con la sala."));
            Assert.That(SessionLaunch.ConsumeNotice(), Is.Empty);
        }

        [TestCase(SessionRole.Host)]
        [TestCase(SessionRole.Client)]
        public void ConsumingNoticePreservesPendingRequest(SessionRole requestedRole)
        {
            SessionLaunch.Set(requestedRole, "sala");
            SessionLaunch.SetNotice("aviso");
            Assert.That(SessionLaunch.ConsumeNotice(), Is.EqualTo("aviso"));
            Assert.That(SessionLaunch.HasPending, Is.True);
            Assert.That(SessionLaunch.TryConsume(out SessionRole role, out string room), Is.True);
            Assert.That(role, Is.EqualTo(requestedRole));
            Assert.That(room, Is.EqualTo("sala"));
        }

        [Test]
        public void ConsumingOrCancellingRequestPreservesNotice()
        {
            SessionLaunch.SetNotice("aviso");
            SessionLaunch.Set(SessionRole.Client, "sala");
            Assert.That(SessionLaunch.TryConsume(out _, out _), Is.True);
            SessionLaunch.Set(SessionRole.None, null);
            Assert.That(SessionLaunch.ConsumeNotice(), Is.EqualTo("aviso"));
        }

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
        public void ReadingPendingRoleDoesNotConsumeRequest(SessionRole requestedRole)
        {
            Assert.That(SessionLaunch.PendingRole, Is.EqualTo(SessionRole.None));
            SessionLaunch.Set(requestedRole, "  sala  ");
            Assert.That(SessionLaunch.PendingRole, Is.EqualTo(requestedRole));
            Assert.That(SessionLaunch.PendingRole, Is.EqualTo(requestedRole));
            Assert.That(CompositionModeResolver.Resolve(SessionLaunch.PendingRole, null), Is.EqualTo(CompositionMode.Network));
            Assert.That(SessionLaunch.TryConsume(out SessionRole role, out string room), Is.True);
            Assert.That(role, Is.EqualTo(requestedRole));
            Assert.That(room, Is.EqualTo("sala"));
            Assert.That(SessionLaunch.PendingRole, Is.EqualTo(SessionRole.None));
            Assert.That(SessionLaunch.TryConsume(out _, out _), Is.False);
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

        [Test]
        public void CommandLineIsTakenOnlyOncePerProcess()
        {
            // Menú y selector comparten el consumo (F3-08a): tras la primera lectura, nadie vuelve a ver -fracture-*.
            Assert.That(SessionLaunch.TakeCommandLineOnce(), Is.Not.Null);
            Assert.That(SessionLaunch.TakeCommandLineOnce(), Is.Empty);
            Assert.That(SessionLaunch.TakeCommandLineOnce(), Is.Empty);
        }
    }
}
