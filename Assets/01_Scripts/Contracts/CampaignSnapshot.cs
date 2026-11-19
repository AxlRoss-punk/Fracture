using System;

namespace Fracture.Contracts
{
    public enum CampaignState { Playing, VictoryCountdown, Loading, Unavailable, Final }

    public readonly struct CampaignSnapshot
    {
        public CampaignState State { get; }
        public CampaignLevel Current { get; }
        public CampaignLevel Target { get; }
        public Guid RunId { get; }
        public ulong Epoch { get; }
        public ulong OperationId { get; }
        public double CountdownUntil { get; }
        public bool CanRestart { get; }
        public string Message { get; }
        public bool IsValid => RunId != Guid.Empty;

        public CampaignSnapshot(CampaignState state, CampaignLevel current, CampaignLevel target,
            Guid runId, ulong epoch, ulong operationId, double countdownUntil, bool canRestart, string message = "")
        {
            State = state; Current = current; Target = target; RunId = runId; Epoch = epoch;
            OperationId = operationId; CountdownUntil = countdownUntil; CanRestart = canRestart; Message = message;
        }
    }

    public readonly struct CampaignLoadRequest
    {
        public CampaignLevel Target { get; }
        public CampaignLaunchContext Arrival { get; }
        public CampaignLoadRequest(CampaignLevel target, CampaignLaunchContext arrival)
        { Target = target; Arrival = arrival; }
    }
}
