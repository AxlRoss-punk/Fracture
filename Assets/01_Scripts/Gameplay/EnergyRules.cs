using System;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    /// <summary>Recurso personal sin reloj global. Integra intervalos de tiempo, no un incremento por frame.</summary>
    public sealed class EnergyRules : IPlayerResourceSource, IEnergyActivitySource
    {
        private readonly EnergySettings _settings;
        private double _energy, _reserved, _time, _regenerationAt;
        private bool _hasTime, _active, _previouslyRegenerating;
        private float _health = 1;
        private ulong _generation, _revision;
        private WeaponKind _weapon = WeaponKind.Base;
        private AbilityKind _ability = AbilityKind.BaseShot;
        public PlayerId Player { get; }
        public float Available => (float)Math.Max(0, _energy - _reserved);
        public bool Active => _active;
        public bool IsEnergyActive => _active;
        public event Action<bool> EnergyActivityChanged;
        public ulong Generation => _generation;
        public PlayerResourceSnapshot Resources => new PlayerResourceSnapshot(Player, _generation, _revision,
            _health, (float)_energy, _weapon, _ability, _regenerationAt);
        public event Action<PlayerResourceSnapshot> ResourcesChanged;
        public EnergyRules(PlayerId player, ulong generation, EnergySettings settings, float? initial = null)
        {
            if (!player.IsValid || generation == 0 || settings.Capacity <= 0 || (initial.HasValue
                && (!float.IsFinite(initial.Value) || initial.Value < 0 || initial.Value > settings.Capacity)))
                throw new ArgumentException("Recurso personal inválido.");
            Player = player; _generation = generation; _settings = settings; _energy = initial ?? settings.Initial;
        }
        public void Observe(ulong generation, bool active, WeaponKind weapon = WeaponKind.Base, AbilityKind ability = AbilityKind.BaseShot, float health = 1)
        {
            if (generation < _generation || generation == 0 || !float.IsFinite(health) || health < 0
                || !Enum.IsDefined(typeof(WeaponKind), weapon) || !Enum.IsDefined(typeof(AbilityKind), ability)) throw new ArgumentException("Estado personal inválido.");
            if (_generation == generation && _active == active && _weapon == weapon && _ability == ability && _health == health) return;
            bool changed = _active != active;
            _generation = generation; _active = active; _weapon = weapon; _ability = ability; _health = health;
            if (!active) _previouslyRegenerating = false;
            Publish(); if (changed) EnergyActivityChanged?.Invoke(active);
        }
        public void Advance(double time, bool regenerate)
        {
            if (!double.IsFinite(time) || time < 0 || (_hasTime && time < _time)) throw new ArgumentException("Reloj energético inválido.");
            double start = _hasTime ? _time : time;
            _hasTime = true; _time = time;
            bool eligible = _previouslyRegenerating && _active && regenerate;
            _previouslyRegenerating = _active && regenerate;
            if (!eligible || _reserved > 0 || _energy >= _settings.Ceiling) return;
            double seconds = Math.Max(0, time - Math.Max(start, _regenerationAt));
            double next = Math.Min(_settings.Ceiling, _energy + seconds * _settings.Rate);
            if (next != _energy) { _energy = next; Publish(); }
        }
        internal bool Reserve(float cost)
        {
            if (!_active || !float.IsFinite(cost) || cost < 0 || _energy - _reserved + 1e-6 < cost) return false;
            _reserved += cost; return true;
        }
        internal void Finish(float cost, bool commit, double time)
        {
            _reserved = Math.Max(0, _reserved - cost);
            if (!commit || cost == 0) return;
            _energy = Math.Max(0, _energy - cost); _regenerationAt = time + _settings.Delay; Publish();
        }
        public bool Add(float amount) => Increase(amount, true);
        public bool AddReward(float amount) => Increase(amount, false);
        private bool Increase(float amount, bool requireActive)
        {
            if ((requireActive && !_active) || !float.IsFinite(amount) || amount <= 0 || _energy >= _settings.Capacity) return false;
            _energy = Math.Min(_settings.Capacity, _energy + amount); Publish(); return true;
        }
        /// <summary>B4 aplica con admisión cerrada y reservas ya invalidadas. Los vencimientos son relativos al nuevo reloj.</summary>
        public void Restore(float energy, double regenerationDelay, double now)
        {
            if (_reserved != 0 || !float.IsFinite(energy) || energy < 0 || energy > _settings.Capacity
                || !double.IsFinite(regenerationDelay) || regenerationDelay < 0 || !double.IsFinite(now) || now < 0)
                throw new ArgumentException("Restauración energética inválida.");
            _energy = energy; _time = now; _hasTime = true; _previouslyRegenerating = false; _regenerationAt = now + regenerationDelay; Publish();
        }
        private void Publish() { _revision = checked(_revision + 1); ResourcesChanged?.Invoke(Resources); }
    }
}
