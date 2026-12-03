using System;
using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.Missions
{
    public sealed class CampaignSavedPartDefinition
    {
        public ulong Id { get; }
        public InstalledWeapons Weapon { get; }
        private readonly ulong[] _locations;
        public ulong[] Locations => (ulong[])_locations.Clone();
        public CampaignSavedPartDefinition(ulong id, InstalledWeapons weapon, ulong[] locations)
        {
            if (id == 0 || (weapon != InstalledWeapons.KineticGravity && weapon != InstalledWeapons.Magnetic
                && weapon != InstalledWeapons.Wind) || locations == null || locations.Length == 0)
                throw new ArgumentException("Definición persistente de parte incompleta.");
            _locations = (ulong[])locations.Clone();
            var ids = new HashSet<ulong>();
            foreach (ulong location in _locations)
                if (!ids.Add(location)) throw new ArgumentException("Ubicación de parte inválida.");
            Id = id; Weapon = weapon;
        }
    }

    public sealed class CampaignSavedObjectiveRule
    {
        public ulong Id { get; }
        private readonly ulong[] _requires, _excludes;
        private readonly CampaignMechanismState[] _mechanisms, _alternatives;
        public ulong[] Requires => (ulong[])_requires.Clone();
        public ulong[] Excludes => (ulong[])_excludes.Clone();
        public CampaignMechanismState[] Mechanisms => (CampaignMechanismState[])_mechanisms.Clone();
        public CampaignMechanismState[] AlternativeMechanisms => (CampaignMechanismState[])_alternatives.Clone();
        public CampaignSavedObjectiveRule(ulong id, ulong[] requires = null, ulong[] excludes = null,
            CampaignMechanismState[] mechanisms = null, CampaignMechanismState[] alternatives = null)
        {
            if (id == 0) throw new ArgumentException("Objetivo sin identidad.");
            Id = id; _requires = requires == null ? Array.Empty<ulong>() : (ulong[])requires.Clone();
            _excludes = excludes == null ? Array.Empty<ulong>() : (ulong[])excludes.Clone();
            _mechanisms = mechanisms == null ? Array.Empty<CampaignMechanismState>() : (CampaignMechanismState[])mechanisms.Clone();
            _alternatives = alternatives == null ? Array.Empty<CampaignMechanismState>() : (CampaignMechanismState[])alternatives.Clone();
        }
        public bool Accepts(CampaignMechanismState expected, CampaignMechanismState actual)
            => Accepts(expected, actual, _alternatives);
        internal static bool Accepts(CampaignMechanismState expected, CampaignMechanismState actual,
            CampaignMechanismState[] alternatives)
        {
            if (actual.Matches(expected)) return true;
            foreach (var alternative in alternatives) if (alternative.Id == expected.Id && alternative.Matches(actual)) return true;
            return false;
        }
    }

    /// <summary>Valores copiados del futuro SO. Lista cerrada por estación; tres poses estáticas por contenido.
    /// N3_S1 debe excluir C3/NEXUS. Cada objetivo capturado describe también pieza, polaridad y pose.</summary>
    public sealed class CampaignSafeRestoreProfile
    {
        public string Id { get; }
        public string StationName { get; }
        public ulong StationId { get; }
        public LevelId Level { get; }
        public bool IsLevelStart { get; }
        public bool AllowsCompletion { get; }
        private readonly ulong[] _poses, _enemies, _broken, _capsules, _rewards;
        private readonly CampaignSavedObjectiveRule[] _objectives;
        private readonly CampaignMechanismState[] _mechanisms, _alternatives;
        public ulong[] PlayerPoseIds => (ulong[])_poses.Clone();
        public ulong[] EnemyIds => (ulong[])_enemies.Clone();
        public ulong[] BreakableIds => (ulong[])_broken.Clone();
        public ulong[] CapsuleIds => (ulong[])_capsules.Clone();
        public ulong[] RewardIds => (ulong[])_rewards.Clone();
        public CampaignSavedObjectiveRule[] Objectives => (CampaignSavedObjectiveRule[])_objectives.Clone();
        /// <summary>Capturas independientes opcionales: su ausencia conserva el estado inicial de la escena.</summary>
        public CampaignMechanismState[] Mechanisms => (CampaignMechanismState[])_mechanisms.Clone();
        public CampaignMechanismState[] AlternativeMechanisms => (CampaignMechanismState[])_alternatives.Clone();
        public CampaignSafeRestoreProfile(string id, string stationName, ulong stationId, LevelId level,
            ulong[] playerPoseIds, CampaignSavedObjectiveRule[] objectives = null, ulong[] enemyIds = null,
            ulong[] breakableIds = null, ulong[] capsuleIds = null, ulong[] rewardIds = null,
            bool isLevelStart = false, bool allowsCompletion = false,
            CampaignMechanismState[] mechanisms = null, CampaignMechanismState[] alternatives = null)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(stationName) || stationId == 0
                || level < LevelId.N1 || level > LevelId.N3 || playerPoseIds == null || playerPoseIds.Length != 3)
                throw new ArgumentException("Perfil de restauración incompleto.");
            _poses = CopyIds(playerPoseIds); _enemies = CopyIds(enemyIds); _broken = CopyIds(breakableIds);
            _capsules = CopyIds(capsuleIds); _rewards = CopyIds(rewardIds);
            _objectives = objectives == null ? Array.Empty<CampaignSavedObjectiveRule>() : (CampaignSavedObjectiveRule[])objectives.Clone();
            _mechanisms = mechanisms == null ? Array.Empty<CampaignMechanismState>() : (CampaignMechanismState[])mechanisms.Clone();
            _alternatives = alternatives == null ? Array.Empty<CampaignMechanismState>() : (CampaignMechanismState[])alternatives.Clone();
            ValidateMechanisms(_mechanisms, _alternatives);
            var ids = new HashSet<ulong>();
            foreach (var objective in _objectives)
                if (objective == null || !ids.Add(objective.Id)) throw new ArgumentException("Objetivo ausente o repetido.");
            foreach (var objective in _objectives)
            {
                foreach (ulong required in objective.Requires)
                    if (!ids.Contains(required) || required == objective.Id) throw new ArgumentException("Dependencia de objetivo inválida.");
                foreach (ulong excluded in objective.Excludes)
                    if (!ids.Contains(excluded) || excluded == objective.Id) throw new ArgumentException("Exclusión de objetivo inválida.");
                ValidateMechanisms(objective.Mechanisms, objective.AlternativeMechanisms);
                foreach (var m in objective.Mechanisms)
                    foreach (var independent in _mechanisms)
                        if (m.Id == independent.Id) throw new ArgumentException("Mecanismo independiente también ligado a un objetivo.");
            }
            Id = id; StationName = stationName; StationId = stationId; Level = level;
            IsLevelStart = isLevelStart; AllowsCompletion = allowsCompletion;
        }
        public bool AcceptsIndependent(CampaignMechanismState actual)
        {
            foreach (var expected in _mechanisms)
                if (CampaignSavedObjectiveRule.Accepts(expected, actual, _alternatives)) return true;
            return false;
        }
        private static void ValidateMechanisms(CampaignMechanismState[] canonical, CampaignMechanismState[] alternatives)
        {
            var ids = new HashSet<ulong>();
            foreach (var m in canonical)
                if (m.Id == 0 || m.StateId == 0 || m.PoseId == 0 || !ids.Add(m.Id))
                    throw new ArgumentException("Captura canónica inválida.");
            var items = new HashSet<string>();
            foreach (var m in alternatives)
            {
                bool found = false;
                foreach (var required in canonical)
                    if (m.Id == required.Id && m.StateId == required.StateId && m.PoseId == required.PoseId
                        && m.Polarity == required.Polarity && m.ItemId != 0 && m.ItemId != required.ItemId) found = true;
                if (!found || !items.Add(m.Id + ":" + m.ItemId)) throw new ArgumentException("Alternativa de pieza canónica inválida.");
            }
        }
        internal static ulong[] CopyIds(ulong[] source)
        {
            var copy = source == null ? Array.Empty<ulong>() : (ulong[])source.Clone();
            var ids = new HashSet<ulong>();
            foreach (ulong id in copy) if (id == 0 || !ids.Add(id)) throw new ArgumentException("ID ausente o repetido.");
            return copy;
        }
    }

    public readonly struct CampaignSavedBossDefinition
    {
        public ulong Id { get; }
        public AbilityPermissionMask Grants { get; }
        public LevelId Level { get; }
        public CampaignSavedBossDefinition(ulong id, LevelId level, AbilityPermissionMask grants)
        {
            if (id == 0 || level < LevelId.N1 || level > LevelId.N3
                || grants == AbilityPermissionMask.None || (grants & ~(AbilityPermissionMask)15) != 0)
                throw new ArgumentException("Jefe persistente inválido.");
            Id = id; Level = level; Grants = grants;
        }
    }

    /// <summary>Catálogo explícito versionado. Se comparte entre ambas composiciones y no consulta escenas.</summary>
    public sealed class CampaignSaveContent
    {
        public string CampaignId { get; }
        public string ContentVersion { get; }
        public ulong ProfileSignature { get; }
        public int MaxLives { get; }
        public float MaxEnergy { get; }
        public float InitialEnergy { get; }
        private readonly CampaignSafeRestoreProfile[] _profiles;
        private readonly CampaignSavedPartDefinition[] _parts;
        private readonly CampaignSavedBossDefinition[] _bosses;
        public CampaignSafeRestoreProfile[] Profiles => (CampaignSafeRestoreProfile[])_profiles.Clone();
        public CampaignSavedPartDefinition[] Parts => (CampaignSavedPartDefinition[])_parts.Clone();
        public CampaignSavedBossDefinition[] Bosses => (CampaignSavedBossDefinition[])_bosses.Clone();
        public CampaignSaveContent(string campaignId, string contentVersion, ulong signature, int maxLives,
            float maxEnergy, float initialEnergy, CampaignSafeRestoreProfile[] profiles,
            CampaignSavedPartDefinition[] parts, CampaignSavedBossDefinition[] bosses)
        {
            if (string.IsNullOrWhiteSpace(campaignId) || string.IsNullOrWhiteSpace(contentVersion) || signature == 0
                || maxLives <= 0 || !float.IsFinite(maxEnergy) || maxEnergy <= 0 || !float.IsFinite(initialEnergy)
                || initialEnergy < 0 || initialEnergy > maxEnergy || profiles == null || profiles.Length == 0
                || parts == null || parts.Length != 9 || bosses == null || bosses.Length == 0)
                throw new ArgumentException("Catálogo de guardado incompleto.");
            _profiles = (CampaignSafeRestoreProfile[])profiles.Clone(); _parts = (CampaignSavedPartDefinition[])parts.Clone();
            _bosses = (CampaignSavedBossDefinition[])bosses.Clone();
            var stations = new HashSet<ulong>(); var profileIds = new HashSet<string>(StringComparer.Ordinal);
            var starts = new HashSet<LevelId>();
            foreach (var profile in _profiles)
                if (profile == null || !stations.Add(profile.StationId) || !profileIds.Add(profile.Id)
                    || (profile.IsLevelStart && !starts.Add(profile.Level))) throw new ArgumentException("Estación ambigua.");
            var partIds = new HashSet<ulong>(); var counts = new Dictionary<InstalledWeapons, int>();
            foreach (var part in _parts)
            {
                if (part == null || !partIds.Add(part.Id)) throw new ArgumentException("Parte ausente o repetida.");
                counts.TryGetValue(part.Weapon, out int count); counts[part.Weapon] = count + 1;
            }
            foreach (int count in counts.Values) if (count != 3) throw new ArgumentException("Cada arma necesita tres partes.");
            var bossIds = new HashSet<ulong>();
            foreach (var boss in _bosses) if (boss.Id == 0 || !bossIds.Add(boss.Id)) throw new ArgumentException("Jefe ausente o repetido.");
            CampaignId = campaignId; ContentVersion = contentVersion; ProfileSignature = signature;
            MaxLives = maxLives; MaxEnergy = maxEnergy; InitialEnergy = initialEnergy;
        }
        public CampaignSafeRestoreProfile FindStation(ulong stationId)
            => Array.Find(_profiles, profile => profile.StationId == stationId);
        public CampaignSafeRestoreProfile FindStart(LevelId level)
            => Array.Find(_profiles, profile => profile.Level == level && profile.IsLevelStart);
    }
}
