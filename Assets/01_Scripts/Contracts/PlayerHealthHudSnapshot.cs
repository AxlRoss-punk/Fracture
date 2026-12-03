namespace Fracture.Contracts
{
    public readonly struct PlayerHealthHudSnapshot
    {
        public PlayerHealthSnapshot Personal { get; }
        public PlayerHealthSnapshot Companion { get; }
        public bool Downed { get; }
        public bool CompanionDowned { get; }
        public int Lives { get; }
        public CampaignRecoveryPhase Phase { get; }
        public CampaignRecoveryCause Cause { get; }
        public LevelId Destination { get; }
        public string DestinationName { get; }
        public double Until { get; }
        public bool WriteFailed { get; }
        public PlayerHealthHudSnapshot(PlayerHealthSnapshot personal, bool downed, PlayerHealthSnapshot companion,
            bool companionDowned, int lives, CampaignRecoveryPhase phase, CampaignRecoveryCause cause,
            LevelId destination, double until, bool writeFailed, string destinationName = "")
        {
            Personal = personal; Downed = downed; Companion = companion; CompanionDowned = companionDowned;
            Lives = lives; Phase = phase; Cause = cause; Destination = destination; Until = until; WriteFailed = writeFailed;
            DestinationName = destinationName ?? "";
        }
    }
}
