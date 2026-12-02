using System;
using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    /// <summary>Consume resultados confirmados, incluso rechazados/remotos, para no resucitarlos después.</summary>
    public sealed class DeviceConfirmationCursor
    {
        private readonly bool _suppressInitial;
        private bool _known;
        private ulong _epoch, _version;
        public DeviceConfirmationCursor(bool suppressInitial = true) { _suppressInitial = suppressInitial; }
        public void Reset() => _known = false;
        public bool Observe(ulong epoch, ulong version, bool accepted, bool local = true, bool fresh = true)
        {
            bool changed;
            if (!_known || epoch > _epoch)
            { _known = true; _epoch = epoch; _version = version; changed = !_suppressInitial; }
            else
            {
                if (epoch < _epoch || version <= _version) return false;
                _version = version; changed = true;
            }
            return changed && version != 0 && accepted && local && fresh;
        }
    }

    /// <summary>Mismas fronteras que el cursor de audio: enlace, época, nivel y catálogo son bases silenciosas.
    /// Conserva los IDs vistos si llega una foto parcial/repetida dentro del mismo ciclo.</summary>
    public sealed class DeviceAssemblyViewCursor
    {
        private bool _observed, _assembled;
        private DeviceAssemblySnapshot _previous;
        private readonly HashSet<ulong> _seen = new HashSet<ulong>();
        public bool IsLive { get; private set; }
        public void Clear() { _observed = _assembled = IsLive = false; _previous = default; _seen.Clear(); }
        public bool Observe(DeviceAssemblySnapshot state, Action<ulong> snap)
        {
            bool live = _observed && _previous.Epoch != 0 && state.Epoch == _previous.Epoch
                && state.Level == _previous.Level && state.BlockingEnabled && _previous.BlockingEnabled
                && state.Catalog != null && _previous.Catalog != null
                && state.Catalog.Signature == _previous.Catalog.Signature;
            IsLive = live;
            if (!live) { _seen.Clear(); _assembled = state.IsAssembled; }
            for (int i = 0; i < state.Count; ++i)
                if (_seen.Add(state[i]) && live) snap?.Invoke(state[i]);
            bool assembled = live && !_assembled && state.IsAssembled;
            _assembled |= state.IsAssembled;
            _previous = state; _observed = true;
            return assembled;
        }
    }
}
