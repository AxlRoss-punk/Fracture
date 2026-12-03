using System;
using Fracture.Contracts;

namespace Fracture.Missions
{
    public sealed class BossProgressionReplica : IBossProgressionSource
    {
        private readonly BossUnlockEntry[] _catalog;
        public BossProgressionSnapshot Progression { get; private set; }
        public AbilityPermissionSnapshot Permissions => Progression.Permissions;
        public event Action<AbilityPermissionSnapshot> PermissionsChanged;
        public event Action<BossProgressionSnapshot> ProgressionChanged;
        public BossProgressionReplica(BossUnlockEntry[] catalog) { _catalog = (BossUnlockEntry[])catalog.Clone(); }
        public bool Apply(ulong run, ulong epoch, byte mask, AbilityPermissionMask permissions, ulong revision, EntityId origin)
        {
            if (run == 0 || epoch == 0 || revision == 0 || (mask & ~7) != 0) return false;
            var expected = new BossUnlockRules(_catalog, run, epoch, mask);
            if (expected.Permissions.Granted != permissions) return false;
            var old = Progression;
            if (old.RunId != 0 && (old.RunId != run || epoch < old.WorldEpoch || (epoch == old.WorldEpoch
                && (revision < old.Permissions.Revision || (mask & old.DefeatedMask) != old.DefeatedMask)))) return false;
            if (old.RunId == run && old.WorldEpoch == epoch && old.Permissions.Revision == revision)
                return old.DefeatedMask == mask && old.Permissions.Origin == origin;
            Progression = new BossProgressionSnapshot(run, epoch, mask, new AbilityPermissionSnapshot(permissions, revision, origin));
            PermissionsChanged?.Invoke(Permissions); ProgressionChanged?.Invoke(Progression); return true;
        }
    }
}
