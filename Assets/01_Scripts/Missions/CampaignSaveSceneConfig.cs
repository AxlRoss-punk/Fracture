using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Missions
{
    [DisallowMultipleComponent]
    public sealed class CampaignSaveSceneConfig : MonoBehaviour
    {
        [Serializable] public sealed class PlayerPose { public ulong Id; public Transform Pose; }
        [SerializeField] private CampaignSaveData _data;
        [SerializeField] private LevelId _level;
        [SerializeField] private MissionDirector _mission;
        [SerializeField] private SaveStation[] _stations = Array.Empty<SaveStation>();
        [SerializeField] private PlayerPose[] _playerPoses = Array.Empty<PlayerPose>();
        [SerializeField] private ulong[] _enemyIds = Array.Empty<ulong>();
        [SerializeField] private MonoBehaviour[] _mechanisms = Array.Empty<MonoBehaviour>();
        [SerializeField] private MonoBehaviour _nexusSource, _transientState;
        public CampaignSaveData Data => _data;
        public LevelId Level => _level;
        public MissionDirector Mission => _mission;
        public SaveStation[] Stations => (SaveStation[])_stations.Clone();
        public bool NexusActive => _nexusSource is INexusStateSource n && n.HasSnapshot && n.Snapshot.Started
            && n.Snapshot.Phase != NexusPhase.Stopped;
        public ICampaignSaveTransientState Transient => _transientState as ICampaignSaveTransientState;
        public void Validate(CampaignFeatureProfile feature)
        {
            var content = _data ? _data.CreateContent(feature) : throw new ArgumentException("Falta CampaignSaveData.");
            if (!_mission || !_mission.isActiveAndEnabled || _mission.gameObject.scene != gameObject.scene
                || !_mission.IsConfigured || _stations.Length != 2 || _playerPoses.Length != 6)
                throw new ArgumentException("ManualSaves requiere misión, dos estaciones y seis poses.");
            if (!feature.Uses(CampaignSystems.BossPermissions) || !feature.Uses(CampaignSystems.Energy)
                || !feature.Uses(CampaignSystems.Equipment)) throw new ArgumentException("ManualSaves requiere B1+B2+B3.");
            if (feature.Uses(CampaignSystems.Grenades) && (Transient == null || !_transientState.isActiveAndEnabled
                || _transientState.gameObject.scene != gameObject.scene))
                throw new ArgumentException("Falta el proveedor B6 de estado persistente/transitorio.");
            if (_level == LevelId.N3 && (!(_nexusSource is INexusStateSource) || !_nexusSource.isActiveAndEnabled
                || _nexusSource.gameObject.scene != gameObject.scene))
                throw new ArgumentException("N3 requiere la fuente NEXUS para bloquear guardado durante el encuentro.");
            var ids = new HashSet<ulong>();
            foreach (var p in _playerPoses)
                if (p == null || p.Id == 0 || !p.Pose || p.Pose.gameObject.scene != gameObject.scene
                    || p.Pose.GetComponentInParent<Rigidbody>() || p.Pose.GetComponentInParent<CharacterController>() || !ids.Add(p.Id))
                    throw new ArgumentException("Pose estática ausente/repetida.");
            var stations = new HashSet<ulong>();
            foreach (var station in _stations)
            {
                if (!station || !station.isActiveAndEnabled || station.gameObject.scene != gameObject.scene || !station.Data
                    || Array.IndexOf(_data.Stations, station.Data) < 0 || !stations.Add(station.Data.StationId))
                    throw new ArgumentException("Estación ausente/repetida o datos ajenos a la firma.");
                bool solid = false;
                foreach (var collider in station.GetComponentsInChildren<Collider>())
                    if (collider.enabled && !collider.isTrigger && collider.GetComponentInParent<SaveStation>() == station) solid = true;
                if (!solid) throw new ArgumentException("La estación requiere un sólido para el rayo de E.");
                var profile = content.FindStation(station.Data.StationId);
                if (profile == null || profile.Level != _level) throw new ArgumentException("Estación de otro nivel.");
                foreach (ulong id in profile.PlayerPoseIds) if (!ids.Contains(id)) throw new ArgumentException("Pose no montada.");
                var positions = station.Data.RestoreProfile.PlayerPositions; var yaw = station.Data.RestoreProfile.PlayerYaw;
                var poseIds = profile.PlayerPoseIds;
                for (int i = 0; i < 3; ++i)
                {
                    Pose pose = PoseFor(poseIds[i]);
                    if (Vector3.Distance(positions[i], pose.position) > .001f
                        || Quaternion.Angle(Quaternion.Euler(0, yaw[i], 0), pose.rotation) > .1f)
                        throw new ArgumentException("La pose de jugador no coincide con la geometría firmada del SO.");
                }
                foreach (var mechanismPose in station.Data.RestoreProfile.MechanismPoses)
                {
                    bool matched = false;
                    foreach (var component in _mechanisms)
                        if (component is ICampaignMechanismPersistence binding && binding.PersistentMechanismId == mechanismPose.Id
                            && binding.MatchesPose(mechanismPose.Pose, mechanismPose.Position, mechanismPose.Euler)) matched = true;
                    if (!matched) throw new ArgumentException("La pose de mecanismo no coincide con el SO firmado.");
                }
            }
            ids.Clear(); foreach (var component in _mechanisms)
                if (!(component is ICampaignMechanismPersistence m) || !component.isActiveAndEnabled || m.PersistentMechanismId == 0
                    || component.gameObject.scene != gameObject.scene
                    || !ids.Add(m.PersistentMechanismId)) throw new ArgumentException("Mecanismo persistente inválido.");
            foreach (var profile in content.Profiles)
                if (profile.Level == _level)
                {
                    foreach (var mechanism in profile.Mechanisms)
                        if (!ids.Contains(mechanism.Id)) throw new ArgumentException("Falta un mecanismo independiente del perfil de restauración.");
                    foreach (var objective in profile.Objectives)
                        foreach (var mechanism in objective.Mechanisms)
                            if (!ids.Contains(mechanism.Id)) throw new ArgumentException("Falta un mecanismo del perfil de restauración.");
                }
            if (_enemyIds.Length == 0) throw new ArgumentException("ManualSaves requiere el censo completo de enemigos.");
            ids.Clear(); foreach (ulong id in _enemyIds) if (id == 0 || !ids.Add(id)) throw new ArgumentException("Censo de enemigos inválido.");
        }
        public Pose PoseFor(ulong id)
        {
            foreach (var p in _playerPoses) if (p.Id == id) return new Pose(p.Pose.position, p.Pose.rotation);
            throw new ArgumentException("Pose de restauración desconocida.");
        }
        public Pose[] CapturePlayerPoses(ulong stationId)
        {
            foreach (var station in _stations)
                if (station.Data.StationId == stationId)
                    return Array.ConvertAll(station.Data.Capture().PlayerPoseIds, PoseFor);
            throw new ArgumentException("Ancla restaurada ajena a esta escena.");
        }
        public CampaignMechanismState[] CaptureMechanisms()
        {
            var result = new List<CampaignMechanismState>();
            foreach (ICampaignMechanismPersistence mechanism in _mechanisms)
                if (mechanism.TryCapture(out var state)) result.Add(state);
            return result.ToArray();
        }
        public ulong[] CaptureObjectives()
        {
            var result = new List<ulong>(); var s = _mission.Snapshot;
            for (int i = 0; i < s.Count; ++i) if (s[i].IsActivated) result.Add(s[i].Id.Value);
            return result.ToArray();
        }
        public bool WorldReady(ICampaignEnemyRestore[] enemies)
        {
            var found = new HashSet<ulong>();
            foreach (var e in enemies) if (e == null || !e.CanRestoreEnemy || !found.Add(e.PersistentEnemyId.Value)) return false;
            foreach (ulong id in _enemyIds) if (!found.Contains(id)) return false;
            return found.Count == _enemyIds.Length && _mission.IsInitialized;
        }
        public bool PrepareWorld(CampaignStationSnapshot station, ICampaignEnemyRestore[] enemies, out string error)
        {
            error = "El mundo canónico de restauración aún no está listo.";
            if (!WorldReady(enemies) || station.Level != _level || !_mission.CanRestoreObjectives(station.Objectives)) return false;
            foreach (ulong id in station.NeutralizedEnemies) if (Array.IndexOf(_enemyIds, id) < 0) return false;
            foreach (var state in station.Mechanisms)
            {
                bool found = false;
                foreach (ICampaignMechanismPersistence mechanism in _mechanisms)
                    if (mechanism.PersistentMechanismId == state.Id && mechanism.CanRestore(state)) found = true;
                if (!found) return false;
            }
            error = ""; return true;
        }
        /// <summary>Solo sobre una escena recién cargada. No se reproducen recompensas ni interacciones.</summary>
        public void ApplyWorld(CampaignStationSnapshot station, ICampaignEnemyRestore[] enemies)
        {
            foreach (var enemy in enemies)
                if (Array.IndexOf(station.NeutralizedEnemies, enemy.PersistentEnemyId.Value) >= 0) enemy.RestoreNeutralizedSilently();
            foreach (var state in station.Mechanisms)
                foreach (ICampaignMechanismPersistence mechanism in _mechanisms)
                    if (mechanism.PersistentMechanismId == state.Id) mechanism.Restore(state);
            _mission.RestoreObjectives(station.Objectives);
            Transient?.RestorePartRecoveries(station.PartRecoveries);
        }
        public static CampaignSaveSceneConfig FindFor(Scene scene)
        {
            CampaignSaveSceneConfig found = null;
            foreach (var c in FindObjectsByType<CampaignSaveSceneConfig>(FindObjectsInactive.Include))
                if (c.gameObject.scene == scene && c.isActiveAndEnabled)
                { if (found) throw new ArgumentException("Dos configuraciones ManualSaves en la escena."); found = c; }
            return found;
        }
    }
}
