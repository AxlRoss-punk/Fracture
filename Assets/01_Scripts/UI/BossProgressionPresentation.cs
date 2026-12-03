using Fracture.Contracts;

namespace Fracture.UI
{
    public static class BossProgressionPresentation
    {
        public const string Locked = "BLOQUEADO — neutraliza al jefe";
        public static string LockedText(AbilityPermissionSnapshot permissions, AbilityKind kind) => permissions.Allows(kind) ? "" : Locked;
        public static string GrantMessage(AbilityPermissionMask granted)
        {
            string text = "";
            foreach (var bit in new[] { AbilityPermissionMask.Push, AbilityPermissionMask.Gravity, AbilityPermissionMask.Magnetism, AbilityPermissionMask.Wind })
            {
                if ((granted & bit) == 0) continue;
                if (text.Length > 0) text += " y ";
                text += bit == AbilityPermissionMask.Push ? "Empuje" : bit == AbilityPermissionMask.Gravity ? "Gravedad"
                    : bit == AbilityPermissionMask.Magnetism ? "Magnetismo" : "Viento";
            }
            return text.Length == 0 ? "" : text + " concedidos al equipo";
        }
    }
    /// <summary>Primera foto, otra época y fotos repetidas son silenciosas para todo observador tardío.</summary>
    public sealed class BossGrantMessageCursor
    {
        private BossProgressionSnapshot _previous;
        public string Observe(BossProgressionSnapshot snapshot)
        {
            if (snapshot.RunId == 0 || snapshot.WorldEpoch == 0 || snapshot.Permissions.Revision == 0) return "";
            if (_previous.RunId == snapshot.RunId && snapshot.WorldEpoch < _previous.WorldEpoch) return "";
            if (_previous.RunId == snapshot.RunId && snapshot.WorldEpoch == _previous.WorldEpoch
                && snapshot.Permissions.Revision <= _previous.Permissions.Revision) return "";
            bool live = _previous.RunId == snapshot.RunId && _previous.WorldEpoch == snapshot.WorldEpoch;
            var added = snapshot.Permissions.Granted & ~_previous.Permissions.Granted;
            _previous = snapshot;
            return live ? BossProgressionPresentation.GrantMessage(added) : "";
        }
        public void Clear() => _previous = default;
    }
}
