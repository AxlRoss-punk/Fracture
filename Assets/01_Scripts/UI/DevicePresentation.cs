using Fracture.Contracts;

namespace Fracture.UI
{
    public static class DevicePresentation
    {
        public static string LockedText(DeviceAssemblySnapshot state, AbilityKind kind)
        {
            if (state.Allows(kind)) return string.Empty;
            if (state.Catalog != null)
                for (int i = 0; i < state.Catalog.Count; ++i)
                {
                    var piece = state.Catalog[i];
                    if (!piece.Grants(kind)) continue;
                    if (piece.Required)
                        for (int j = 0; j < state.Catalog.Count; ++j)
                        {
                            var requirement = state.Catalog[j];
                            if (requirement.Level == piece.Level && requirement.Required && !state.HasPiece(requirement.Id))
                                return string.IsNullOrWhiteSpace(requirement.LockedText) ? "BLOQUEADO — recoge " + requirement.Name : requirement.LockedText;
                        }
                    return string.IsNullOrWhiteSpace(piece.LockedText) ? "BLOQUEADO — recoge " + piece.Name : piece.LockedText;
                }
            return "BLOQUEADO — dispositivo pendiente";
        }
        public static string NextStep(DeviceAssemblySnapshot state)
        {
            var piece = state.FirstMissingRequired();
            return piece == null ? string.Empty : !string.IsNullOrWhiteSpace(piece.NextStepText)
                ? piece.NextStepText : "Recoge " + piece.Name + " (E)";
        }
    }

    /// <summary>Solo avisa cambios vivos de la misma época. Enlace, entrada tardía y reinicio son una base.</summary>
    public sealed class DeviceMessageCursor
    {
        private bool _observed;
        private DeviceAssemblySnapshot _previous;
        public void Clear() { _observed = false; _previous = default; }
        public string Observe(DeviceAssemblySnapshot state)
        {
            string message = string.Empty;
            if (_observed && _previous.Epoch != 0 && state.Epoch == _previous.Epoch && state.BlockingEnabled && state.Catalog != null)
                for (int i = 0; i < state.Count; ++i)
                {
                    ulong id = state[i];
                    if (_previous.HasPiece(id)) continue;
                    var piece = state.Catalog.Find(id);
                    if (piece == null) continue;
                    string next = state.IsGranted(piece) ? piece.GrantMessage : piece.PickupMessage;
                    if (!string.IsNullOrWhiteSpace(next)) message = next;
                }
            _previous = state; _observed = true;
            return message;
        }
    }
}
