namespace Fracture.Contracts
{
    public readonly struct ActionBudgetReservation
    {
        public ulong Id { get; }
        public CampaignActionContext Context { get; }
        public bool IsValid => Id != 0 && Context.IsValid;
        public ActionBudgetReservation(ulong id, CampaignActionContext context) { Id = id; Context = context; }
    }
    /// <summary>La economía decide el coste. Reservar después de validar y confirmar solo tras aceptar la operación.
    /// La implementación debe deduplicar por contexto y no cobrar ni confirmar dos veces la misma reserva.</summary>
    public interface IActionBudget
    {
        bool TryReserve(in CampaignActionContext context, AbilityKind ability, out ActionBudgetReservation reservation);
        void Commit(in ActionBudgetReservation reservation);
        void Cancel(in ActionBudgetReservation reservation);
        void Invalidate(ulong runId, ulong worldEpoch);
    }
}
