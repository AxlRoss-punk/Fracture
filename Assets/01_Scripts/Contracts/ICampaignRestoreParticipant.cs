namespace Fracture.Contracts
{
    public readonly struct CampaignRestoreRequest
    {
        public CampaignRunSnapshot Run { get; }
        public CampaignSaveRecord Save { get; }
        public CampaignRestoreRequest(CampaignRunSnapshot run, CampaignSaveRecord save)
        { Run = run; Save = save; }
    }
    /// <summary>B4/B5 llaman desde el conductor existente. Preparar no modifica el mundo; Apply no hace E/S
    /// ni carga escenas. Si Apply falla, la admisión permanece cerrada.</summary>
    public interface ICampaignRestoreParticipant
    {
        string RestoreId { get; }
        bool PrepareRestore(in CampaignRestoreRequest request, out string diagnostic);
        void ApplyRestore(in CampaignRestoreRequest request);
    }
}
