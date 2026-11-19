namespace Fracture.Contracts
{
    public readonly struct CampaignLevel
    {
        public LevelId Id { get; }
        public string Name { get; }
        public string ScenePath { get; }
        public bool IsFinal { get; }
        public bool Enabled { get; }

        public CampaignLevel(LevelId id, string name, string scenePath, bool isFinal, bool enabled)
        { Id = id; Name = name; ScenePath = scenePath; IsFinal = isFinal; Enabled = enabled; }
    }

    /// <summary>Vista por valor del catálogo compartido. UI no necesita conocer ScriptableObjects de Missions.</summary>
    public interface ICampaignCatalog
    {
        string CampaignId { get; }
        bool IsValid { get; }
        int Count { get; }
        float VictoryCountdownSeconds { get; }
        RestartDuringCountdown RestartDuringCountdown { get; }
        CampaignLevel GetLevel(int index);
        int IndexOf(LevelId level);
    }
}
