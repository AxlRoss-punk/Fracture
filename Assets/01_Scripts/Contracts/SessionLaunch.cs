namespace Fracture.Contracts
{
    /// <summary>
    /// Petición de sesión que el menú deja antes de cargar la escena cooperativa (F4-01). La escena cooperativa
    /// la consume al arrancar y crea o se une a la sala; así el menú no depende de Fusion.
    /// </summary>
    public static class SessionLaunch
    {
        private static SessionRole _role;
        private static string _room = string.Empty;

        public static bool HasPending => _role != SessionRole.None;

        /// <summary>Consulta del selector de composición; SessionDebugMenu conserva el consumo en Start.</summary>
        public static SessionRole PendingRole => _role;

        private static bool _commandLineTaken;

        /// <summary>
        /// Argumentos de QA (-fracture-host/-join/-individual) una sola vez por proceso: el menú y el selector de
        /// composición comparten este consumo, así que al volver al menú Individual no reinterpreta los argumentos.
        /// </summary>
        public static string[] TakeCommandLineOnce()
        {
            if (_commandLineTaken) return new string[0];
            _commandLineTaken = true;
            return System.Environment.GetCommandLineArgs() ?? new string[0];
        }

        /// <summary>Aviso para el menú (p. ej. «El host salió de la sala»); se muestra una vez al volver (D-014).</summary>
        public static string Notice { get; private set; } = string.Empty;
        public static void SetNotice(string notice) => Notice = notice ?? string.Empty;
        public static string ConsumeNotice() { string notice = Notice; Notice = string.Empty; return notice; }

        public static void Set(SessionRole role, string room)
        {
            _role = role;
            _room = room ?? string.Empty;
        }

        /// <summary>Entrega la petición una sola vez.</summary>
        public static bool TryConsume(out SessionRole role, out string room)
        {
            role = _role;
            room = _room;
            _role = SessionRole.None;
            _room = string.Empty;
            return role != SessionRole.None && SessionRequest.TryNormalizeName(room, out room);
        }
    }
}
