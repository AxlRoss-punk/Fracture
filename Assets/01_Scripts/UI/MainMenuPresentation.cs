using System;
using Fracture.Contracts;

namespace Fracture.UI
{
    public enum MainMenuState { Ready, Individual, Creating, Joining, Loading, Playing, Closing, Exiting }

    /// <summary>
    /// Modelo de menú sin escena ni framework visual. La composición escucha las solicitudes
    /// individual/salir y enlaza Changed con la vista. Dispose retira la suscripción, no cierra la sesión.
    /// </summary>
    public sealed class MainMenuPresentation : IDisposable
    {
        private readonly ISessionGateway _gateway;
        private bool _disposed;
        public event Action Changed;
        public event Action IndividualRequested;
        public event Action ExitRequested;
        public MainMenuState State { get; private set; }
        public SessionSnapshot Session { get; private set; }
        public string SessionName { get; private set; } = string.Empty;
        public string Message { get; private set; } = string.Empty;
        public bool CanEditSessionName => !_disposed && State == MainMenuState.Ready;
        public bool CanStartIndividual => CanEditSessionName;
        public bool CanExit => CanEditSessionName;
        public bool CanCreateSession => CanEditSessionName && _gateway != null
            && SessionRequest.TryNormalizeName(SessionName, out _);
        public bool CanJoinSession => CanCreateSession;
        public bool CanLeaveSession => !_disposed && _gateway != null
            && (State == MainMenuState.Creating || State == MainMenuState.Joining
                || State == MainMenuState.Loading || State == MainMenuState.Playing);

        /// <summary>Gateway opcional: el menú individual funciona completamente offline.</summary>
        public MainMenuPresentation(ISessionGateway gateway = null)
        {
            _gateway = gateway;
            if (_gateway == null) return;
            _gateway.SessionStateChanged += OnSessionChanged;
            Session = _gateway.Current;
            SessionName = Session.SessionName;
            ApplySession(Session);
        }

        public bool SetSessionName(string sessionName)
        {
            if (!CanEditSessionName) return false;
            SessionName = sessionName ?? string.Empty;
            Message = string.Empty;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Los retornos bool confirman solo una intención local, nunca una conexión o carga.</summary>
        public bool TryCreateSession() => RequestSession(true);
        public bool TryJoinSession() => RequestSession(false);

        private bool RequestSession(bool host)
        {
            if (!CanEditSessionName || _gateway == null) return false;
            if (!SessionRequest.TryNormalizeName(SessionName, out string normalized))
            {
                Message = "Indica un nombre de sesión sin caracteres de control.";
                Changed?.Invoke();
                return false;
            }
            SessionName = normalized;
            var request = new SessionRequest(normalized);
            // Bloquea una segunda pulsación incluso si el primer snapshot tarda en llegar.
            State = host ? MainMenuState.Creating : MainMenuState.Joining;
            Message = host ? "Creando sesión…" : "Uniéndose a la sesión…";
            if (host) _gateway.RequestHost(in request);
            else _gateway.RequestJoin(in request);
            Changed?.Invoke();
            return true;
        }

        public bool TryLeaveSession()
        {
            if (!CanLeaveSession) return false;
            State = MainMenuState.Closing;
            Message = "Cerrando sesión…";
            _gateway.RequestLeave();
            Changed?.Invoke();
            return true;
        }

        public bool TryStartIndividual()
        {
            if (!CanStartIndividual) return false;
            State = MainMenuState.Individual;
            Message = string.Empty;
            IndividualRequested?.Invoke();
            Changed?.Invoke();
            return true;
        }

        /// <summary>La composición offline lo llama al volver al menú, también si falló su carga.</summary>
        public bool ReturnFromIndividual()
        {
            if (_disposed || State != MainMenuState.Individual) return false;
            State = MainMenuState.Ready;
            Changed?.Invoke();
            return true;
        }

        public bool TryExit()
        {
            if (!CanExit) return false;
            State = MainMenuState.Exiting;
            Message = string.Empty;
            ExitRequested?.Invoke();
            Changed?.Invoke();
            return true;
        }

        private void OnSessionChanged(SessionSnapshot snapshot)
        {
            if (_disposed || State == MainMenuState.Individual || State == MainMenuState.Exiting) return;
            bool terminalResponse = snapshot.State == SessionState.Inactive && State != MainMenuState.Ready
                && (State == MainMenuState.Closing || snapshot.LastReason != SessionEndReason.None);
            if (snapshot == Session && !terminalResponse) return;
            ApplySession(snapshot);
            Changed?.Invoke();
        }

        private void ApplySession(SessionSnapshot snapshot)
        {
            Session = snapshot;
            // Cancelar domina callbacks de conexión/carga ya en vuelo hasta confirmar la limpieza.
            if (State == MainMenuState.Closing && snapshot.State != SessionState.Inactive)
            {
                if (snapshot.LastReason != SessionEndReason.None) Message = ReasonMessage(snapshot.LastReason);
                return;
            }
            switch (snapshot.State)
            {
                case SessionState.Creating: State = MainMenuState.Creating; Message = "Creando sesión…"; break;
                case SessionState.Joining: State = MainMenuState.Joining; Message = "Uniéndose a la sesión…"; break;
                case SessionState.Loading: State = MainMenuState.Loading; Message = "Preparando sesión…"; break;
                case SessionState.Playing: State = MainMenuState.Playing; Message = string.Empty; break;
                case SessionState.Closing: State = MainMenuState.Closing; Message = "Cerrando sesión…"; break;
                default: State = MainMenuState.Ready; Message = string.Empty; break;
            }
            if (snapshot.LastReason != SessionEndReason.None) Message = ReasonMessage(snapshot.LastReason);
        }

        public static string ReasonMessage(SessionEndReason reason)
        {
            switch (reason)
            {
                case SessionEndReason.RoomFull: return "La sesión está llena (2 jugadores).";
                case SessionEndReason.SessionNotFound: return "No se encontró la sesión.";
                case SessionEndReason.HostLeft: return "El host salió. Has vuelto al menú.";
                case SessionEndReason.ConnectionLost: return "Se perdió la conexión con la sesión.";
                case SessionEndReason.IncompatibleVersion: return "La versión del juego no es compatible con la sesión.";
                case SessionEndReason.Cancelled: return "Solicitud de sesión cancelada.";
                default: return string.Empty;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_gateway != null) _gateway.SessionStateChanged -= OnSessionChanged;
        }
    }
}
