using System;
using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Physics;
using Fracture.UI;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Offline
{
    [DisallowMultipleComponent]
    public sealed class OfflineSaveAdapter : MonoBehaviour, ICampaignRestoreParticipant
    {
        private static CampaignSaveSession _session;
        private static CampaignSaveQueue _queue;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession() { _session = null; _queue = null; _store = null; CampaignSaveLaunch.Clear(); }
        [SerializeField] private CampaignSaveStatusView _status;
        private OfflineSimulationDriver _driver;
        private OfflineResourceAdapter _resources;
        private OfflineEquipmentAdapter _equipment;
        private OfflineProgressionAdapter _progression;
        private CampaignSaveSceneConfig _config;
        private EnergyObjectDefinition[] _energyCatalog;
        private CampaignRestorePlan _plan;
        private Pose _playerPose;
        private double? _preparingSince;
        private bool _entryCaptured, _fullRestart;
        public CampaignRecoveryTransaction HealthRecovery { get; private set; }
        public event Action RecoveryChanged;
        public ulong RecoveryId => HealthRecovery?.Rules.RecoveryId ?? 0;
        public CampaignRecoveryCause RecoveryCause => HealthRecovery?.Rules.Cause ?? CampaignRecoveryCause.None;
        public double RecoveryUntil => HealthRecovery?.Rules.Until ?? 0;
        public LevelId RecoveryLevel => _session?.RestoreDocument?.Station.Level ?? LevelId.None;
        public string RecoveryDestination
        {
            get
            {
                ulong station = _session?.RestoreDocument?.Station.StationId ?? 0;
                if (_config) foreach (var data in _config.Data.Stations) if (data.StationId == station) return data.StationName;
                return "";
            }
        }
        public bool RequestHealthRestart()
        {
            if (BlocksGameplay || !_driver.Campaign.Snapshot.CanRestart || _session.Latest == null) return false;
            _fullRestart = true; return true;
        }
        public bool ResolveHealthRecovery(in SimulationStep step)
        {
            if (HealthRecovery == null) return false;
            bool began = HealthRecovery.Begin(_session, new[] { _driver.Life.State }, _fullRestart, _config.Level,
                _driver.Campaign.Snapshot.State == CampaignState.Loading, step.Time, PersistRun, _queue.Enqueue);
            _fullRestart = false;
            if (began) { _driver.SetPlayerActive(false); _status?.Present("Recuperando campaña…", _session.Run.Lives); RecoveryChanged?.Invoke(); }
            return HealthRecovery.Rules.Pending;
        }
        private ICampaignEnemyRestore[] Enemies => Array.ConvertAll(_driver.CaptureSentinels(), s => (ICampaignEnemyRestore)s);
        public CampaignSaveSession Session => _session;
        /// <summary>B5 conecta aquí su arbitraje/coste de R completo; sin Health, B4 solo restaura.</summary>
        public Func<bool> FullRestartHandler { get; set; }
        public bool RequestFullRestart() => FullRestartHandler != null ? FullRestartHandler()
            : !_driver.Features.Profile.Uses(CampaignSystems.Health) && RequestStationRestore();
        public bool BlocksGameplay => _session != null && (_session.RestorePending || _session.Run.Recovery != CampaignRecoveryPhase.Playing);
        public string RestoreId => "B4.Station";
        public void Initialize(OfflineSimulationDriver driver)
        {
            _driver = driver;
            if (driver.Features == null || !driver.Features.Profile.Uses(CampaignSystems.ManualSaves)) return;
            _config = CampaignSaveSceneConfig.FindFor(gameObject.scene);
            if (!_config || !driver.Campaign || !driver.Campaign.IsCampaign)
                throw new ArgumentException("ManualSaves necesita configuración y llegada de campaña desde menú.");
            _config.Validate(driver.Features.Profile);
            if (_config.Data.Campaign != driver.Campaign.Data || _config.Mission != driver.Mission)
                throw new ArgumentException("ManualSaves no comparte catálogo/director con el conductor.");
            _resources = GetComponent<OfflineResourceAdapter>(); _equipment = GetComponent<OfflineEquipmentAdapter>();
            _progression = GetComponent<OfflineProgressionAdapter>();
            _energyCatalog = EnergySceneConfig.FindFor(gameObject.scene).Catalog.Capture();
            var settings = EnergySceneConfig.FindFor(gameObject.scene).Settings;
            var context = driver.Campaign.LaunchContext;
            if (_session == null || _session.LaunchRunId != context.RunId)
            {
                var rules = new CampaignSaveRules(_config.Data.CreateContent(driver.Features.Profile));
                if (CampaignSaveLaunch.Store == null) throw new ArgumentException("Falta el almacén de la autoridad local.");
                _session = new CampaignSaveSession(rules, context.RunId, driver.Features.WorldEpoch,
                    CampaignSaveLaunch.StorageRevision, CampaignSaveLaunch.Resume);
                _store = CampaignSaveLaunch.Store; _queue = new CampaignSaveQueue(_store); CampaignSaveLaunch.Clear();
            }
            if (_session.Rules.Content.MaxEnergy != settings.Capacity || _session.Rules.Content.InitialEnergy != settings.Initial)
                throw new ArgumentException("Balance de guardado distinto a B2.");
            if (_session.Rules.Content.ProfileSignature != driver.Features.Profile.Signature)
                throw new ArgumentException("El perfil de guardado cambió entre niveles.");
            _session.EnterEpoch(driver.Features.WorldEpoch);
            if (driver.Features.Profile.Uses(CampaignSystems.Health))
            {
                if (_session.Rules.Content.MaxLives != 3) throw new ArgumentException("Health requiere tres vidas iniciales.");
                if (_config.Data.Campaign.RestartDuringCountdown != RestartDuringCountdown.RestartsLevel)
                    throw new ArgumentException("Health requiere prioridad de R durante el aviso de victoria.");
                HealthRecovery = new CampaignRecoveryTransaction(driver.HealthConfig.Settings.GameOverSeconds);
                FullRestartHandler = RequestHealthRestart;
                if (_status) _status.LivesShownByHealth = true;
            }
            driver.Features.RegisterRestoreParticipant(this);
            foreach (var station in _config.Stations) station.Bind(driver.Features.RunId, driver.Features.WorldEpoch,
                () => driver.Features.AdmissionOpen && !BlocksGameplay);
            _status?.Present("", _session.Run.Lives);
        }
        private CampaignSaveDocument Capture(CampaignSafeRestoreProfile profile)
        {
            var enemies = new List<ulong>(); foreach (var e in Enemies) if (e.IsPersistentlyNeutralized) enemies.Add(e.PersistentEnemyId.Value);
            float companion = _session.Latest?.Station.EnergyFor(CampaignPlayerRole.Companion) ?? _session.Rules.Content.InitialEnergy;
            return CampaignSaveProjection.Capture(_session, profile, _driver.Features.Permissions,
                _progression.Rules.Progression.DefeatedMask, _equipment.Rules.Snapshot,
                new[] { new CampaignRoleEnergy(CampaignPlayerRole.Host, _resources.Energy.Resources.Energy),
                    new CampaignRoleEnergy(CampaignPlayerRole.Companion, companion) }, _config.CaptureObjectives(),
                _config.CaptureMechanisms(), enemies.ToArray(), _energyCatalog, _resources.World.Snapshot,
                _resources.World.RewardedActors, _config.Transient?.CapturePartRecoveries(), _driver.Mission.Snapshot.IsCompleted);
        }
        /// <summary>Antes de admitir acciones: llegada real, preparación/aplicación y poses verificadas.</summary>
        public bool PrepareArrival(in SimulationStep step)
        {
            if (!_config) return true;
            if (_session.RestorePending || _session.Latest == null)
            {
                if (!_preparingSince.HasValue) _preparingSince = step.Time;
                if (step.Time - _preparingSince.Value > _config.Data.Campaign.NetworkPreparationSeconds)
                    throw new InvalidOperationException("No se pudo preparar la estación a tiempo. Revisa su mundo y sus posiciones seguras.");
            }
            if (!_session.RestorePending)
            {
                if (HealthRecovery != null && !_config.WorldReady(Enemies)) return false;
                if (!_entryCaptured && HealthRecovery != null && _session.Run.Recovery == CampaignRecoveryPhase.Playing)
                {
                    _session.SetLevelEntry(Capture(_session.Rules.Content.FindStart(_config.Level)).Station);
                    _entryCaptured = true;
                }
                if (_session.Latest == null)
                {
                    if (!_config.WorldReady(Enemies)) return false;
                    _session.SetInitialStation(Capture(_session.Rules.Content.FindStart(_config.Level)));
                }
                _preparingSince = null;
                return true;
            }
            if (_driver.Campaign.BlocksGameplay) return false;
            if (!_driver.IsCampaignReady || !_config.WorldReady(Enemies)) return false;
            if (_plan == null)
            {
                var actor = _driver.Interactions.Player; ulong generation = _driver.Interactions.Generation;
                var intent = _driver.Features.Context(new CommandId(actor, checked(step.Tick + 1), generation));
                var restore = new CampaignRestoreRules(_session.Rules, _session.Run.RunId);
                if (!restore.TryPlan(intent, _session.Run, _session.RestoreDocument, actor, generation, actor, generation, _driver.Health?.Snapshot.Maximum ?? 1,
                    out _plan, out string error)) throw new InvalidOperationException(error);
            }
            if (!_driver.Features.PrepareRestore(_plan.Request, out _)) return false;
            _driver.Features.ApplyPreparedRestore();
            _driver.Campaign.ObserveWorldEpoch(_driver.Features.WorldEpoch);
            _driver.Features.ResumeAfterRestore(); _session.Restored(_plan.Request.Run); RecoveryChanged?.Invoke();
            foreach (var station in _config.Stations) station.Bind(_driver.Features.RunId, _driver.Features.WorldEpoch,
                () => _driver.Features.AdmissionOpen && !BlocksGameplay);
            _driver.SetPlayerActive(true); _entryCaptured = true; _plan = null; _preparingSince = null; return true;
        }
        public bool PrepareRestore(in CampaignRestoreRequest request, out string diagnostic)
        {
            diagnostic = "Configuración segura o pose de jugador no disponible.";
            if (_plan == null) return false;
            CampaignSaveProjection.EnergyWorld(_plan.Station, _energyCatalog);
            if (!WeaponInventoryValidation.IsValid(EquipmentSceneConfig.FindFor(gameObject.scene).Catalog, request.Save.Inventory)
                || !_config.PrepareWorld(_plan.Station, Enemies, out diagnostic) || !_driver.CanRestoreBodies()) return false;
            foreach (ulong id in _plan.CandidatePlayerPoses)
            {
                var pose = _config.PoseFor(id);
                if (!_driver.IsRestorePoseFree(pose)) continue;
                _playerPose = pose; diagnostic = ""; return true;
            }
            return false;
        }
        public void ApplyRestore(in CampaignRestoreRequest request)
        {
            _driver.RestoreBodies(); _config.ApplyWorld(_plan.Station, Enemies);
            _progression.RestoreProgression(CampaignSaveProjection.BossMask(_plan.Station, _session.Rules.Content));
            _equipment.RestoreEquipment(request.Save.Inventory);
            _resources.RestoreRoleReserve(_plan.Station.EnergyFor(CampaignPlayerRole.Host),
                _plan.Station.EnergyFor(CampaignPlayerRole.Companion));
            _resources.RestoreResources(_plan.Station.EnergyFor(CampaignPlayerRole.Host), 0,
                CampaignSaveProjection.EnergyWorld(_plan.Station, _energyCatalog),
                Array.ConvertAll(_plan.Station.ConsumedRewards, id => new EntityId(id)), _driver.SimulationTime);
            _driver.RestorePlayer(_playerPose);
            _equipment.RestoreSafeSelection();
        }
        public void EndStep(in SimulationStep step, bool restartAccepted)
        {
            if (!_config) return;
            while (_queue.TryTake(out var result))
            {
                bool replacement = HealthRecovery?.ObserveWritten(result.Document, result.Success) ?? false;
                if (!replacement) _session.Confirm(result.Document, result.Success);
                _status?.Present(result.Message, _session.Run.Lives);
                RecoveryChanged?.Invoke();
            }
            if (HealthRecovery?.Rules.Pending == true)
            {
                double previousUntil = RecoveryUntil;
                bool canLoad = HealthRecovery.CanLoad(step.Time);
                if (previousUntil != RecoveryUntil) RecoveryChanged?.Invoke();
                if (canLoad)
                {
                    if (HealthRecovery.Rules.IsGameOver) RestartAfterGameOver(); else if (!_session.RestorePending) RequestStationRestore();
                }
                return;
            }
            if (!restartAccepted && _driver.Campaign.Snapshot.State == CampaignState.Final)
            { var completed = _session.MarkCompleted(); if (completed != null) _queue.Enqueue(completed); }
            foreach (var station in _config.Stations)
                foreach (var request in station.Drain())
                {
                    if (restartAccepted || BlocksGameplay) continue;
                    var photo = Capture(_session.Rules.Content.FindStation(request.StationId));
                    if (!_session.Rules.CanCapture(request, _session.Run, photo, _driver.Interactions.Player,
                        _driver.Interactions.Generation, _driver.Life.State == PlayerLifeState.Active,
                        _driver.Features.AdmissionOpen, _config.Transient?.GrenadeInFlight ?? false,
                        _config.NexusActive, restartAccepted, out _)) continue;
                    _session.Adopt(photo); _queue.Enqueue(photo);
                }
        }
        /// <summary>B5: persistir cada cambio sin sustituir la foto de estación por el mundo actual.</summary>
        public void PersistRun(CampaignRunSnapshot run) => _queue.Enqueue(_session.UpdateRun(run));
        public bool RequestStationRestore()
        {
            if (!_config || _session.RestorePending || _session.Run.Lives <= 0 || _session.RestoreDocument == null) return false;
            ulong epoch = checked(_driver.Features.WorldEpoch + 1);
            if (!_driver.Campaign.RequestStationLoad(_session.RestoreDocument.Station.Level, epoch)) return false;
            _session.RequestRestore();
            _driver.Features.InvalidateWorld(epoch); _session.EnterEpoch(epoch); return true;
        }
        /// <summary>B5 llama después de persistir GameOver; vuelve a N1 con otra partida y tres vidas.</summary>
        public bool RestartAfterGameOver()
        {
            var fresh = HealthRecovery?.Replacement;
            if (!_config || _session.Run.Recovery != CampaignRecoveryPhase.GameOver || fresh == null || !HealthRecovery.Durable) return false;
            ulong epoch = checked(_driver.Features.WorldEpoch + 1);
            if (!_driver.Campaign.RequestStationLoad(LevelId.N1, epoch, newRun: true, fresh.Station.LaunchRunId)) return false;
            CampaignSaveLaunch.Set(_store, fresh.Revision, fresh);
            _driver.Features.InvalidateWorld(epoch); return true;
        }
        private static CampaignSaveStore _store;
        private void Update() { if (_config) _queue?.Pump(); }
        private void OnDestroy() { if (_config) foreach (var station in _config.Stations) station.Release(); }
    }
}
