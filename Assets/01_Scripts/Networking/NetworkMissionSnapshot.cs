namespace Fracture.Networking
{
    /// <summary>
    /// Estado completo publicado por el host: permite reconstruir la presentación sin replay.
    /// Sesión y época no se reutilizan. Revision ordena todas las publicaciones de este sobre,
    /// incluidas las de solo tiempo; no basta copiar la revisión de objetivos del dominio.
    /// No fija serialización, tick rate, admisión de jugadores ni permisos de reinicio.
    /// </summary>
    public readonly struct NetworkMissionSnapshot
    {
        public ulong SessionId { get; }
        public ulong MissionEpoch { get; }
        public ulong Revision { get; }
        public NetworkObjectiveSnapshot First { get; }
        public NetworkObjectiveSnapshot Second { get; }
        public bool IsCompleted { get; }
        public double MissionTime { get; }
        public int ActivatedCount => (First.IsActivated ? 1 : 0) + (Second.IsActivated ? 1 : 0);
        public bool ExitOpen => ActivatedCount == 2;
        public bool IsValid => SessionId != 0 && MissionEpoch != 0
            && First.IsValid && Second.IsValid && First.ObjectiveId != Second.ObjectiveId
            && !double.IsNaN(MissionTime) && !double.IsInfinity(MissionTime) && MissionTime >= 0d
            && (!IsCompleted || ExitOpen);

        public NetworkMissionSnapshot(ulong sessionId, ulong missionEpoch, ulong revision,
            NetworkObjectiveSnapshot first, NetworkObjectiveSnapshot second,
            bool isCompleted = false, double missionTime = 0d)
        {
            SessionId = sessionId;
            MissionEpoch = missionEpoch;
            Revision = revision;
            First = first;
            Second = second;
            IsCompleted = isCompleted;
            MissionTime = missionTime;
        }
    }
}
