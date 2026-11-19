using System;

namespace Fracture.Contracts
{
    /// <summary>Identifica una llegada; no conserva objetos de la escena ni estado de misión.</summary>
    public readonly struct CampaignLaunchContext : IEquatable<CampaignLaunchContext>
    {
        public Guid RunId { get; }
        public string CampaignId { get; }
        public LevelId Level { get; }
        public ulong Epoch { get; }
        public ulong OperationId { get; }
        public bool WritesProgress { get; }
        public bool RequireRetryRelease { get; }
        public bool IsValid => RunId != Guid.Empty && !string.IsNullOrEmpty(CampaignId)
            && Level != LevelId.None && Epoch > 0;

        public CampaignLaunchContext(Guid runId, string campaignId, LevelId level, ulong epoch = 1,
            ulong operationId = 0, bool writesProgress = true, bool requireRetryRelease = false)
        {
            RunId = runId; CampaignId = campaignId; Level = level; Epoch = epoch;
            OperationId = operationId; WritesProgress = writesProgress; RequireRetryRelease = requireRetryRelease;
        }

        public bool Equals(CampaignLaunchContext other) => RunId == other.RunId && CampaignId == other.CampaignId
            && Level == other.Level && Epoch == other.Epoch && OperationId == other.OperationId
            && WritesProgress == other.WritesProgress && RequireRetryRelease == other.RequireRetryRelease;
        public override bool Equals(object obj) => obj is CampaignLaunchContext other && Equals(other);
        public override int GetHashCode() => RunId.GetHashCode() ^ Epoch.GetHashCode() ^ OperationId.GetHashCode();
    }

    /// <summary>Buzón de un solo consumo entre escenas. Una entrada directa/QA no crea campaña ni guardado.</summary>
    public static class CampaignLaunch
    {
        public static CampaignLaunchContext Pending { get; private set; }
        public static void Set(CampaignLaunchContext context) => Pending = context;
        public static void Clear() => Pending = default;
        public static bool TryConsume(string campaignId, LevelId level, out CampaignLaunchContext context)
        {
            context = Pending;
            Clear();
            return context.IsValid && context.CampaignId == campaignId && context.Level == level;
        }
        public static void ClearIfMatches(CampaignLaunchContext context)
        { if (Pending.Equals(context)) Clear(); }
    }
}
