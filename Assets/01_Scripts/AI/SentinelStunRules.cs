using System;
using Fracture.Contracts;

namespace Fracture.AI
{
    /// <summary>Vencimientos de autoridad por tick; ni acumula ni sustituye manipulación/adhesión.</summary>
    public sealed class SentinelStunRules
    {
        private readonly float _duration, _immunity;
        public SentinelStunSnapshot Snapshot { get; private set; }
        public SentinelStunRules(float duration, float immunity)
        {
            if (float.IsNaN(duration) || float.IsInfinity(duration) || duration <= 0
                || float.IsNaN(immunity) || float.IsInfinity(immunity) || immunity < 0) throw new ArgumentException("Resistencia inválida.");
            _duration = duration; _immunity = immunity;
        }
        public bool TryStun(in SimulationStep step, bool neutralized)
        {
            if (neutralized || step.DeltaTime <= 0 || step.Tick < Snapshot.ImmuneUntilTick) return false;
            ulong end = checked(step.Tick + Ticks(_duration, step.DeltaTime));
            Snapshot = new SentinelStunSnapshot(end, checked(end + Ticks(_immunity, step.DeltaTime)));
            return true;
        }
        public bool BlocksNavigation(ulong tick, bool manipulated, bool adhered, bool neutralized)
            => !neutralized && !manipulated && !adhered && Snapshot.IsStunned(tick);
        public bool BlocksCapture(ulong tick, bool neutralized) => neutralized || Snapshot.IsStunned(tick);
        public void Clear() => Snapshot = default;
        private static ulong Ticks(float seconds, float delta)
        {
            if (seconds == 0) return 0;
            double ticks = (double)seconds / delta;
            return (ulong)Math.Max(1d, Math.Ceiling(ticks - Math.Max(1d, ticks) * 1e-7d));
        }
    }
}
