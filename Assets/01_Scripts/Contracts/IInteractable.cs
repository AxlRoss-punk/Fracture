namespace Fracture.Contracts
{
    /// <summary>Interacción instantánea: requiere un nuevo flanco de E, incluso tras un rechazo.</summary>
    public interface IPressInteractable : IInteractable { }
    /// <summary>Solo el servicio de autoridad concede una interacción; no es un RPC.</summary>
    public interface IInteractable
    {
        ObjectiveId Id { get; }
        string DisplayName { get; }
        ObjectiveSnapshot GetState(PlayerId player);
        InteractionResult TryInteract(in ValidatedInteraction interaction);
        void CancelInteraction(PlayerId player, ulong generation);
    }
}
