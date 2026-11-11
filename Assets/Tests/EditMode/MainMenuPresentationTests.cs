using System;
using Fracture.Contracts;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class MainMenuPresentationTests
    {
        private static SessionSnapshot Snapshot(SessionState state, SessionRole role = SessionRole.Host, int count = 0,
            SessionEndReason reason = SessionEndReason.None)
            => new SessionSnapshot(state, state == SessionState.Inactive ? SessionRole.None : role, "Sala", count, reason);

        [Test]
        public void OfflineMenuStartsIndividualOnceAndCanReturnWithoutAnyGateway()
        {
            using (var menu = new MainMenuPresentation())
            {
                int starts = 0;
                menu.IndividualRequested += () => ++starts;
                Assert.That(menu.CanStartIndividual && menu.CanExit, Is.True);
                Assert.That(menu.CanCreateSession || menu.CanJoinSession || menu.CanLeaveSession, Is.False);
                Assert.That(menu.TryCreateSession() || menu.TryJoinSession(), Is.False);
                Assert.That(menu.TryStartIndividual(), Is.True);
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Individual));
                Assert.That(menu.TryStartIndividual() || menu.TryExit() || menu.TryLeaveSession(), Is.False);
                Assert.That(starts, Is.EqualTo(1));
                Assert.That(menu.ReturnFromIndividual(), Is.True);
                Assert.That(menu.CanStartIndividual, Is.True);
                Assert.That(menu.ReturnFromIndividual(), Is.False);
            }
        }

        [Test]
        public void IndividualAndExitNeverRequestNetworkOperations()
        {
            var gateway = new SessionGatewayDouble();
            using (var menu = new MainMenuPresentation(gateway))
            {
                menu.TryStartIndividual();
                gateway.Publish(default);
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Individual));
                menu.ReturnFromIndividual();
                int exits = 0;
                menu.ExitRequested += () => ++exits;
                Assert.That(menu.TryExit(), Is.True);
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Exiting));
                Assert.That(menu.TryExit() || menu.TryStartIndividual(), Is.False);
                gateway.Publish(default);
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Exiting));
                Assert.That(exits, Is.EqualTo(1));
                Assert.That(gateway.HostRequests + gateway.JoinRequests + gateway.LeaveRequests, Is.Zero);
            }
        }

        [TestCase(null), TestCase(""), TestCase("  "), TestCase("Sala\nA"), TestCase("Sala\u2028A")]
        public void InvalidNamesDisableCooperativeChoicesAndShowValidationWithoutSending(string name)
        {
            var gateway = new SessionGatewayDouble();
            using (var menu = new MainMenuPresentation(gateway))
            {
                menu.SetSessionName(name);
                Assert.That(menu.CanCreateSession || menu.CanJoinSession, Is.False);
                Assert.That(menu.TryCreateSession() || menu.TryJoinSession(), Is.False);
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Ready));
                Assert.That(menu.Message, Is.EqualTo("Indica un nombre de sesión sin caracteres de control."));
                Assert.That(menu.CanStartIndividual && menu.CanExit, Is.True);
                Assert.That(gateway.HostRequests + gateway.JoinRequests, Is.Zero);
            }
        }

        [TestCase(true), TestCase(false)]
        public void RequestsNormalizeNameAndLatchBeforeTheFirstGatewaySnapshot(bool host)
        {
            var gateway = new SessionGatewayDouble();
            using (var menu = new MainMenuPresentation(gateway))
            {
                menu.SetSessionName("  Sala  ");
                Assert.That(menu.CanCreateSession && menu.CanJoinSession, Is.True);
                Assert.That(host ? menu.TryCreateSession() : menu.TryJoinSession(), Is.True);
                Assert.That(menu.State, Is.EqualTo(host ? MainMenuState.Creating : MainMenuState.Joining));
                Assert.That(menu.Session.State, Is.EqualTo(SessionState.Inactive), "La intención no fabrica un snapshot de conexión.");
                Assert.That(gateway.LastRequest.SessionName, Is.EqualTo("Sala"));
                Assert.That(menu.SessionName, Is.EqualTo("Sala"));
                Assert.That(menu.TryCreateSession() || menu.TryJoinSession() || menu.TryStartIndividual() || menu.TryExit(), Is.False);
                Assert.That(menu.SetSessionName("Otra"), Is.False);
                Assert.That(menu.CanLeaveSession, Is.True);
                gateway.Publish(default);
                Assert.That(menu.State, Is.EqualTo(host ? MainMenuState.Creating : MainMenuState.Joining));
                Assert.That(gateway.HostRequests, Is.EqualTo(host ? 1 : 0));
                Assert.That(gateway.JoinRequests, Is.EqualTo(host ? 0 : 1));
            }
        }

        [TestCase(true), TestCase(false)]
        public void OnlineProgressIsDrivenBySnapshotsAndReadsCurrentOnlyWhenBinding(bool host)
        {
            var gateway = new SessionGatewayDouble();
            using (var menu = new MainMenuPresentation(gateway))
            {
                menu.SetSessionName("Sala");
                if (host) menu.TryCreateSession(); else menu.TryJoinSession();
                SessionRole role = host ? SessionRole.Host : SessionRole.Client;
                gateway.Publish(Snapshot(host ? SessionState.Creating : SessionState.Joining, role));
                gateway.Publish(Snapshot(SessionState.Loading, role, host ? 1 : 2));
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Loading));
                gateway.Publish(Snapshot(SessionState.Playing, role, 2));
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Playing));
                Assert.That(menu.Message, Is.Empty);
                Assert.That(menu.Session.PlayerCount, Is.EqualTo(2));
                Assert.That(menu.CanStartIndividual || menu.CanCreateSession || menu.CanJoinSession || menu.CanExit, Is.False);
                Assert.That(menu.CanLeaveSession, Is.True);
                Assert.That(gateway.CurrentReads, Is.EqualTo(1));
            }
        }

        [TestCase(false), TestCase(true)]
        public void OccupancyDoesNotChooseWhenTheMissionStarts(bool waitForSecond)
        {
            var gateway = new SessionGatewayDouble();
            using (var menu = new MainMenuPresentation(gateway))
            {
                menu.SetSessionName("Sala");
                menu.TryCreateSession();
                gateway.Publish(Snapshot(SessionState.Loading, count: 1));
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Loading));
                if (waitForSecond)
                {
                    gateway.Publish(Snapshot(SessionState.Loading, count: 2));
                    Assert.That(menu.State, Is.EqualTo(MainMenuState.Loading), "Dos jugadores no confirman por sí solos el inicio.");
                }
                gateway.Publish(Snapshot(SessionState.Playing, count: waitForSecond ? 2 : 1));
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Playing));
            }
        }

        [TestCase(SessionEndReason.RoomFull, "La sesión está llena (2 jugadores).")]
        [TestCase(SessionEndReason.SessionNotFound, "No se encontró la sesión.")]
        [TestCase(SessionEndReason.HostLeft, "El host salió. Has vuelto al menú.")]
        [TestCase(SessionEndReason.ConnectionLost, "Se perdió la conexión con la sesión.")]
        [TestCase(SessionEndReason.IncompatibleVersion, "La versión del juego no es compatible con la sesión.")]
        [TestCase(SessionEndReason.Cancelled, "Solicitud de sesión cancelada.")]
        public void FailuresReturnToMenuWithTheirReasonAndAllowRetry(SessionEndReason reason, string message)
        {
            var gateway = new SessionGatewayDouble();
            using (var menu = new MainMenuPresentation(gateway))
            {
                menu.SetSessionName("Sala");
                menu.TryJoinSession();
                gateway.Publish(Snapshot(SessionState.Inactive, reason: reason));
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Ready));
                Assert.That(menu.Message, Is.EqualTo(message));
                Assert.That(menu.Session.LastReason, Is.EqualTo(reason));
                Assert.That(menu.CanStartIndividual && menu.CanCreateSession && menu.CanJoinSession && menu.CanExit, Is.True);
                Assert.That(menu.CanLeaveSession, Is.False);
                Assert.That(menu.TryJoinSession(), Is.True);
                Assert.That(menu.Message, Is.EqualTo("Uniéndose a la sesión…"));
                Assert.That(gateway.JoinRequests, Is.EqualTo(2));
            }
        }

        [Test]
        public void FullRoomDoesNotPretendTheRejectedClientOccupiesAThirdPlace()
        {
            var gateway = new SessionGatewayDouble();
            using (var menu = new MainMenuPresentation(gateway))
            {
                menu.SetSessionName("Sala");
                menu.TryJoinSession();
                gateway.Publish(Snapshot(SessionState.Joining, SessionRole.Client));
                gateway.Publish(Snapshot(SessionState.Inactive, reason: SessionEndReason.RoomFull));
                Assert.That(menu.Session.PlayerCount, Is.Zero);
                Assert.That(menu.Session.Capacity, Is.EqualTo(2));
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Ready));
                Assert.That(menu.Message, Does.Contain("llena"));
            }
        }

        [Test]
        public void RepeatedFailureOnANewAttemptCompletesEvenWithoutAnIntermediateSnapshot()
        {
            var gateway = new SessionGatewayDouble();
            using (var menu = new MainMenuPresentation(gateway))
            {
                menu.SetSessionName("Sala");
                SessionSnapshot failure = Snapshot(SessionState.Inactive, reason: SessionEndReason.SessionNotFound);
                menu.TryJoinSession();
                gateway.Publish(failure);
                menu.TryJoinSession();
                gateway.Publish(failure);
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Ready));
                Assert.That(menu.Message, Is.EqualTo("No se encontró la sesión."));
                Assert.That(gateway.JoinRequests, Is.EqualTo(2));
                int changes = 0;
                menu.Changed += () => ++changes;
                gateway.Publish(failure);
                Assert.That(changes, Is.Zero, "El mismo resultado fuera de una solicitud pendiente no se presenta dos veces.");
            }
        }

        [Test]
        public void HostContinuesWhenClientLeavesButClientReturnsToMenuWhenHostLeaves()
        {
            var gateway = new SessionGatewayDouble();
            gateway.Publish(Snapshot(SessionState.Playing, count: 2));
            using (var menu = new MainMenuPresentation(gateway))
            {
                gateway.Publish(Snapshot(SessionState.Playing, count: 1));
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Playing));
                Assert.That(menu.Session.Role, Is.EqualTo(SessionRole.Host));
                Assert.That(menu.Message, Is.Empty);
            }
            gateway.Publish(Snapshot(SessionState.Playing, SessionRole.Client, 2));
            using (var menu = new MainMenuPresentation(gateway))
            {
                gateway.Publish(Snapshot(SessionState.Closing, SessionRole.Client, 0, SessionEndReason.HostLeft));
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Closing));
                Assert.That(menu.CanStartIndividual || menu.CanJoinSession, Is.False);
                gateway.Publish(Snapshot(SessionState.Inactive, reason: SessionEndReason.HostLeft));
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Ready));
                Assert.That(menu.Message, Is.EqualTo("El host salió. Has vuelto al menú."));
                Assert.That(gateway.HostRequests + gateway.JoinRequests + gateway.LeaveRequests, Is.Zero,
                    "La presentación no intenta migrar host ni abrir otra conexión.");
            }
        }

        [TestCase(SessionState.Creating, SessionRole.Host)]
        [TestCase(SessionState.Joining, SessionRole.Client)]
        [TestCase(SessionState.Loading, SessionRole.Client)]
        public void CancellationWaitsForCleanupAndIgnoresInFlightConnectionProgress(SessionState state, SessionRole role)
        {
            var gateway = new SessionGatewayDouble();
            gateway.Publish(Snapshot(state, role));
            using (var menu = new MainMenuPresentation(gateway))
            {
                Assert.That(menu.TryLeaveSession(), Is.True);
                Assert.That(menu.TryLeaveSession(), Is.False);
                Assert.That(gateway.LeaveRequests, Is.EqualTo(1));
                gateway.Publish(Snapshot(SessionState.Loading, role, 1));
                gateway.Publish(Snapshot(SessionState.Playing, role, 2));
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Closing));
                Assert.That(menu.TryCreateSession() || menu.TryJoinSession() || menu.TryExit() || menu.TryStartIndividual(), Is.False);
                gateway.Publish(Snapshot(SessionState.Inactive, reason: SessionEndReason.Cancelled));
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Ready));
                Assert.That(menu.Message, Is.EqualTo("Solicitud de sesión cancelada."));
                Assert.That(menu.CanStartIndividual && menu.CanJoinSession, Is.True);
            }
        }

        [Test]
        public void CanCancelBeforeTheGatewayPublishesItsFirstSnapshot()
        {
            var gateway = new SessionGatewayDouble();
            using (var menu = new MainMenuPresentation(gateway))
            {
                menu.SetSessionName("Sala");
                menu.TryJoinSession();
                Assert.That(menu.TryLeaveSession(), Is.True);
                gateway.Publish(Snapshot(SessionState.Inactive, reason: SessionEndReason.Cancelled));
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Ready));
                Assert.That(gateway.JoinRequests, Is.EqualTo(1));
                Assert.That(gateway.LeaveRequests, Is.EqualTo(1));
            }
        }

        [Test]
        public void LeavingPlayDisablesNewChoicesUntilTheInactiveSnapshot()
        {
            var gateway = new SessionGatewayDouble();
            gateway.Publish(Snapshot(SessionState.Playing, count: 2));
            using (var menu = new MainMenuPresentation(gateway))
            {
                Assert.That(menu.TryLeaveSession(), Is.True);
                Assert.That(menu.CanExit || menu.CanJoinSession || menu.CanLeaveSession, Is.False);
                gateway.Publish(Snapshot(SessionState.Closing, count: 1));
                gateway.Publish(default);
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Ready));
                Assert.That(menu.Message, Is.Empty);
                Assert.That(menu.TryLeaveSession(), Is.False);
                Assert.That(gateway.LeaveRequests, Is.EqualTo(1));
            }
        }

        [Test]
        public void SynchronousGatewayCallbacksKeepTheirFinalStateAndCannotRepeatAnInFlightRequest()
        {
            var gateway = new SessionGatewayDouble();
            using (var menu = new MainMenuPresentation(gateway))
            {
                menu.SetSessionName("Sala");
                gateway.OnHost = () =>
                {
                    Assert.That(menu.TryCreateSession() || menu.TryJoinSession(), Is.False);
                    gateway.Publish(Snapshot(SessionState.Loading, count: 1));
                    gateway.Publish(Snapshot(SessionState.Playing, count: 1));
                };
                Assert.That(menu.TryCreateSession(), Is.True);
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Playing));
                Assert.That(gateway.HostRequests, Is.EqualTo(1));
                gateway.OnLeave = () => gateway.Publish(default);
                Assert.That(menu.TryLeaveSession(), Is.True);
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Ready));
            }
        }

        [Test]
        public void BindingUsesCurrentAndRepeatedSnapshotsDoNotRepeatPresentationChanges()
        {
            var gateway = new SessionGatewayDouble();
            SessionSnapshot current = Snapshot(SessionState.Playing, count: 1);
            gateway.Publish(current);
            using (var menu = new MainMenuPresentation(gateway))
            {
                Assert.That(menu.State, Is.EqualTo(MainMenuState.Playing));
                Assert.That(menu.SessionName, Is.EqualTo("Sala"));
                int changes = 0;
                menu.Changed += () => ++changes;
                gateway.Publish(current);
                gateway.Publish(Snapshot(SessionState.Playing, count: 2));
                gateway.Publish(Snapshot(SessionState.Playing, count: 2));
                Assert.That(changes, Is.EqualTo(1));
                Assert.That(menu.Session.PlayerCount, Is.EqualTo(2));
                Assert.That(gateway.CurrentReads, Is.EqualTo(1));
            }
        }

        [Test]
        public void DisposeIsIdempotentUnsubscribesAndDoesNotOwnTheNetworkLifetime()
        {
            var gateway = new SessionGatewayDouble();
            var menu = new MainMenuPresentation(gateway);
            Assert.That(gateway.SubscriberCount, Is.EqualTo(1));
            int changes = 0;
            menu.Changed += () => ++changes;
            menu.Dispose();
            menu.Dispose();
            Assert.That(gateway.SubscriberCount, Is.Zero);
            gateway.Publish(Snapshot(SessionState.Loading, count: 1));
            Assert.That(changes, Is.Zero);
            Assert.That(menu.SetSessionName("Sala") || menu.TryCreateSession() || menu.TryJoinSession()
                || menu.TryLeaveSession() || menu.TryStartIndividual() || menu.TryExit() || menu.ReturnFromIndividual(), Is.False);
            Assert.That(menu.CanStartIndividual || menu.CanCreateSession || menu.CanJoinSession || menu.CanExit
                || menu.CanLeaveSession || menu.CanEditSessionName, Is.False);
            Assert.That(gateway.HostRequests + gateway.JoinRequests + gateway.LeaveRequests, Is.Zero);
        }
    }

    /// <summary>Doble pasivo: no simula transporte ni oculta duplicados; la prueba publica cada resultado.</summary>
    internal sealed class SessionGatewayDouble : ISessionGateway
    {
        private SessionSnapshot _current;
        private Action<SessionSnapshot> _changed;
        public int CurrentReads { get; private set; }
        public int HostRequests { get; private set; }
        public int JoinRequests { get; private set; }
        public int LeaveRequests { get; private set; }
        public int SubscriberCount => _changed?.GetInvocationList().Length ?? 0;
        public SessionRequest LastRequest { get; private set; }
        public Action OnHost { get; set; }
        public Action OnLeave { get; set; }
        public SessionSnapshot Current { get { ++CurrentReads; return _current; } }
        public event Action<SessionSnapshot> SessionStateChanged { add => _changed += value; remove => _changed -= value; }

        public void RequestHost(in SessionRequest request)
        {
            if (!request.IsValid) throw new ArgumentException(nameof(request));
            ++HostRequests;
            LastRequest = request;
            OnHost?.Invoke();
        }

        public void RequestJoin(in SessionRequest request)
        {
            if (!request.IsValid) throw new ArgumentException(nameof(request));
            ++JoinRequests;
            LastRequest = request;
        }

        public void RequestLeave() { ++LeaveRequests; OnLeave?.Invoke(); }

        public void Publish(SessionSnapshot snapshot)
        {
            _current = snapshot;
            _changed?.Invoke(snapshot);
        }
    }
}
