namespace Fracture.Contracts
{
    public readonly struct ObjectiveSnapshot
    {
        public ObjectiveId Id { get; }
        public bool IsActivated { get; }
        public float Progress { get; }
        public ObjectiveSnapshot(ObjectiveId id, bool isActivated, float progress)
        {
            Id = id;
            IsActivated = isActivated;
            Progress = progress;
        }
    }

    /// <summary>Copia por valor. Progreso común = máximo individual, nunca suma de jugadores.</summary>
    public readonly struct MissionSnapshot
    {
        public ObjectiveSnapshot First { get; }
        public ObjectiveSnapshot Second { get; }
        public ulong Revision { get; }
        public bool IsCompleted { get; }
        public double MissionTime { get; }
        public int ActivatedCount => (First.IsActivated ? 1 : 0) + (Second.IsActivated ? 1 : 0);
        public bool ExitOpen => ActivatedCount == 2;
        public MissionSnapshot(ObjectiveSnapshot first, ObjectiveSnapshot second, ulong revision,
            bool isCompleted = false, double missionTime = 0d)
        {
            First = first;
            Second = second;
            Revision = revision;
            IsCompleted = isCompleted;
            MissionTime = missionTime;
        }
    }
}
