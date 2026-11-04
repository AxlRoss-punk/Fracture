namespace Fracture.Contracts
{
    public readonly struct PlayerDowned
    {
        public PlayerId Player { get; }
        public PlayerDownedCause Cause { get; }
        public ulong Generation { get; }
        public ulong Tick { get; }
        public double Time { get; }
        public PlayerDowned(PlayerId player, PlayerDownedCause cause, ulong generation, in SimulationStep step)
        { Player = player; Cause = cause; Generation = generation; Tick = step.Tick; Time = step.Time; }
    }

    public readonly struct CheckpointReached
    {
        public PlayerId Player { get; }
        public CheckpointId Checkpoint { get; }
        public ulong Tick { get; }
        public double Time { get; }
        public CheckpointReached(PlayerId player, CheckpointId checkpoint, in SimulationStep step)
        { Player = player; Checkpoint = checkpoint; Tick = step.Tick; Time = step.Time; }
    }

    public readonly struct PlayerRespawned
    {
        public PlayerId Player { get; }
        public CheckpointId Checkpoint { get; }
        public ulong Generation { get; }
        public ulong Tick { get; }
        public double Time { get; }
        public PlayerRespawned(PlayerId player, CheckpointId checkpoint, ulong generation, in SimulationStep step)
        { Player = player; Checkpoint = checkpoint; Generation = generation; Tick = step.Tick; Time = step.Time; }
    }

    public readonly struct MissionCompleted
    {
        public PlayerId Player { get; }
        public ulong Tick { get; }
        public double Time { get; }
        public double MissionTime { get; }
        public MissionCompleted(PlayerId player, double missionTime, in SimulationStep step)
        { Player = player; MissionTime = missionTime; Tick = step.Tick; Time = step.Time; }
    }
}
