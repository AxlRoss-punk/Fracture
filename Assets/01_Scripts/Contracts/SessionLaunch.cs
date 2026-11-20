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
        private static float _joinDelay;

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

        public static void Set(SessionRole role, string room, float joinDelay = 0f)
        {
            bool valid = (role == SessionRole.Host || role == SessionRole.Client)
                && SessionRequest.TryNormalizeName(room, out _);
            _role = valid ? role : SessionRole.None;
            _room = valid ? room : string.Empty;
            _joinDelay = valid && role == SessionRole.Client && !float.IsNaN(joinDelay)
                && !float.IsInfinity(joinDelay) && joinDelay > 0f ? joinDelay : 0f;
        }

        /// <summary>Una interpretación común para menú y acceso directo a la escena; Individual tiene prioridad.</summary>
        public static bool QueueCommandLine(string[] args)
        {
            if (args == null || HasPending) return false;
            if (System.Array.IndexOf(args, CampaignQaCommandLine.CampaignFlag) >= 0
                || System.Array.IndexOf(args, CampaignQaCommandLine.ProgressFlag) >= 0) return false;
            if (System.Array.IndexOf(args, "-fracture-individual") >= 0) return false;
            float delay = 0f;
            for (int i = 0; i < args.Length - 1; ++i)
                if (args[i] == "-fracture-join-delay")
                    float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out delay);
            for (int i = 0; i < args.Length - 1; ++i)
            {
                SessionRole role = args[i] == "-fracture-host" ? SessionRole.Host
                    : args[i] == "-fracture-join" ? SessionRole.Client : SessionRole.None;
                if (role == SessionRole.None || !SessionRequest.TryNormalizeName(args[i + 1], out string room)) continue;
                Set(role, room, delay);
                return true;
            }
            return false;
        }

        /// <summary>Entrega la petición una sola vez.</summary>
        public static bool TryConsume(out SessionRole role, out string room)
            => TryConsume(out role, out room, out _);

        public static bool TryConsume(out SessionRole role, out string room, out float joinDelay)
        {
            role = _role;
            room = _room;
            joinDelay = _joinDelay;
            _role = SessionRole.None;
            _room = string.Empty;
            _joinDelay = 0f;
            return role != SessionRole.None && SessionRequest.TryNormalizeName(room, out room);
        }
    }
}
