using System;

namespace Fracture.Contracts
{
    /// <summary>Copia inmutable del balance. Las identidades del mundo pertenecen al catálogo del nivel.</summary>
    public readonly struct EnergySettings
    {
        public readonly float Capacity, Initial, Push, Gravity, Magnetism, Wind, Capsule, Neutralization;
        public readonly double Delay, Rate, Ceiling;
        public readonly float BreakImpulse;
        public EnergySettings(float capacity, float initial, float push, float gravity, float magnetism, float wind,
            float capsule, float neutralization, double delay, double rate, double ceiling, float breakImpulse)
        {
            if (!Positive(capacity) || !Finite(initial) || initial < 0 || initial > capacity
                || !Positive(push) || !Positive(gravity) || !Positive(magnetism) || !Positive(wind)
                || !Positive(capsule) || !Positive(neutralization) || !double.IsFinite(delay) || delay < 0
                || !double.IsFinite(rate) || rate <= 0 || !double.IsFinite(ceiling) || ceiling <= 0 || ceiling > capacity
                || ceiling < Math.Max(push + gravity, magnetism + wind) || !Positive(breakImpulse))
                throw new ArgumentException("Balance de energía inválido o sin presupuesto para las combinaciones obligatorias.");
            Capacity = capacity; Initial = initial; Push = push; Gravity = gravity; Magnetism = magnetism; Wind = wind;
            Capsule = capsule; Neutralization = neutralization; Delay = delay; Rate = rate; Ceiling = ceiling; BreakImpulse = breakImpulse;
        }
        public bool TryCost(AbilityKind ability, out float cost)
        {
            cost = ability == AbilityKind.Push ? Push : ability == AbilityKind.Gravity ? Gravity
                : ability == AbilityKind.Magnetism ? Magnetism : ability == AbilityKind.Wind ? Wind : 0;
            return Capacity > 0 && (cost > 0 || ability == AbilityKind.BaseShot);
        }
        private static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
        private static bool Positive(float v) => Finite(v) && v > 0;
    }
    /// <summary>B3 resuelve exclusivamente la selección confirmada del actor; se captura el importe al reservar.</summary>
    public interface IAbilityCostResolver
    {
        bool TryCost(in CampaignActionContext context, AbilityKind ability, float baseCost, out float cost);
    }
    /// <summary>Suspender energía durante carga/victoria no altera la salud de la foto personal.</summary>
    public interface IEnergyActivitySource
    {
        bool IsEnergyActive { get; }
        event Action<bool> EnergyActivityChanged;
    }
    public enum EnergyObjectKind : byte { Capsule, Breakable }
    public readonly struct EnergyObjectDefinition
    {
        public readonly EntityId Id, ReleasedBy;
        public readonly EnergyObjectKind Kind;
        public EnergyObjectDefinition(EntityId id, EnergyObjectKind kind, EntityId releasedBy = default)
        { Id = id; Kind = kind; ReleasedBy = releasedBy; }
    }
    public readonly struct EnergyWorldSnapshot
    {
        public readonly ulong Revision, Broken, Collected;
        public EnergyWorldSnapshot(ulong revision, ulong broken, ulong collected)
        { Revision = revision; Broken = broken; Collected = collected; }
    }
    public interface IBreakableShotTarget
    {
        bool TryBaseShot(in CampaignActionContext context);
    }
}
