using System;

namespace Fracture.Contracts
{
    public readonly struct PlayerShieldSettings
    {
        public readonly int Charges;
        public readonly float ArcDegrees;
        public PlayerShieldSettings(int charges, float arcDegrees)
        {
            if (charges <= 0 || !float.IsFinite(arcDegrees) || arcDegrees <= 0 || arcDegrees > 180)
                throw new ArgumentException("Balance de escudo inválido.");
            Charges = charges; ArcDegrees = arcDegrees;
        }
    }

    /// <summary>Estado transitorio; no forma parte del guardado ni de sus firmas.</summary>
    public readonly struct PlayerShieldSnapshot
    {
        public readonly bool Available, Active;
        public readonly int Charges, Maximum;
        public readonly ulong Revision;
        public PlayerShieldSnapshot(bool available, bool active, int charges, int maximum, ulong revision)
        { Available = available; Active = active; Charges = charges; Maximum = maximum; Revision = revision; }
    }
}
