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
