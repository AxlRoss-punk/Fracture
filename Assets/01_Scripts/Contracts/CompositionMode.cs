namespace Fracture.Contracts
{
    public enum CompositionMode { Offline, Network }

    /// <summary>Elige la composición sin consumir la petición ni depender de Unity o Fusion (F3-08a).</summary>
    public static class CompositionModeResolver
    {
        public static CompositionMode Resolve(SessionRole pendingRole, string[] commandLineArgs)
        {
            if (pendingRole == SessionRole.Host || pendingRole == SessionRole.Client)
                return CompositionMode.Network;

            if (commandLineArgs != null)
                for (int i = 0; i < commandLineArgs.Length - 1; i++)
                    if ((commandLineArgs[i] == "-fracture-host" || commandLineArgs[i] == "-fracture-join")
                        && SessionRequest.TryNormalizeName(commandLineArgs[i + 1], out _))
                        return CompositionMode.Network;

            return CompositionMode.Offline;
        }
    }
}
