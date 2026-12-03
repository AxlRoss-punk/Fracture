using System;

namespace Fracture.Contracts
{
    public readonly struct AbilityDeadline
    {
        public AbilityKind Ability { get; }
        public double ReadyAt { get; }
        public AbilityDeadline(AbilityKind ability, double readyAt)
        {
            if (ability == AbilityKind.None || !Enum.IsDefined(typeof(AbilityKind), ability) || !double.IsFinite(readyAt) || readyAt < 0)
                throw new ArgumentException("Vencimiento de habilidad inválido.");
            Ability = ability; ReadyAt = readyAt;
        }
    }
    public readonly struct PlayerResourceSnapshot
    {
        public PlayerId Player { get; }
        public ulong Generation { get; }
        public ulong Revision { get; }
        public float Health { get; }
        public float Energy { get; }
        public WeaponKind Weapon { get; }
        public AbilityKind Ability { get; }
        public double RegenerationAt { get; }
        public double ProtectionUntil { get; }
        private readonly AbilityDeadline[] _deadlines;
        public AbilityDeadline[] Deadlines => _deadlines == null ? Array.Empty<AbilityDeadline>() : (AbilityDeadline[])_deadlines.Clone();
        public PlayerResourceSnapshot(PlayerId player, ulong generation, ulong revision, float health, float energy,
            WeaponKind weapon = WeaponKind.Base, AbilityKind ability = AbilityKind.None,
            double regenerationAt = 0, double protectionUntil = 0, AbilityDeadline[] deadlines = null)
        {
            if (!player.IsValid || generation == 0 || !float.IsFinite(health) || health < 0
                || !float.IsFinite(energy) || energy < 0 || !double.IsFinite(regenerationAt) || regenerationAt < 0
                || !double.IsFinite(protectionUntil) || protectionUntil < 0 || !Enum.IsDefined(typeof(WeaponKind), weapon)
                || !Enum.IsDefined(typeof(AbilityKind), ability))
                throw new ArgumentException("Recursos personales inválidos.");
            _deadlines = deadlines == null ? Array.Empty<AbilityDeadline>() : (AbilityDeadline[])deadlines.Clone();
            Array.Sort(_deadlines, (a, b) => a.Ability.CompareTo(b.Ability));
            for (int i = 0; i < _deadlines.Length; ++i)
                if (_deadlines[i].Ability == AbilityKind.None || (i > 0 && _deadlines[i - 1].Ability == _deadlines[i].Ability))
                    throw new ArgumentException("Vencimiento ausente o repetido.");
            Player = player; Generation = generation; Revision = revision; Health = health; Energy = energy;
            Weapon = weapon; Ability = ability; RegenerationAt = regenerationAt; ProtectionUntil = protectionUntil;
        }
    }
    public interface IPlayerResourceSource
    {
        PlayerResourceSnapshot Resources { get; }
        event Action<PlayerResourceSnapshot> ResourcesChanged;
    }
}
