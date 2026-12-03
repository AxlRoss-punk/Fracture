using System;
using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.Missions
{
    /// <summary>Valida captura/restauración sin E/S. No convierte corrupción en partida nueva.</summary>
    public sealed class CampaignSaveRules
    {
        public CampaignSaveContent Content { get; }
        public CampaignSaveRules(CampaignSaveContent content)
        { Content = content ?? throw new ArgumentNullException(nameof(content)); }

        public bool Validate(CampaignSaveDocument document, out string diagnostic)
        {
            diagnostic = "Guardado incompatible con el contenido.";
            if (document == null) return false;
            var s = document.Station; var run = document.Run;
            if (document.LevelEntry != null)
            {
                var entry = document.LevelEntry;
                if (Content.FindStart(entry.Level)?.StationId != entry.StationId
                    || !Validate(new CampaignSaveDocument(document.Revision, entry, new CampaignRunSnapshot(run.RunId,
                        run.WorldEpoch, run.Revision, run.Lives, run.Recovery, entry.SaveId)), out diagnostic)) return false;
            }
            if (s.CampaignId != Content.CampaignId || s.ContentVersion != Content.ContentVersion
                || s.ProfileSignature != Content.ProfileSignature || run.Lives > Content.MaxLives) return false;
            var profile = Content.FindStation(s.StationId);
            diagnostic = "Estación o perfil de restauración desconocidos.";
            if (profile == null || profile.Level != s.Level || profile.Id != s.RestoreProfileId) return false;
            diagnostic = "Progreso incompatible con el perfil de estación.";
            if (s.CampaignCompleted && !profile.AllowsCompletion) return false;
            foreach (var role in s.Roles) if (role.Energy > Content.MaxEnergy) return false;
            AbilityPermissionMask granted = s.ImportedFromV1 ? InheritedPermissions(s.ImportedLevel) : AbilityPermissionMask.None;
            foreach (ulong bossId in s.DefeatedBosses)
            {
                bool found = false;
                foreach (var boss in Content.Bosses)
                    if (boss.Id == bossId && boss.Level <= s.Level) { granted |= boss.Grants; found = true; break; }
                if (!found) return false;
            }
            if (granted != s.Permissions.Granted) return false;
            if (!Subset(s.NeutralizedEnemies, profile.EnemyIds) || !Subset(s.BrokenProps, profile.BreakableIds)
                || !Subset(s.ConsumedCapsules, profile.CapsuleIds) || !Subset(s.ConsumedRewards, profile.RewardIds)) return false;
            var objectives = new HashSet<ulong>(s.Objectives);
            var known = new HashSet<ulong>(); var requiredMechanisms = new HashSet<ulong>();
            foreach (var objective in profile.Objectives)
            {
                known.Add(objective.Id);
                if (!objectives.Contains(objective.Id)) continue;
                foreach (ulong required in objective.Requires) if (!objectives.Contains(required)) return false;
                foreach (ulong excluded in objective.Excludes) if (objectives.Contains(excluded)) return false;
                foreach (var m in objective.Mechanisms)
                {
                    bool matched = false;
                    foreach (var actual in s.Mechanisms) if (objective.Accepts(m, actual)) matched = true;
                    if (!matched) return false;
                    requiredMechanisms.Add(m.Id);
                }
            }
            foreach (ulong objective in objectives) if (!known.Contains(objective)) return false;
            var mechanisms = s.Mechanisms;
            foreach (var m in mechanisms)
                if (!requiredMechanisms.Contains(m.Id) && !profile.AcceptsIndependent(m)) return false;
            diagnostic = "Inventario o recuperación de partes incompatibles.";
            if (!ValidateInventory(s)) return false;
            diagnostic = ""; return true;
        }

        private bool ValidateInventory(CampaignStationSnapshot s)
        {
            var inventory = s.Inventory; var parts = inventory.Parts; var recoveries = s.PartRecoveries;
            if (parts.Length != 9 || recoveries.Length != 9) return false;
            var byId = new Dictionary<ulong, WeaponPartSnapshot>();
            foreach (var part in parts) byId.Add(part.Id, part);
            var recoveryById = new Dictionary<ulong, CampaignPartRecovery>();
            foreach (var recovery in recoveries) recoveryById.Add(recovery.PartId, recovery);
            int reserved = 0;
            foreach (var definition in Content.Parts)
            {
                if (!byId.TryGetValue(definition.Id, out var part) || !recoveryById.TryGetValue(definition.Id, out var recovery)) return false;
                var locations = definition.Locations;
                if (recovery.AlternativeIndex >= locations.Length || !Enum.IsDefined(typeof(WeaponPartState), part.State)) return false;
                if (part.State == WeaponPartState.Available && part.LocationId != locations[recovery.AlternativeIndex]) return false;
                if (part.LocationId != 0 && Array.IndexOf(locations, part.LocationId) < 0) return false;
                bool installed = (inventory.Weapons & definition.Weapon) != 0;
                if ((part.State == WeaponPartState.Installed) != installed) return false;
                if (part.State == WeaponPartState.ReservedForGrenade) ++reserved;
            }
            if (inventory.GrenadePrepared)
            {
                if (reserved != 2 || !s.Permissions.Allows(inventory.GrenadeAbility) || inventory.GrenadeGeneration == 0) return false;
            }
            else if (reserved != 0 || inventory.GrenadeAbility != AbilityKind.None) return false;
            if ((inventory.Weapons & InstalledWeapons.KineticGravity) != 0
                && (!s.Permissions.Allows(AbilityKind.Push) || !s.Permissions.Allows(AbilityKind.Gravity))) return false;
            if ((inventory.Weapons & InstalledWeapons.Magnetic) != 0 && !s.Permissions.Allows(AbilityKind.Magnetism)) return false;
            if ((inventory.Weapons & InstalledWeapons.Wind) != 0 && !s.Permissions.Allows(AbilityKind.Wind)) return false;
            return true;
        }

        /// <summary>Llamar al final del paso, después de salud/recuperación/victoria. No escribe ni restaura.</summary>
        public bool CanCapture(in SaveStationRequest request, CampaignRunSnapshot current,
            CampaignSaveDocument photo, PlayerId player, ulong playerGeneration,
            bool playerStillActive, bool admissionOpen, bool grenadeInFlight,
            bool nexusEncounterActive, bool fullRestartAccepted, out string diagnostic)
        {
            diagnostic = "Guardado no disponible en este paso.";
            if (!request.IsValid || !playerStillActive || !admissionOpen || grenadeInFlight || nexusEncounterActive
                || request.Command.Player != player || request.Command.Generation != playerGeneration
                || fullRestartAccepted || current.Recovery != CampaignRecoveryPhase.Playing
                || current.RunId != request.RunId || current.WorldEpoch != request.WorldEpoch
                || photo == null || photo.Station.StationId != request.StationId || photo.Run.RunId != current.RunId
                || photo.Station.Revision != photo.Revision
                || photo.Run.WorldEpoch != current.WorldEpoch || photo.Run.Lives != current.Lives
                || photo.Run.Revision != current.Revision
                || photo.Run.Recovery != CampaignRecoveryPhase.Playing) return false;
            return Validate(photo, out diagnostic);
        }

        /// <summary>Solo si los dos slots v2 están ausentes. Conserva intacto el texto v1 en su almacén original.</summary>
        public bool TryImportV1(string raw, Guid newRunId, string saveId, out CampaignSaveDocument document,
            out string diagnostic)
        {
            document = null; diagnostic = "Progreso v1 inválido o incompatible; se conserva sin modificar.";
            if (string.IsNullOrEmpty(raw) || newRunId == Guid.Empty) return false;
            string[] fields = raw.Split('|');
            if (fields.Length != 3 || fields[0] != "1" || fields[1] != Content.CampaignId
                || !Enum.TryParse(fields[2], out LevelId level) || level.ToString() != fields[2]
                || level < LevelId.N1 || level > LevelId.N3) return false;
            var profile = Content.FindStart(level);
            if (profile == null || string.IsNullOrWhiteSpace(saveId)) return false;
            ulong runKey = CampaignActionContext.RunKey(newRunId);
            var definitions = Content.Parts; var parts = new WeaponPartSnapshot[9]; var recoveries = new CampaignPartRecovery[9];
            for (int i = 0; i < definitions.Length; ++i)
            {
                parts[i] = new WeaponPartSnapshot(definitions[i].Id, 1, WeaponPartState.Available, definitions[i].Locations[0]);
                recoveries[i] = new CampaignPartRecovery(definitions[i].Id, 0, 0);
            }
            var station = new CampaignStationSnapshot(saveId, Content.CampaignId, Content.ContentVersion,
                Content.ProfileSignature, runKey, 1, level, profile.StationId, profile.Id, newRunId,
                new AbilityPermissionSnapshot(InheritedPermissions(level), 1),
                new WeaponInventorySnapshot(1, InstalledWeapons.None, parts),
                new[] { new CampaignRoleEnergy(CampaignPlayerRole.Host, Content.InitialEnergy),
                    new CampaignRoleEnergy(CampaignPlayerRole.Companion, Content.InitialEnergy) },
                partRecoveries: recoveries, importedFromV1: true, importedLevel: level);
            document = new CampaignSaveDocument(1, station,
                new CampaignRunSnapshot(runKey, 1, 1, Content.MaxLives, CampaignRecoveryPhase.Playing, saveId), station);
            if (Validate(document, out diagnostic)) return true;
            document = null; return false;
        }

        /// <summary>N1 real vacía, sin importación v1. Se publica antes de cargar tras game over.</summary>
        public CampaignSaveDocument NewCampaign(Guid runId, ulong revision, ulong epoch)
        {
            var start = Content.FindStart(LevelId.N1) ?? throw new ArgumentException("Falta entrada N1.");
            var definitions = Content.Parts; var parts = new WeaponPartSnapshot[definitions.Length];
            var recoveries = new CampaignPartRecovery[definitions.Length];
            for (int i = 0; i < definitions.Length; ++i)
            { parts[i] = new WeaponPartSnapshot(definitions[i].Id, 1, WeaponPartState.Available, definitions[i].Locations[0]);
                recoveries[i] = new CampaignPartRecovery(definitions[i].Id, 0, 0); }
            ulong key = CampaignActionContext.RunKey(runId); string id = Guid.NewGuid().ToString("N");
            var station = new CampaignStationSnapshot(id, Content.CampaignId, Content.ContentVersion, Content.ProfileSignature,
                key, revision, LevelId.N1, start.StationId, start.Id, runId, new AbilityPermissionSnapshot(AbilityPermissionMask.None, 1),
                new WeaponInventorySnapshot(1, InstalledWeapons.None, parts),
                new[] { new CampaignRoleEnergy(CampaignPlayerRole.Host, Content.InitialEnergy),
                    new CampaignRoleEnergy(CampaignPlayerRole.Companion, Content.InitialEnergy) }, partRecoveries: recoveries);
            var result = new CampaignSaveDocument(revision, station, new CampaignRunSnapshot(key, epoch, 1,
                Content.MaxLives, CampaignRecoveryPhase.Playing, id), station);
            if (!Validate(result, out string diagnostic)) throw new ArgumentException(diagnostic);
            return result;
        }

        private static bool Subset(ulong[] saved, ulong[] allowed)
        {
            var ids = new HashSet<ulong>(allowed);
            foreach (ulong id in saved) if (!ids.Contains(id)) return false;
            return true;
        }
        private static AbilityPermissionMask InheritedPermissions(LevelId level)
            => level == LevelId.N1 ? AbilityPermissionMask.None : level == LevelId.N2
                ? AbilityPermissionMask.Push | AbilityPermissionMask.Gravity
                : AbilityPermissionMask.Push | AbilityPermissionMask.Gravity | AbilityPermissionMask.Magnetism;
    }
}
