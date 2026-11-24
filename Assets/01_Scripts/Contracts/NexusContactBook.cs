using System.Collections.Generic;

namespace Fracture.Contracts
{
    /// <summary>Un encuentro abarca todos los colliders pieza/núcleo hasta la última separación.</summary>
    public sealed class NexusContactBook
    {
        private sealed class Encounter { public ulong Id, FirstTick; public int Count; }
        private readonly Dictionary<NexusPiece, Encounter> _active = new Dictionary<NexusPiece, Encounter>();
        private readonly Dictionary<(int, int), NexusPiece> _pairs = new Dictionary<(int, int), NexusPiece>();
        private ulong _sequence;
        public bool Enter(NexusPiece piece, int surface, int collider, ulong tick, out ulong encounter)
        {
            encounter = 0;
            if (!piece.IsValid) return false;
            var key = (surface, collider);
            if (_pairs.TryGetValue(key, out var old) && !old.Equals(piece)) Exit(surface, collider);
            if (!_active.TryGetValue(piece, out var state))
            { state = new Encounter { Id = checked(++_sequence), FirstTick = tick }; _active.Add(piece, state); }
            if (!_pairs.ContainsKey(key)) { _pairs.Add(key, piece); state.Count++; }
            encounter = state.Id;
            return state.FirstTick == tick;
        }
        public void Exit(int surface, int collider)
        {
            var key = (surface, collider);
            if (!_pairs.TryGetValue(key, out var piece)) return;
            _pairs.Remove(key);
            if (_active.TryGetValue(piece, out var state) && --state.Count == 0) _active.Remove(piece);
        }
        public void RemoveSurface(int surface)
        {
            var remove = new List<(int, int)>();
            foreach (var pair in _pairs) if (pair.Key.Item1 == surface) remove.Add(pair.Key);
            foreach (var pair in remove) Exit(pair.Item1, pair.Item2);
        }
        public void Clear() { _active.Clear(); _pairs.Clear(); _sequence = 0; }
    }
}
