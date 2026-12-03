using System;

namespace Fracture.Contracts
{
    public readonly struct BossProgressionSnapshot
    {
        public ulong RunId { get; }
        public ulong WorldEpoch { get; }
        public byte DefeatedMask { get; }
        public AbilityPermissionSnapshot Permissions { get; }
        public BossProgressionSnapshot(ulong run, ulong epoch, byte mask, AbilityPermissionSnapshot permissions)
        { RunId = run; WorldEpoch = epoch; DefeatedMask = mask; Permissions = permissions; }
    }
    public interface IBossProgressionSource : IAbilityPermissionSource
    {
        BossProgressionSnapshot Progression { get; }
        event Action<BossProgressionSnapshot> ProgressionChanged;
    }
}
