using System;
using System.Collections.Generic;

namespace Fracture.Contracts
{
    public enum CampaignPlayerRole { Host = 0, Companion = 1 }

    /// <summary>El rol sobrevive a la conexión. No contiene PlayerRef, generación ni relojes de sesión.</summary>
    public readonly struct CampaignRoleEnergy
    {
        public CampaignPlayerRole Role { get; }
        public float Energy { get; }
        public CampaignRoleEnergy(CampaignPlayerRole role, float energy)
        {
            if (!Enum.IsDefined(typeof(CampaignPlayerRole), role) || !float.IsFinite(energy) || energy < 0)
                throw new ArgumentException("Rol o energía persistente inválidos.");
            Role = role; Energy = energy;
        }
    }

    /// <summary>Captura lógica, nunca una pose libre. El perfil resuelve PoseId en contenido canónico.</summary>
    public readonly struct CampaignMechanismState
    {
        public ulong Id { get; }
        public ulong StateId { get; }
        public ulong ItemId { get; }
        public int Polarity { get; }
        public ulong PoseId { get; }
        public CampaignMechanismState(ulong id, ulong stateId, ulong itemId, int polarity, ulong poseId)
        {
            if (id == 0 || stateId == 0 || poseId == 0 || polarity < -1 || polarity > 1)
                throw new ArgumentException("Mecanismo persistente inválido.");
            Id = id; StateId = stateId; ItemId = itemId; Polarity = polarity; PoseId = poseId;
        }
        public bool Matches(CampaignMechanismState other) => Id == other.Id && StateId == other.StateId
            && ItemId == other.ItemId && Polarity == other.Polarity && PoseId == other.PoseId;
    }

    public readonly struct CampaignPartRecovery
    {
        public ulong PartId { get; }
        public int AlternativeIndex { get; }
        public ulong Cycle { get; }
        public CampaignPartRecovery(ulong partId, int alternativeIndex, ulong cycle)
        {
            if (partId == 0 || alternativeIndex < 0) throw new ArgumentException("Recuperación de parte inválida.");
            PartId = partId; AlternativeIndex = alternativeIndex; Cycle = cycle;
        }
    }

    /// <summary>Foto inmutable de estación v2. Excluye vidas, salud, posiciones, efectos y proyectiles.</summary>
    public sealed class CampaignStationSnapshot
    {
        public string SaveId { get; }
        public string CampaignId { get; }
        public string ContentVersion { get; }
        public ulong ProfileSignature { get; }
        public ulong RunId { get; }
        public Guid LaunchRunId { get; }
        public ulong Revision { get; }
        public LevelId Level { get; }
        public ulong StationId { get; }
        public string RestoreProfileId { get; }
        public bool ImportedFromV1 { get; }
        public LevelId ImportedLevel { get; }
        public bool CampaignCompleted { get; }
        public AbilityPermissionSnapshot Permissions { get; }
        public WeaponInventorySnapshot Inventory { get; }
        private readonly CampaignRoleEnergy[] _roles;
        private readonly ulong[] _bosses, _objectives, _enemies, _breakables, _capsules, _rewards;
        private readonly CampaignMechanismState[] _mechanisms;
        private readonly CampaignPartRecovery[] _recoveries;
        public CampaignRoleEnergy[] Roles => (CampaignRoleEnergy[])_roles.Clone();
        public ulong[] DefeatedBosses => (ulong[])_bosses.Clone();
        public ulong[] Objectives => (ulong[])_objectives.Clone();
        public ulong[] NeutralizedEnemies => (ulong[])_enemies.Clone();
        public ulong[] BrokenProps => (ulong[])_breakables.Clone();
        public ulong[] ConsumedCapsules => (ulong[])_capsules.Clone();
        public ulong[] ConsumedRewards => (ulong[])_rewards.Clone();
        public CampaignMechanismState[] Mechanisms => (CampaignMechanismState[])_mechanisms.Clone();
        public CampaignPartRecovery[] PartRecoveries => (CampaignPartRecovery[])_recoveries.Clone();

        public CampaignStationSnapshot(string saveId, string campaignId, string contentVersion, ulong signature,
            ulong runId, ulong revision, LevelId level, ulong stationId, string restoreProfileId,
            Guid launchRunId, AbilityPermissionSnapshot permissions, WeaponInventorySnapshot inventory, CampaignRoleEnergy[] roles,
            ulong[] defeatedBosses = null, ulong[] objectives = null, CampaignMechanismState[] mechanisms = null,
            ulong[] neutralizedEnemies = null, ulong[] brokenProps = null, ulong[] consumedCapsules = null,
            ulong[] consumedRewards = null, CampaignPartRecovery[] partRecoveries = null,
            bool importedFromV1 = false, bool campaignCompleted = false, LevelId importedLevel = LevelId.None)
        {
            if (string.IsNullOrWhiteSpace(saveId) || string.IsNullOrWhiteSpace(campaignId)
                || string.IsNullOrWhiteSpace(contentVersion) || string.IsNullOrWhiteSpace(restoreProfileId)
                || signature == 0 || runId == 0 || revision == 0 || stationId == 0
                || level < LevelId.N1 || level > LevelId.N3 || inventory == null || roles == null || roles.Length != 2)
                throw new ArgumentException("Foto de estación incompleta.");
            if (importedFromV1 ? importedLevel < LevelId.N1 || importedLevel > level : importedLevel != LevelId.None)
                throw new ArgumentException("Origen de migración incompatible.");
            if (launchRunId == Guid.Empty || CampaignActionContext.RunKey(launchRunId) != runId)
                throw new ArgumentException("La identidad de llegada no corresponde a la partida persistente.");
            _roles = (CampaignRoleEnergy[])roles.Clone();
            Array.Sort(_roles, (a, b) => a.Role.CompareTo(b.Role));
            if (_roles[0].Role != CampaignPlayerRole.Host || _roles[1].Role != CampaignPlayerRole.Companion)
                throw new ArgumentException("Se requieren ambos roles persistentes.");
            _bosses = Ids(defeatedBosses); _objectives = Ids(objectives); _enemies = Ids(neutralizedEnemies);
            _breakables = Ids(brokenProps); _capsules = Ids(consumedCapsules); _rewards = Ids(consumedRewards);
            _mechanisms = CopySorted(mechanisms, value => value.Id);
            _recoveries = CopySorted(partRecoveries, value => value.PartId);
            if (_recoveries.Length > WeaponInventorySnapshot.PartCapacity)
                throw new ArgumentException("Demasiadas recuperaciones de partes.");
            SaveId = saveId; CampaignId = campaignId; ContentVersion = contentVersion; ProfileSignature = signature;
            RunId = runId; Revision = revision; Level = level; StationId = stationId; RestoreProfileId = restoreProfileId;
            LaunchRunId = launchRunId;
            Permissions = permissions; Inventory = inventory; ImportedFromV1 = importedFromV1;
            CampaignCompleted = campaignCompleted; ImportedLevel = importedLevel;
        }

        public float EnergyFor(CampaignPlayerRole role)
        {
            if (!Enum.IsDefined(typeof(CampaignPlayerRole), role)) throw new ArgumentOutOfRangeException(nameof(role));
            return _roles[(int)role].Energy;
        }
        public CampaignStationSnapshot WithCompletion(ulong revision)
            => new CampaignStationSnapshot(SaveId, CampaignId, ContentVersion, ProfileSignature, RunId, revision,
                Level, StationId, RestoreProfileId, LaunchRunId, Permissions, Inventory, Roles, DefeatedBosses,
                Objectives, Mechanisms, NeutralizedEnemies, BrokenProps, ConsumedCapsules, ConsumedRewards,
                PartRecoveries, ImportedFromV1, true, ImportedLevel);

        /// <summary>Puente al puerto B0. La composición asigna identidades/generaciones nuevas y salud segura.
        /// Offline pasa solo host; el compañero sigue reservado en esta foto para su posterior entrada.</summary>
        public CampaignSaveRecord ToRestoreRecord(PlayerId host, ulong hostGeneration, float safeHealth,
            PlayerId companion = default, ulong companionGeneration = 0)
        {
            var players = new List<PlayerResourceSnapshot>
            {
                new PlayerResourceSnapshot(host, hostGeneration, 0, safeHealth, EnergyFor(CampaignPlayerRole.Host))
            };
            if (companion.IsValid)
                players.Add(new PlayerResourceSnapshot(companion, companionGeneration, 0, safeHealth,
                    EnergyFor(CampaignPlayerRole.Companion)));
            return new CampaignSaveRecord(SaveId, CampaignId, ContentVersion, ProfileSignature, RunId,
                Level, StationId, Permissions, Inventory, players.ToArray());
        }

        private static ulong[] Ids(ulong[] source) => CopySorted(source, value => value);
        private static T[] CopySorted<T>(T[] source, Func<T, ulong> id)
        {
            var copy = source == null ? Array.Empty<T>() : (T[])source.Clone();
            if (copy.Length > 1024) throw new ArgumentException("Tabla persistente demasiado grande.");
            Array.Sort(copy, (a, b) => id(a).CompareTo(id(b)));
            for (int i = 0; i < copy.Length; ++i)
                if (id(copy[i]) == 0 || (i > 0 && id(copy[i - 1]) == id(copy[i])))
                    throw new ArgumentException("Identidad persistente ausente o repetida.");
            return copy;
        }
    }
}
