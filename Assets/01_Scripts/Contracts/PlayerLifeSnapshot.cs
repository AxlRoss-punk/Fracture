namespace Fracture.Contracts
{
    public enum PlayerLifeState { Active, Downed }
    public enum PlayerDownedCause { Sentinel, Fall }

    /// <summary>Estado por valor; los vencimientos usan el reloj del conductor.</summary>
    public readonly struct PlayerLifeSnapshot
    {
        public PlayerId Player { get; }
        public PlayerLifeState State { get; }
        public ulong Generation { get; }
        public double RespawnAt { get; }
        public double GraceUntil { get; }
        public bool RespawnBlocked { get; }
        public PlayerLifeSnapshot(PlayerId player, PlayerLifeState state, ulong generation,
            double respawnAt, double graceUntil, bool respawnBlocked)
        {
            Player = player;
            State = state;
            Generation = generation;
            RespawnAt = respawnAt;
            GraceUntil = graceUntil;
            RespawnBlocked = respawnBlocked;
        }
    }
}
