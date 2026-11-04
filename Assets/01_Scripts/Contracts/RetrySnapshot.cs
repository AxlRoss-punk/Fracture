namespace Fracture.Contracts
{
    public enum RetryAction { None, Checkpoint, RestartMission }

    public readonly struct RetrySnapshot
    {
        public bool IsHeld { get; }
        public bool Consumed { get; }
        public double HeldSeconds { get; }
        public float CheckpointSeconds { get; }
        public float RestartSeconds { get; }
        public RetrySnapshot(bool held, bool consumed, double seconds, float checkpoint, float restart)
        { IsHeld = held; Consumed = consumed; HeldSeconds = seconds; CheckpointSeconds = checkpoint; RestartSeconds = restart; }
    }
}
