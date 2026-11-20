using System;

namespace Fracture.Contracts
{
    /// <summary>La sesión viva prevalece sobre la petición de menú, que se consume una sola vez.</summary>
    public static class NetworkSessionContext
    {
        public static Guid Owner { get; private set; }
        public static bool IsActive => Owner != Guid.Empty;
        public static bool TryAcquire(Guid owner)
        {
            if (owner == Guid.Empty || (IsActive && Owner != owner)) return false;
            Owner = owner;
            return true;
        }
        public static void Release(Guid owner) { if (Owner == owner) Owner = Guid.Empty; }
    }
}
