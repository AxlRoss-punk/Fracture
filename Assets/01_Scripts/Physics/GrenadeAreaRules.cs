using System;
using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.Physics
{
    public readonly struct GrenadeCandidate
    {
        public readonly ulong Id;
        public readonly float DistanceSquared, Mass;
        public readonly bool Actor, Metal, Wind, Eligible;
        public GrenadeCandidate(ulong id, float distanceSquared, float mass, bool actor = false,
            bool metal = false, bool wind = false, bool eligible = true)
        { Id = id; DistanceSquared = distanceSquared; Mass = mass; Actor = actor; Metal = metal; Wind = wind; Eligible = eligible; }
    }
    public static class GrenadeAreaRules
    {
        public static ulong[] Select(IList<GrenadeCandidate> candidates, AbilityKind ability, GrenadeSettings settings)
        {
            var ordered = new List<GrenadeCandidate>(); var ids = new HashSet<ulong>();
            foreach (var c in candidates)
            {
                if (c.Id == 0 || !ids.Add(c.Id) || c.Actor || !c.Eligible || !float.IsFinite(c.Mass) || c.Mass <= 0
                    || !float.IsFinite(c.DistanceSquared) || c.DistanceSquared < 0 || c.DistanceSquared > settings.Radius * settings.Radius) continue;
                if (ability == AbilityKind.Push && c.Mass > settings.PushMass || ability == AbilityKind.Gravity && c.Mass > settings.GravityMass
                    || ability == AbilityKind.Magnetism && !c.Metal || ability == AbilityKind.Wind && !c.Wind) continue;
                if (ability < AbilityKind.Push || ability > AbilityKind.Wind) continue;
                ordered.Add(c);
            }
            ordered.Sort((a,b) => { int order = a.DistanceSquared.CompareTo(b.DistanceSquared); return order != 0 ? order : a.Id.CompareTo(b.Id); });
            int count = ability == AbilityKind.Wind ? Math.Min(1, ordered.Count)
                : ability == AbilityKind.Magnetism ? ordered.Count : Math.Min(settings.BodyLimit, ordered.Count);
            var result = new ulong[count]; for (int i = 0; i < count; ++i) result[i] = ordered[i].Id; return result;
        }
    }
}
