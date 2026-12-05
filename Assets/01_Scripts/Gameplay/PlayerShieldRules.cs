using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    /// <summary>Estado personal compartido. Solo la autoridad observa input y resuelve impactos.</summary>
    public sealed class PlayerShieldRules
    {
        private readonly PlayerShieldSettings _settings;
        private readonly bool _available;
        private int _charges;
        private bool _active;
        private ulong _revision = 1, _lastSample;
        public PlayerShieldSnapshot Snapshot => new PlayerShieldSnapshot(_available, _active, _charges, _settings.Charges, _revision);
        public bool BlocksActions => _active;
        public bool CanRepair => _available && _charges < _settings.Charges;
        public event Action<PlayerShieldSnapshot> Changed;
        public PlayerShieldRules(PlayerShieldSettings settings, bool available)
        {
            if (settings.Charges <= 0) throw new ArgumentException("Falta balance de escudo.");
            _settings = settings; _available = available; _charges = settings.Charges;
        }
        /// <summary>Una muestra repetida/obsoleta jamás alza el escudo, tampoco tras un hueco de entrada.
        /// Con una muestra repetida (hueco de entrada; p. ej. último input repetido en la autoridad) conserva
        /// el escudo ya alzado, como Sprint/Interact conservan su botón; soltar Q o un contexto inválido lo bajan.</summary>
        public void ObserveInput(bool held, bool valid, ulong sample)
        {
            if (!valid) { Lower(); return; }
            bool fresh = sample > _lastSample;
            if (!fresh) { if (!held) Lower(); return; }
            _lastSample = sample;
            bool next = _available && _charges > 0 && held;
            if (_active == next) return;
            _active = next; Publish();
        }
        public void Lower() { if (_active) { _active = false; Publish(); } }
        public bool TryBlock(PlayerDamageCause cause, Vector3 forward, Vector3 towardSource)
        {
            if (cause != PlayerDamageCause.Beam || !_active || _charges <= 0
                || !Finite(forward) || !Finite(towardSource) || forward.sqrMagnitude < 1e-8f || towardSource.sqrMagnitude < 1e-8f)
                return false;
            double dot = Vector3.Dot(forward.normalized, towardSource.normalized);
            if (dot + 1e-6d < Math.Cos(_settings.ArcDegrees * Math.PI / 360d)) return false;
            --_charges; if (_charges == 0) _active = false;
            Publish(); return true;
        }
        public bool RepairCapsule()
        { if (!CanRepair) return false; ++_charges; Publish(); return true; }
        public void Restore()
        { _charges = _settings.Charges; _active = false; Publish(); }
        private void Publish() { _revision = checked(_revision + 1); Changed?.Invoke(Snapshot); }
        private static bool Finite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
    }
}
