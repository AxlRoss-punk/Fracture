using System;
using Fracture.Contracts;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class SessionSnapshotTests
    {
        [Test]
        public void DefaultIsAnEmptyInactiveSessionWithTwoPlaces()
        {
            SessionSnapshot snapshot = default;
            Assert.That(snapshot.State, Is.EqualTo(SessionState.Inactive));
            Assert.That(snapshot.Role, Is.EqualTo(SessionRole.None));
            Assert.That(snapshot.SessionName, Is.Empty);
            Assert.That(snapshot.PlayerCount, Is.Zero);
            Assert.That(snapshot.Capacity, Is.EqualTo(2));
            Assert.That(snapshot.LastReason, Is.EqualTo(SessionEndReason.None));
            Assert.That(default(SessionRequest).IsValid, Is.False);
            var constructed = new SessionSnapshot(SessionState.Inactive, SessionRole.None, null, 0);
            Assert.That(snapshot == constructed, Is.True);
            Assert.That(snapshot.GetHashCode(), Is.EqualTo(constructed.GetHashCode()));
        }

        [Test]
        public void RequestTrimsOuterSpacesAndPreservesCaseAndInternalSpaces()
        {
            var request = new SessionRequest("  Laboratorio Á-1  ");
            Assert.That(request.IsValid, Is.True);
            Assert.That(request.SessionName, Is.EqualTo("Laboratorio Á-1"));
            var snapshot = new SessionSnapshot(SessionState.Creating, SessionRole.Host, "  Laboratorio Á-1  ", 0);
            Assert.That(snapshot.SessionName, Is.EqualTo(request.SessionName));
        }

        [TestCase(null), TestCase(""), TestCase("   "), TestCase("\tSala"), TestCase("Sala\n"),
            TestCase("Sala\0A"), TestCase("Sala\u2028A"), TestCase("Sala\u2029A")]
        public void InvalidRequestNamesAreRejectedWithoutProducingAUsableName(string name)
        {
            Assert.That(SessionRequest.TryNormalizeName(name, out string normalized), Is.False);
            Assert.That(normalized, Is.Empty);
            Assert.Throws<ArgumentException>(() => new SessionRequest(name));
        }

        [TestCase(SessionState.Creating, SessionRole.Host, 0)]
        [TestCase(SessionState.Joining, SessionRole.Client, 0)]
        [TestCase(SessionState.Loading, SessionRole.Host, 1)]
        [TestCase(SessionState.Loading, SessionRole.Client, 2)]
        [TestCase(SessionState.Playing, SessionRole.Host, 1)]
        [TestCase(SessionState.Playing, SessionRole.Client, 2)]
        [TestCase(SessionState.Closing, SessionRole.Client, 0)]
        public void SessionStatesPreserveRoleNameAndOccupancy(SessionState state, SessionRole role, int count)
        {
            var snapshot = new SessionSnapshot(state, role, "Sala", count);
            Assert.That(snapshot.State, Is.EqualTo(state));
            Assert.That(snapshot.Role, Is.EqualTo(role));
            Assert.That(snapshot.SessionName, Is.EqualTo("Sala"));
            Assert.That(snapshot.PlayerCount, Is.EqualTo(count));
            Assert.That(snapshot.Capacity, Is.EqualTo(2));
        }

        [TestCase(-1), TestCase(3)]
        public void OccupancyCannotBeNegativeOrExceedTwo(int count)
            => Assert.Throws<ArgumentOutOfRangeException>(() =>
                new SessionSnapshot(SessionState.Loading, SessionRole.Host, "Sala", count));

        [TestCase(0), TestCase(1), TestCase(3)]
        public void CapacityIsAlwaysTwo(int capacity)
            => Assert.Throws<ArgumentOutOfRangeException>(() =>
                new SessionSnapshot(SessionState.Creating, SessionRole.Host, "Sala", 0, capacity: capacity));

        [Test]
        public void UnknownEnumValuesAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SessionSnapshot((SessionState)99, SessionRole.None, "", 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SessionSnapshot(SessionState.Inactive, (SessionRole)99, "", 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SessionSnapshot(SessionState.Inactive, SessionRole.None, "", 0,
                (SessionEndReason)99));
        }

        [Test]
        public void InactiveCannotRetainPlayersOrAnActiveRole()
        {
            Assert.Throws<ArgumentException>(() => new SessionSnapshot(SessionState.Inactive, SessionRole.Host, "Sala", 0));
            Assert.Throws<ArgumentException>(() => new SessionSnapshot(SessionState.Inactive, SessionRole.None, "Sala", 1));
        }

        [TestCase(null), TestCase(""), TestCase("  "), TestCase("Sala\nA")]
        public void ActiveSessionRequiresAValidName(string name)
            => Assert.Throws<ArgumentException>(() => new SessionSnapshot(SessionState.Loading, SessionRole.Host, name, 1));

        [Test]
        public void ActiveSessionRequiresRoleAndPlayingRequiresAtLeastOnePlayer()
        {
            Assert.Throws<ArgumentException>(() => new SessionSnapshot(SessionState.Loading, SessionRole.None, "Sala", 1));
            Assert.Throws<ArgumentException>(() => new SessionSnapshot(SessionState.Creating, SessionRole.Client, "Sala", 0));
            Assert.Throws<ArgumentException>(() => new SessionSnapshot(SessionState.Joining, SessionRole.Host, "Sala", 0));
            Assert.Throws<ArgumentException>(() => new SessionSnapshot(SessionState.Playing, SessionRole.Host, "Sala", 0));
        }

        [TestCase(SessionState.Creating, SessionRole.Host)]
        [TestCase(SessionState.Joining, SessionRole.Client)]
        [TestCase(SessionState.Loading, SessionRole.Host)]
        [TestCase(SessionState.Playing, SessionRole.Host)]
        public void FailureReasonsCannotDescribeAnOpenSession(SessionState state, SessionRole role)
            => Assert.Throws<ArgumentException>(() => new SessionSnapshot(state, role, "Sala", 1, SessionEndReason.ConnectionLost));

        [TestCase(SessionEndReason.RoomFull), TestCase(SessionEndReason.SessionNotFound), TestCase(SessionEndReason.HostLeft),
            TestCase(SessionEndReason.ConnectionLost), TestCase(SessionEndReason.IncompatibleVersion), TestCase(SessionEndReason.Cancelled)]
        public void EndReasonsSurviveClosingAndFinalCleanup(SessionEndReason reason)
        {
            var closing = new SessionSnapshot(SessionState.Closing, SessionRole.Client, "Sala", 0, reason);
            var inactive = new SessionSnapshot(SessionState.Inactive, SessionRole.None, "Sala", 0, reason);
            Assert.That(closing.LastReason, Is.EqualTo(reason));
            Assert.That(inactive.LastReason, Is.EqualTo(reason));
        }

        [Test]
        public void CopiesAndEqualityIncludeSessionIdentityOccupancyAndReason()
        {
            var original = new SessionSnapshot(SessionState.Playing, SessionRole.Host, "Sala", 2);
            SessionSnapshot copy = original;
            var fewer = new SessionSnapshot(SessionState.Playing, SessionRole.Host, "Sala", 1);
            var otherName = new SessionSnapshot(SessionState.Playing, SessionRole.Host, "sala", 2);
            var otherRole = new SessionSnapshot(SessionState.Playing, SessionRole.Client, "Sala", 2);
            var loading = new SessionSnapshot(SessionState.Loading, SessionRole.Host, "Sala", 2);
            Assert.That(copy == original, Is.True);
            Assert.That(original.Equals((object)copy), Is.True);
            Assert.That(original.GetHashCode(), Is.EqualTo(copy.GetHashCode()));
            Assert.That(copy.PlayerCount, Is.EqualTo(2));
            Assert.That(original != fewer && original != otherName && original != otherRole && original != loading, Is.True);
            Assert.That(default(SessionSnapshot) != new SessionSnapshot(SessionState.Inactive, SessionRole.None, "", 0,
                SessionEndReason.Cancelled), Is.True);
        }
    }
}
