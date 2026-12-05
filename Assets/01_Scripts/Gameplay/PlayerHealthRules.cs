using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    /// <summary>Solo salud del jugador. Sin curación pasiva, cápsulas ni daño a enemigos.</summary>
    public sealed class PlayerHealthRules
    {
        private readonly PlayerId _player;
        private readonly PlayerHealthSettings _settings;
        private readonly Dictionary<(PlayerDamageCause, ulong), double> _next = new Dictionary<(PlayerDamageCause, ulong), double>();
        private float _health;
        private ulong _revision = 1;
        private double _immuneUntil, _lastTime;
        private PlayerDamageCause _cause;
        public PlayerHealthSnapshot Snapshot => new PlayerHealthSnapshot(_player, _health, _settings.Maximum, _revision, _cause, _immuneUntil);
        public event Action<PlayerHealthSnapshot> Changed;
        public PlayerHealthRules(PlayerId player, PlayerHealthSettings settings, float? initial = null)
        {
            if (!player.IsValid || settings.Maximum <= 0) throw new ArgumentException("Jugador o balance de salud ausente.");
            if (initial.HasValue && (!float.IsFinite(initial.Value) || initial < 0 || initial > settings.Maximum))
                throw new ArgumentException("Salud inicial fuera de balance.");
            _player = player; _settings = settings; _health = initial ?? settings.Maximum;
        }
        public bool Capture(ulong source, double now, bool grace)
            => Damage(source, PlayerDamageCause.Sentinel, _settings.CaptureDamage, _settings.CaptureInterval, now, grace);
        public bool Damage(ulong source, PlayerDamageCause cause, float amount, float interval, double now, bool grace)
            => Impact(source, cause, amount, interval, now, grace, null);
        public bool Beam(ulong source, float amount, float interval, double now, bool grace,
            PlayerShieldRules shield, Vector3 forward, Vector3 towardSource)
            => Impact(source, PlayerDamageCause.Beam, amount, interval, now, grace,
                shield == null ? (Func<bool>)null : () => shield.TryBlock(PlayerDamageCause.Beam, forward, towardSource));
        private bool Impact(ulong source, PlayerDamageCause cause, float amount, float interval, double now, bool grace, Func<bool> block)
        {
            if (source == 0 || cause == PlayerDamageCause.None || !Enum.IsDefined(typeof(PlayerDamageCause), cause)
                || !float.IsFinite(amount) || amount <= 0 || !float.IsFinite(interval) || interval <= 0
                || !double.IsFinite(now) || now < _lastTime || _health <= 0) return false;
            _lastTime = now;
            bool lethal = cause == PlayerDamageCause.Void;
            // El rayo usa ticks float (50 × .02f puede quedar unas nanosegundas por debajo de 1 s).
            // La captura conserva exactamente su admisión anterior y su intervalo de 25 / 1,25 s.
            double admittedTime = cause == PlayerDamageCause.Beam ? now + 0.000001d : now;
            if (!lethal && (grace || admittedTime < _immuneUntil)) return false;
            // La captura tiene un intervalo por jugador, incluso si alternan varios Centinelas.
            var key = (cause, cause == PlayerDamageCause.Sentinel ? 1UL : source);
            if (_next.TryGetValue(key, out double next) && now + 0.000001d < next) return false;
            _next[key] = now + interval;
            // Todas las admisiones preceden al gasto de una carga. El bloqueo consume el impacto completo.
            _immuneUntil = now + _settings.Invulnerability;
            bool blocked = !lethal && (block?.Invoke() ?? false);
            _health = lethal ? 0 : blocked ? _health : Math.Max(0, _health - amount);
            _cause = cause; ++_revision;
            Changed?.Invoke(Snapshot); return true;
        }
        public void Restore(bool individual, double now)
        {
            if (!double.IsFinite(now) || now < 0) throw new ArgumentException("Reloj de salud inválido.");
            _health = individual ? _settings.IndividualHealth : _settings.Maximum;
            _next.Clear(); _cause = PlayerDamageCause.None; _lastTime = now;
            _immuneUntil = now + _settings.GraceSeconds; ++_revision; Changed?.Invoke(Snapshot);
        }
    }
}
