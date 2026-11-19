namespace Fracture.Contracts
{
    /// <summary>Almacenamiento opaco. La validación pertenece al dominio; Save se llama fuera de simulación.</summary>
    public interface ICampaignProgressStore
    {
        string Read();
        void Write(string value);
        void Save();
    }
}
