using Fracture.Contracts;

namespace Fracture.UI
{
    /// <summary>Cursor de identidades confirmadas: base silenciosa, sin repetir ni retroceder.</summary>
    public sealed class AbilityVfxCursor
    {
        private readonly bool _suppressInitial;
        private bool _known;
        private ulong _epoch, _version;
        public ulong Version => _version;
        public AbilityVfxCursor(bool suppressInitial = true) { _suppressInitial = suppressInitial; }
        public void Reset() => _known = false;
        public bool Observe(ulong epoch, ulong version)
        {
            if (!_known || epoch > _epoch)
            { _known = true; _epoch = epoch; _version = version; return !_suppressInitial && version != 0; }
            if (epoch < _epoch || version <= _version) return false;
            _version = version;
            return version != 0;
        }
    }

    /// <summary>Flancos de estado autoritativo por objeto; nunca usa selección, entrada ni retícula.</summary>
    public sealed class AbilityVfxHistory
    {
        private bool _gravityKnown, _magneticKnown;
        private ulong _gravityEpoch, _magneticEpoch;
        private double _expires;
        private MagneticPolarity _polarity;
        public void Reset() { _gravityKnown = _magneticKnown = false; }

        public bool ObserveGravity(ulong epoch, double expiresAt, double now)
        {
            if (double.IsNaN(expiresAt) || double.IsInfinity(expiresAt)
                || double.IsNaN(now) || double.IsInfinity(now)) return false;
            if (!_gravityKnown || epoch > _gravityEpoch)
            { _gravityKnown = true; _gravityEpoch = epoch; _expires = expiresAt; return false; }
            if (epoch < _gravityEpoch || expiresAt <= _expires) return false;
            _expires = expiresAt; // conservar máximo incluso después de caducar o recuperar la caja
            return expiresAt > now;
        }

        public bool ObserveMagnetism(ulong epoch, MagneticPolarity polarity)
        {
            if (polarity != MagneticPolarity.None && polarity != MagneticPolarity.Positive
                && polarity != MagneticPolarity.Negative) return false;
            if (!_magneticKnown || epoch > _magneticEpoch)
            { _magneticKnown = true; _magneticEpoch = epoch; _polarity = polarity; return false; }
            if (epoch < _magneticEpoch || polarity == _polarity) return false;
            _polarity = polarity;
            // None también puede ser caída, neutralización, caducidad o reset: no inventar una acción.
            return polarity != MagneticPolarity.None;
        }
    }
}
