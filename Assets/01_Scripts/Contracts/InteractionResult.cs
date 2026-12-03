namespace Fracture.Contracts
{
    public enum InteractionReason
    {
        Invalid = 0,
        InProgress,
        Activated,
        AlreadyActive,
        Interrupted,
        NoTarget,
        Blocked,
        OutOfRange,
        InactivePlayer,
        Obsolete,
        UnknownObjective,
        AlreadyCollected,
        ResourceFull
    }

    public readonly struct InteractionResult
    {
        public ObjectiveId Objective { get; }
        public InteractionReason Reason { get; }
        public float Progress { get; }
        public bool Accepted => Reason == InteractionReason.InProgress
            || Reason == InteractionReason.Activated || Reason == InteractionReason.AlreadyActive;
        public InteractionResult(ObjectiveId objective, InteractionReason reason, float progress = 0f)
        {
            Objective = objective;
            Reason = reason;
            Progress = progress;
        }
    }
}
