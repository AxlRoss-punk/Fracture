using System;
using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.Physics
{
    /// <summary>El pulsador solo libera o rearma; la neutralización pertenece a la colisión real.</summary>
    public sealed class EnvironmentalTrapRules
    {
        private readonly ulong _run, _epoch;
        private readonly EntityId _id;
        private readonly HashSet<PlayerId> _held = new HashSet<PlayerId>();
        public bool Armed { get; private set; } = true;
        public ulong Generation { get; private set; } = 1;
        public EnvironmentalTrapRules(ulong run, ulong epoch, EntityId id)
        { if (run == 0 || epoch == 0 || !id.IsValid) throw new ArgumentException("Trampa sin identidad."); _run = run; _epoch = epoch; _id = id; }
        public InteractionReason TryActivate(in ValidatedInteraction input, bool admission, bool poseFree)
        {
            if (!admission || !input.Held || !input.Context.Matches(_run, _epoch, input.Player, input.Generation, _id, Generation))
                return InteractionReason.Obsolete;
            if (_held.Contains(input.Player)) return InteractionReason.Interrupted;
            _held.Add(input.Player);
            if (!Armed && !poseFree) return InteractionReason.Blocked;
            Armed = !Armed; Generation = checked(Generation + 1); return InteractionReason.Activated;
        }
        public void Release(PlayerId player) => _held.Remove(player);
    }
}
