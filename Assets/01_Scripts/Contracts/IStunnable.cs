namespace Fracture.Contracts
{
    /// <summary>Control temporal para B1; no contiene daño ni neutralización.</summary>
    public interface IStunnable
    {
        EntityId StunId { get; }
        ulong StunGeneration { get; }
        bool TryStun(in CampaignActionContext context, in SimulationStep step, float duration);
    }
}
