using System;
using Fracture.Contracts;

namespace Fracture.Missions
{
    public readonly struct BossUnlockEntry
    {
        public LevelId Level { get; }
        public EntityId Actor { get; }
        public byte Bit { get; }
        public AbilityPermissionMask Grants { get; }
        public BossUnlockEntry(LevelId level, EntityId actor, byte bit, AbilityPermissionMask grants)
        { Level = level; Actor = actor; Bit = bit; Grants = grants; }
    }
    /// <summary>Permisos del equipo; solo consume evidencia ambiental, nunca desapariciones ni disparos.</summary>
    public sealed class BossUnlockRules : IBossProgressionSource
    {
        private readonly BossUnlockEntry[] _catalog;
        public BossProgressionSnapshot Progression { get; private set; }
        public AbilityPermissionSnapshot Permissions => Progression.Permissions;
        public event Action<AbilityPermissionSnapshot> PermissionsChanged;
        public event Action<BossProgressionSnapshot> ProgressionChanged;
        public BossUnlockRules(BossUnlockEntry[] catalog, ulong run, ulong epoch, byte defeated = 0)
        {
            if (catalog == null || catalog.Length != 3 || run == 0 || epoch == 0) throw new ArgumentException("Catálogo de jefes incompleto.");
            _catalog = (BossUnlockEntry[])catalog.Clone();
            byte bits = 0;
            foreach (var row in _catalog)
            {
                byte expectedBit = row.Level == LevelId.N1 ? (byte)1 : row.Level == LevelId.N2 ? (byte)2 : row.Level == LevelId.N3 ? (byte)4 : (byte)0;
                var expectedGrant = row.Level == LevelId.N1 ? AbilityPermissionMask.Push | AbilityPermissionMask.Gravity
                    : row.Level == LevelId.N2 ? AbilityPermissionMask.Magnetism : AbilityPermissionMask.Wind;
                if (!row.Actor.IsValid || row.Bit != expectedBit || expectedBit == 0 || (bits & row.Bit) != 0 || row.Grants != expectedGrant)
                    throw new ArgumentException("Identidad, nivel o concesión de jefe inválidos.");
                bits |= row.Bit;
            }
            Set(run, epoch, defeated, 1, default);
        }
        private void Set(ulong run, ulong epoch, byte mask, ulong revision, EntityId origin)
        {
            if ((mask & ~7) != 0) throw new ArgumentException("Máscara de jefes desconocida.");
            AbilityPermissionMask grants = 0;
            foreach (var row in _catalog) if ((mask & row.Bit) != 0) grants |= row.Grants;
            Progression = new BossProgressionSnapshot(run, epoch, mask, new AbilityPermissionSnapshot(grants, revision, origin));
        }
        public bool AcceptNeutralization(LevelId level, in SentinelNeutralized evidence, ulong run, ulong epoch)
        {
            if (run != Progression.RunId || epoch != Progression.WorldEpoch
                || (evidence.Cause != NeutralizationCause.Impact && evidence.Cause != NeutralizationCause.Fall)
                || (evidence.Cause == NeutralizationCause.Impact && !evidence.Impactor.IsValid)) return false;
            foreach (var row in _catalog)
            {
                if (row.Level != level || row.Actor != evidence.Sentinel || (Progression.DefeatedMask & row.Bit) != 0) continue;
                Set(run, epoch, (byte)(Progression.DefeatedMask | row.Bit), checked(Permissions.Revision + 1), row.Actor);
                Publish(); return true;
            }
            return false;
        }
        /// <summary>B4/conductor: restaurar una foto autoritativa en una época nueva, sin fabricar recompensas.</summary>
        public void Restore(ulong epoch, byte defeated)
        {
            if (epoch <= Progression.WorldEpoch) throw new ArgumentException("Restauración de progresión obsoleta.");
            Set(Progression.RunId, epoch, defeated, checked(Permissions.Revision + 1), default); Publish();
        }
        private void Publish() { PermissionsChanged?.Invoke(Permissions); ProgressionChanged?.Invoke(Progression); }
    }
}
