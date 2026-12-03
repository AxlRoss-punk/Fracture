using System;
using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.Missions
{
    public static class CampaignSaveProjection
    {
        public static CampaignSaveDocument Capture(CampaignSaveSession session, CampaignSafeRestoreProfile profile,
            AbilityPermissionSnapshot permissions, byte bossMask, WeaponInventorySnapshot inventory,
            CampaignRoleEnergy[] roles, ulong[] objectives, CampaignMechanismState[] mechanisms,
            ulong[] neutralized, EnergyObjectDefinition[] energyCatalog, EnergyWorldSnapshot energyWorld,
            EntityId[] rewarded, CampaignPartRecovery[] recoveries, bool completed)
        {
            var content = session.Rules.Content;
            var broken = new List<ulong>(); var capsules = new List<ulong>(); var bosses = new List<ulong>();
            foreach (var boss in content.Bosses) if ((bossMask & boss.Id) != 0) bosses.Add(boss.Id);
            var sorted = (EnergyObjectDefinition[])energyCatalog.Clone(); Array.Sort(sorted, (a, b) => a.Id.Value.CompareTo(b.Id.Value));
            for (int i = 0; i < sorted.Length; ++i)
            {
                if ((energyWorld.Broken & (1UL << i)) != 0) broken.Add(sorted[i].Id.Value);
                if ((energyWorld.Collected & (1UL << i)) != 0) capsules.Add(sorted[i].Id.Value);
            }
            if (recoveries == null) recoveries = Array.ConvertAll(inventory.Parts, p => new CampaignPartRecovery(p.Id, 0, 0));
            string id = Guid.NewGuid().ToString("N"); ulong revision = session.NextStorageRevision;
            var previous = session.Latest?.Station;
            var station = new CampaignStationSnapshot(id, content.CampaignId, content.ContentVersion, content.ProfileSignature,
                session.Run.RunId, revision, profile.Level, profile.StationId, profile.Id, session.LaunchRunId, permissions,
                inventory, roles, bosses.ToArray(), objectives, mechanisms, neutralized, broken.ToArray(), capsules.ToArray(),
                Array.ConvertAll(rewarded, r => r.Value), recoveries, previous?.ImportedFromV1 ?? false, completed,
                previous?.ImportedLevel ?? LevelId.None);
            return new CampaignSaveDocument(revision, station, new CampaignRunSnapshot(session.Run.RunId,
                session.Run.WorldEpoch, session.Run.Revision, session.Run.Lives, session.Run.Recovery, id), session.EntryFor(profile.Level));
        }
        public static EnergyWorldSnapshot EnergyWorld(CampaignStationSnapshot station, EnergyObjectDefinition[] catalog)
        {
            ulong broken = 0, collected = 0;
            var rows = (EnergyObjectDefinition[])catalog.Clone(); Array.Sort(rows, (a, b) => a.Id.Value.CompareTo(b.Id.Value));
            foreach (ulong id in station.BrokenProps)
                if (!Array.Exists(rows, r => r.Id.Value == id && r.Kind == EnergyObjectKind.Breakable))
                    throw new ArgumentException("Frágil ausente del catálogo B2.");
            foreach (ulong id in station.ConsumedCapsules)
                if (!Array.Exists(rows, r => r.Id.Value == id && r.Kind == EnergyObjectKind.Capsule
                    && (!r.ReleasedBy.IsValid || Array.IndexOf(station.BrokenProps, r.ReleasedBy.Value) >= 0)))
                    throw new ArgumentException("Cápsula incompatible con el catálogo B2.");
            for (int i = 0; i < rows.Length; ++i)
            {
                if (Array.IndexOf(station.BrokenProps, rows[i].Id.Value) >= 0) broken |= 1UL << i;
                if (Array.IndexOf(station.ConsumedCapsules, rows[i].Id.Value) >= 0) collected |= 1UL << i;
            }
            return new EnergyWorldSnapshot(1, broken, collected);
        }
        public static byte BossMask(CampaignStationSnapshot station, CampaignSaveContent content)
        {
            byte mask = 0;
            foreach (var b in content.Bosses)
                if (Array.IndexOf(station.DefeatedBosses, b.Id) >= 0
                    || (station.ImportedFromV1 && b.Level < station.ImportedLevel)) mask |= checked((byte)b.Id);
            return mask;
        }
    }
}
