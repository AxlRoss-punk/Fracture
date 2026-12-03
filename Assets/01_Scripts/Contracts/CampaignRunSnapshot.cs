using System;

namespace Fracture.Contracts
{
    public enum CampaignRecoveryPhase { Playing, Preparing, Restoring, GameOver }
    public readonly struct CampaignRunSnapshot
    {
        public ulong RunId { get; }
        public ulong WorldEpoch { get; }
        public ulong Revision { get; }
        public int Lives { get; }
        public CampaignRecoveryPhase Recovery { get; }
        public string LastSaveId { get; }
        public CampaignRunSnapshot(ulong runId, ulong worldEpoch, ulong revision, int lives,
            CampaignRecoveryPhase recovery, string lastSaveId = "")
        {
            if (runId == 0 || worldEpoch == 0 || lives < 0 || !Enum.IsDefined(typeof(CampaignRecoveryPhase), recovery))
                throw new ArgumentException("Campaña sin identidad, época o vidas válidas.");
            RunId = runId; WorldEpoch = worldEpoch; Revision = revision; Lives = lives;
            Recovery = recovery; LastSaveId = lastSaveId ?? "";
        }
    }
}
