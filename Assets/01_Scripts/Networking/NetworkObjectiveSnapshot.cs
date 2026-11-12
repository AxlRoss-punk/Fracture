namespace Fracture.Networking
{
    /// <summary>
    /// Copia del estado visible de un objetivo, sin dependencias del motor ni del transporte.
    /// El adaptador convierte ObjectiveId.Value; el progreso es el máximo individual, nunca la suma.
    /// </summary>
    public readonly struct NetworkObjectiveSnapshot
    {
        public ulong ObjectiveId { get; }
        public bool IsActivated { get; }
        public float Progress { get; }
        public bool IsValid => ObjectiveId != 0 && !float.IsNaN(Progress)
            && !float.IsInfinity(Progress) && Progress >= 0f && Progress <= 1f
            && (!IsActivated || Progress == 1f);

        public NetworkObjectiveSnapshot(ulong objectiveId, bool isActivated, float progress)
        {
            ObjectiveId = objectiveId;
            IsActivated = isActivated;
            Progress = progress;
        }
    }
}
