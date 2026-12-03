using System;
using System.Collections.Generic;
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
                    if (piece.Required && !piece.GrantOnPickup)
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
            {
                for (int i = 0; i < state.Count; ++i)
                {
                    ulong id = state[i];
                    if (_previous.HasPiece(id)) continue;
                    var piece = state.Catalog.Find(id);
                    if (piece == null) continue;
                    string next = state.IsGranted(piece) ? piece.GrantMessage : piece.PickupMessage;
                    if (!string.IsNullOrWhiteSpace(next)) message = next;
                }
                // B puede haberse recogido antes que A, o ambas llegar en la misma foto de Fusion.
                // Al completar el conjunto prima el aviso de la concesión diferida sobre el de A.
                if (!_previous.IsAssembled && state.IsAssembled)
                    for (int i = 0; i < state.Catalog.Count; ++i)
                    {
                        var piece = state.Catalog[i];
                        if (piece.Level == state.Level && piece.Required && !piece.GrantOnPickup
                            && state.IsGranted(piece) && !string.IsNullOrWhiteSpace(piece.GrantMessage))
                        { message = piece.GrantMessage; break; }
                    }
            }
            _previous = state; _observed = true;
            return message;
        }
    }

    /// <summary>
    /// Eventos locales derivados exclusivamente de fotos confirmadas. La primera foto, una nueva época
    /// o un cambio de catálogo/nivel son una base silenciosa. Conserva los IDs vistos ante fotos repetidas.
    /// </summary>
    public sealed class DeviceAudioCursor
    {
        private bool _observed, _assembled;
        private DeviceAssemblySnapshot _previous;
        private readonly HashSet<ulong> _collected = new HashSet<ulong>();
        private readonly HashSet<ulong> _installed = new HashSet<ulong>();

        public void Clear()
        { _observed = false; _previous = default; _collected.Clear(); _installed.Clear(); _assembled = false; }

        public void Observe(DeviceAssemblySnapshot state, Action<DeviceFeedbackKind> emit)
        {
            bool live = _observed && _previous.Epoch != 0 && state.Epoch == _previous.Epoch
                && state.Level == _previous.Level && state.BlockingEnabled && _previous.BlockingEnabled
                && state.Catalog != null && _previous.Catalog != null
                && state.Catalog.Signature == _previous.Catalog.Signature;
            if (!live) { _collected.Clear(); _installed.Clear(); _assembled = state.IsAssembled; }
            _previous = state; _observed = true;
            for (int i = 0; i < state.Count; ++i)
                if (_collected.Add(state[i]) && live) emit(DeviceFeedbackKind.PieceCollected);
            if (live && !_assembled && state.IsAssembled) emit(DeviceFeedbackKind.Assembled);
            _assembled |= state.IsAssembled;
            if (state.Catalog == null) return;
            for (int i = 0; i < state.Catalog.Count; ++i)
            {
                var piece = state.Catalog[i];
                // Cada pieza que concede una habilidad se instala una vez al entrar en vigor su concesión.
                // GrantOnPickup permite instalar A antes de completar el ensamblaje de N1.
                if (piece.Abilities.Length > 0 && state.IsGranted(piece) && _installed.Add(piece.Id) && live)
                    emit(DeviceFeedbackKind.AbilityInstalled);
            }
        }
    }
}
