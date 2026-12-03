using System;
using System.Collections.Generic;
using System.Linq;
using Fracture.Contracts;
using Fracture.Missions;

namespace Fracture.Tests.EditMode
{
    internal static class CampaignSaveTestData
    {
        public static readonly Guid RunGuid = new Guid("58805800-0000-0000-0000-000000000007");
        public static readonly ulong RunId = CampaignActionContext.RunKey(RunGuid);
        public static readonly CampaignMechanismState Captured = new CampaignMechanismState(80, 81, 82, -1, 83);
        public static CampaignSaveContent Content()
        {
            var profiles = new List<CampaignSafeRestoreProfile>();
            foreach (LevelId level in new[] { LevelId.N1, LevelId.N2, LevelId.N3 })
                for (int i = 0; i < 2; ++i)
                {
                    ulong station = (ulong)((int)level * 10 + i);
                    profiles.Add(new CampaignSafeRestoreProfile("safe-" + station, level + "_S" + i, station, level,
                        new ulong[] { station * 10 + 1, station * 10 + 2, station * 10 + 3 },
                        new[] { new CampaignSavedObjectiveRule(70),
                            new CampaignSavedObjectiveRule(71, new ulong[] { 70 }, mechanisms: new[] { Captured }),
                            new CampaignSavedObjectiveRule(72, excludes: new ulong[] { 71 }) },
                        new ulong[] { 90, 91 }, new ulong[] { 100, 101 }, new ulong[] { 110, 111 }, new ulong[] { 120, 121 },
                        isLevelStart: i == 0));
                }
            var parts = new List<CampaignSavedPartDefinition>();
            for (int weapon = 1; weapon <= 3; ++weapon)
                for (int part = 1; part <= 3; ++part)
                {
                    ulong id = (ulong)(weapon * 1000 + part);
                    parts.Add(new CampaignSavedPartDefinition(id, (InstalledWeapons)(1 << (weapon - 1)), new[] { id * 10, id * 10 + 1 }));
                }
            return new CampaignSaveContent("campaign", "D058.1", 99, 3, 100, 100, profiles.ToArray(), parts.ToArray(),
                new[] { new CampaignSavedBossDefinition(501, LevelId.N1, AbilityPermissionMask.Push | AbilityPermissionMask.Gravity),
                    new CampaignSavedBossDefinition(502, LevelId.N2, AbilityPermissionMask.Magnetism),
                    new CampaignSavedBossDefinition(503, LevelId.N3, AbilityPermissionMask.Wind) });
        }
        public static WeaponInventorySnapshot Inventory(InstalledWeapons weapons = InstalledWeapons.None,
            bool grenade = false, WeaponPartSnapshot[] parts = null)
        {
            parts = parts ?? Content().Parts.Select(p => new WeaponPartSnapshot(p.Id, 1,
                (weapons & p.Weapon) == 0 ? WeaponPartState.Available : WeaponPartState.Installed, p.Locations[0])).ToArray();
            return new WeaponInventorySnapshot(5, weapons, parts, grenade,
                grenade ? AbilityKind.Gravity : AbilityKind.None, grenade ? 3UL : 0);
        }
        public static CampaignSaveDocument Document(ulong revision = 1, ulong stationRevision = 1,
            int lives = 3, ulong epoch = 1, ulong station = 21, LevelId level = LevelId.N2,
            ulong[] objectives = null, CampaignMechanismState[] mechanisms = null, bool rich = false,
            WeaponInventorySnapshot inventory = null, CampaignPartRecovery[] recoveries = null,
            AbilityPermissionMask? permission = null, ulong[] bosses = null, bool imported = false,
            string profile = null, bool completed = false, ulong[] enemies = null, LevelId importedLevel = LevelId.None,
            float hostEnergy = 65, ulong signature = 99, string contentVersion = "D058.1")
        {
            inventory = inventory ?? Inventory(rich ? InstalledWeapons.KineticGravity : InstalledWeapons.None);
            var snapshot = new CampaignStationSnapshot("station-save", "campaign", contentVersion, signature, RunId, stationRevision,
                level, station, profile ?? "safe-" + station, RunGuid,
                new AbilityPermissionSnapshot(permission ?? (rich ? AbilityPermissionMask.Push | AbilityPermissionMask.Gravity : AbilityPermissionMask.None), 4),
                inventory, new[] { new CampaignRoleEnergy(CampaignPlayerRole.Companion, 42), new CampaignRoleEnergy(CampaignPlayerRole.Host, hostEnergy) },
                defeatedBosses: bosses ?? (rich ? new ulong[] { 501 } : null),
                objectives: objectives ?? (rich ? new ulong[] { 71, 70 } : null),
                mechanisms: mechanisms ?? (rich ? new[] { Captured } : null),
                neutralizedEnemies: enemies ?? (rich ? new ulong[] { 91, 90 } : null),
                brokenProps: rich ? new ulong[] { 101 } : null, consumedCapsules: rich ? new ulong[] { 110 } : null,
                consumedRewards: rich ? new ulong[] { 120 } : null,
                partRecoveries: recoveries ?? Content().Parts.Select(p => new CampaignPartRecovery(p.Id, 0, 0)).ToArray(),
                importedFromV1: imported, campaignCompleted: completed, importedLevel: importedLevel);
            return new CampaignSaveDocument(revision, snapshot, new CampaignRunSnapshot(RunId, epoch, revision, lives,
                lives == 0 ? CampaignRecoveryPhase.GameOver : CampaignRecoveryPhase.Playing, snapshot.SaveId));
        }
        public static CampaignActionContext Context(ulong epoch = 1, ulong sequence = 1, ulong player = 1,
            ulong generation = 1, bool stationTarget = false)
            => new CampaignActionContext(RunId, epoch, new CommandId(new PlayerId(player), sequence, generation),
                stationTarget ? new EntityId(900) : default, stationTarget ? 1UL : 0);
    }
}
