namespace Fracture.Contracts
{
    public interface IMagneticStateSource
    {
        MagneticPolarity Polarity { get; }
        bool IsAttached { get; }
        event System.Action<MagneticPolarity, bool> StateChanged;
    }

    public enum MagneticPolarity : sbyte { None = 0, Positive = 1, Negative = -1 }
    public enum MagneticAction { Charge, Remove, Reset }
    public enum MagneticReason
    {
        Invalid, Accepted, Unavailable, NoTarget, Blocked, OutOfRange, NotMetal,
        ChargeLimit, AlreadyCharged, NotCharged, Duplicate, ResetInProgress, AdhesionImmune, CaptureRequiresWind, InsufficientResource
    }

    /// <summary>Estado común del equipo. Cero vencimiento significa carga persistente.</summary>
    public readonly struct MagnetismState
    {
        public readonly int Positive, Negative, Capacity, LatchedBody;
        public readonly bool RecoveryPending, GateClosePending, AccessEnabled, CaptureNeedsWind;
        public bool MechanismActive => LatchedBody != 0 || AccessEnabled;
        public MagnetismState(int positive, int negative, int capacity, int latchedBody,
            bool recoveryPending = false, bool gateClosePending = false, bool accessEnabled = false, bool captureNeedsWind = false)
        {
            Positive = positive; Negative = negative; Capacity = capacity; LatchedBody = latchedBody;
            RecoveryPending = recoveryPending; GateClosePending = gateClosePending;
            AccessEnabled = accessEnabled;
            CaptureNeedsWind = captureNeedsWind;
        }
    }
}
