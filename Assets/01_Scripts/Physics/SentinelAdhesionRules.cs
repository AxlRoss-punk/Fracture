using System;
using Fracture.Contracts;

namespace Fracture.Physics
{
    public enum AdhesionRelease { Removed, Push, Gravity, Neutralized, Unavailable }

    /// <summary>D-045: reloj por Centinela, sin objetos Unity. El cupo pertenece a MagnetismRules.</summary>
    public sealed class SentinelAdhesionRules
    {
        private readonly float _seconds, _immunitySeconds;
        private bool _releasePending;
        public MagneticPolarity Polarity { get; private set; }
        public ulong ExpiresTick { get; private set; }
        public ulong ImmuneUntilTick { get; private set; }
        public bool IsAdhered => Polarity != MagneticPolarity.None;
        public bool IsNeutralized { get; private set; }
        public SentinelAdhesionRules(float seconds, float immunitySeconds)
        {
            if (!WindSettings.Positive(seconds) || !WindSettings.Positive(immunitySeconds))
                throw new ArgumentException("Duración de adhesión/inmunidad inválida.");
            _seconds = seconds; _immunitySeconds = immunitySeconds;
        }
        public MagneticReason CanAdhere(ulong tick)
            => IsNeutralized ? MagneticReason.Unavailable : IsAdhered ? MagneticReason.AlreadyCharged
                : _releasePending || tick < ImmuneUntilTick ? MagneticReason.AdhesionImmune : MagneticReason.Accepted;
        public void Adhere(MagneticPolarity sign, ulong tick, float delta)
        {
            if (!MagnetismRules.IsSign(sign) || CanAdhere(tick) != MagneticReason.Accepted)
                throw new InvalidOperationException("Adhesión sin validar.");
            ExpiresTick = checked(tick + WindSettings.SecondsToTicks(_seconds, delta));
            Polarity = sign;
        }
        /// <summary>Una habilidad puede llegar antes del paso magnético; la inmunidad empieza en ese paso.</summary>
        public void RequestRelease()
        {
            if (!IsAdhered) return;
            Polarity = MagneticPolarity.None; ExpiresTick = 0; _releasePending = true;
        }
        public void Release(ulong tick, float delta)
        {
            if (!IsAdhered && !_releasePending) return;
            ImmuneUntilTick = checked(tick + WindSettings.SecondsToTicks(_immunitySeconds, delta));
            Polarity = MagneticPolarity.None; ExpiresTick = 0; _releasePending = false;
        }
        public void Advance(ulong tick, float delta)
        {
            if (_releasePending) Release(tick, delta);
            else if (IsAdhered && tick >= ExpiresTick) Release(ExpiresTick, delta);
        }
        public void Neutralize() { Reset(); IsNeutralized = true; }
        public void Reset()
        { Polarity = MagneticPolarity.None; ExpiresTick = ImmuneUntilTick = 0; _releasePending = false; }
    }
}
