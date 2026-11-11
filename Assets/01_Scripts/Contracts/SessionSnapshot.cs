using System;

namespace Fracture.Contracts
{
    public enum SessionState { Inactive, Creating, Joining, Loading, Playing, Closing }
    public enum SessionRole { None, Host, Client }
    public enum SessionEndReason { None, RoomFull, SessionNotFound, HostLeft, ConnectionLost, IncompatibleVersion, Cancelled }

    /// <summary>Nombre sin espacios exteriores ni caracteres de control; default no es una solicitud válida.</summary>
    public readonly struct SessionRequest
    {
        public string SessionName { get; }
        public bool IsValid => !string.IsNullOrEmpty(SessionName);

        public SessionRequest(string sessionName)
        {
            if (!TryNormalizeName(sessionName, out string normalized))
                throw new ArgumentException("Indica un nombre de sesión sin caracteres de control.", nameof(sessionName));
            SessionName = normalized;
        }

        /// <summary>Regla compartida con el menú; no impone límites propios de un transporte aún no instalado.</summary>
        public static bool TryNormalizeName(string sessionName, out string normalized)
        {
            normalized = string.Empty;
            if (string.IsNullOrWhiteSpace(sessionName)) return false;
            foreach (char character in sessionName)
                if (char.IsControl(character) || character == '\u2028' || character == '\u2029') return false;
            normalized = sessionName.Trim();
            return true;
        }
    }

    /// <summary>
    /// Copia por valor. default es Inactive, sin rol, nombre ni jugadores, con capacidad dos.
    /// Loading puede incluir espera de admisión; Playing admite uno o dos jugadores.
    /// El transporte decide cuándo empieza la misión: el aforo no decide esa transición (P-013 pendiente).
    /// </summary>
    public readonly struct SessionSnapshot : IEquatable<SessionSnapshot>
    {
        public const int MaximumPlayers = 2;
        private readonly string _sessionName;
        public SessionState State { get; }
        public SessionRole Role { get; }
        public string SessionName => _sessionName ?? string.Empty;
        public int PlayerCount { get; }
        public int Capacity => MaximumPlayers;
        /// <summary>Último fallo/cierre; se conserva hasta la siguiente solicitud admitida. None incluye salida normal.</summary>
        public SessionEndReason LastReason { get; }

        public SessionSnapshot(SessionState state, SessionRole role, string sessionName, int playerCount,
            SessionEndReason lastReason = SessionEndReason.None, int capacity = MaximumPlayers)
        {
            if (!Enum.IsDefined(typeof(SessionState), state)) throw new ArgumentOutOfRangeException(nameof(state));
            if (!Enum.IsDefined(typeof(SessionRole), role)) throw new ArgumentOutOfRangeException(nameof(role));
            if (!Enum.IsDefined(typeof(SessionEndReason), lastReason)) throw new ArgumentOutOfRangeException(nameof(lastReason));
            if (capacity != MaximumPlayers) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (playerCount < 0 || playerCount > capacity) throw new ArgumentOutOfRangeException(nameof(playerCount));

            string name = string.Empty;
            if (!string.IsNullOrEmpty(sessionName) && !SessionRequest.TryNormalizeName(sessionName, out name))
                throw new ArgumentException("Nombre de sesión inválido.", nameof(sessionName));
            if (state == SessionState.Inactive)
            {
                if (role != SessionRole.None || playerCount != 0)
                    throw new ArgumentException("Una sesión inactiva no conserva rol ni jugadores.");
            }
            else if (role == SessionRole.None || name.Length == 0)
                throw new ArgumentException("Una sesión activa requiere rol y nombre.");

            if ((state == SessionState.Creating && role != SessionRole.Host)
                || (state == SessionState.Joining && role != SessionRole.Client))
                throw new ArgumentException("El rol no corresponde a la solicitud de sesión.", nameof(role));
            if (state == SessionState.Playing && playerCount == 0)
                throw new ArgumentException("Una sesión en juego requiere al menos un jugador.", nameof(playerCount));
            if (lastReason != SessionEndReason.None && state != SessionState.Inactive && state != SessionState.Closing)
                throw new ArgumentException("Los motivos de fallo o cierre pertenecen a Closing/Inactive.", nameof(lastReason));

            State = state;
            Role = role;
            _sessionName = name;
            PlayerCount = playerCount;
            LastReason = lastReason;
        }

        public bool Equals(SessionSnapshot other) => State == other.State && Role == other.Role
            && SessionName == other.SessionName && PlayerCount == other.PlayerCount && LastReason == other.LastReason;
        public override bool Equals(object obj) => obj is SessionSnapshot other && Equals(other);
        public override int GetHashCode() => ((((int)State * 397 ^ (int)Role) * 397 ^ SessionName.GetHashCode())
            * 397 ^ PlayerCount) * 397 ^ (int)LastReason;
        public static bool operator ==(SessionSnapshot left, SessionSnapshot right) => left.Equals(right);
        public static bool operator !=(SessionSnapshot left, SessionSnapshot right) => !left.Equals(right);
    }
}
