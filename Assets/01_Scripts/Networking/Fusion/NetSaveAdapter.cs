using System;
using System.Collections.Generic;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Physics;
using Fracture.UI;
using Fusion;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>El host captura/aplica dentro del conductor; Pump solo despacha E/S en Update.</summary>
    public sealed class NetSaveAdapter : NetworkBehaviour, ICampaignRestoreParticipant
    {
        [Networked] public ulong StationId { get; set; }
        [Networked] public ulong ConfirmedRevision { get; set; }
        [Networked] public ulong NoticeRevision { get; set; }
        [Networked] public NetworkBool WriteSucceeded { get; set; }
        [Networked] public int TeamLives { get; set; }
        [Networked] public CampaignRecoveryPhase Recovery { get; set; }
        [Networked] public NetworkBool RestoreReady { get; set; }
        [Networked] public ulong RecoveryId { get; set; }
        [Networked] public CampaignRecoveryCause RecoveryCause { get; set; }
        [Networked] public float RecoveryUntil { get; set; }
        [Networked] public LevelId RecoveryLevel { get; set; }
        [Networked] public ulong RecoveryStationId { get; set; }
        [Networked] public NetworkBool RecoveryWriteFailed { get; set; }
        public CampaignRecoveryTransaction HealthRecovery { get; private set; }
        public bool FullRestartRequested { get; private set; }
        private bool _entryCaptured;
        public string RecoveryDestination
        {
            get
            {
                if (_config) foreach (var data in _config.Data.Stations) if (data.StationId == RecoveryStationId) return data.StationName;
                return "";
            }
        }
        private bool RequestHealthRestart()
        {
            var campaign = FusionCampaignAdapter.ForRunner(Runner);
            if (BlocksGameplay || _session.Latest == null || campaign == null || campaign.LoadPending) return false;
            FullRestartRequested = true; return true;
        }
        internal bool ResolveHealthRecovery(in SimulationStep step)
        {
            if (!HasStateAuthority || !Runner.IsForward || HealthRecovery == null) return false;
            ObservePlayers(); var states = new List<PlayerLifeState>();
            foreach (var player in _players)
            {
                // ActivePlayers también excluye la desconexión cuyo Despawned esté aún pendiente.
                bool connected = false; foreach (var peer in Runner.ActivePlayers) if (peer == player.Object.InputAuthority) connected = true;
                if (connected && player.CampaignReady && player.GetComponent<NetLife>()) states.Add(player.GetComponent<NetLife>().State);
            }
            bool began = HealthRecovery.Begin(_session, states.ToArray(), FullRestartRequested, _config.Level,
                FusionCampaignAdapter.ForRunner(Runner).LoadPending, step.Time, PersistRun, _queue.Enqueue);
            FullRestartRequested = false;
            if (began) { FusionSessionGateway.Active.CloseAdmission(); Publish(); }
            return HealthRecovery.Rules.Pending;
        }
        private NetMissionState _owner;
        private CampaignSaveSceneConfig _config;
        private CampaignSaveSession _session;
        public bool HasLocalSaveSession => _session != null;
        /// <summary>Diagnóstico B8: último motivo por el que la restauración del host sigue esperando.</summary>
        public string ArrivalBlocker { get; private set; }
        private bool Wait(string reason) { ArrivalBlocker = reason; return false; }
        private CampaignSaveQueue _queue;
        private CampaignRestorePlan _plan;
        private EnergyObjectDefinition[] _energyCatalog;
        private readonly List<NetworkObject> _objects = new List<NetworkObject>();
        private readonly List<NetPlayer> _players = new List<NetPlayer>();
        private readonly Dictionary<NetPlayer, Pose> _poses = new Dictionary<NetPlayer, Pose>();
        private ulong _shownNotice = ulong.MaxValue;
        private int _shownLives = -1;
        private ulong _restoredAnchor;
        public bool HasRestoredAnchor => _restoredAnchor != 0;
        /// <summary>La entrada tardía usa el ancla aplicada, nunca la última estación meramente guardada.</summary>
        internal bool TrySelectRestoredSpawn(int playerId, out Pose pose)
        {
            pose = default;
            return HasRestoredAnchor && !BlocksGameplay && NetSpawnSelection.TrySelect(
                _config.CapturePlayerPoses(_restoredAnchor), (playerId - 1) & 1, NetSpawnSelection.IsFree, out pose);
        }
        public event Action<string, int> StatusChanged;
        public event Action RecoveryChanged;
        public CampaignSaveSession Session => _session;
        public Func<bool> FullRestartHandler { get; set; }
        public bool RequestFullRestart()
        {
            if (!_owner || !HasStateAuthority || !Runner.IsForward) return false;
            return FullRestartHandler != null ? FullRestartHandler()
                : !_owner.Features.Profile.Uses(CampaignSystems.Health) && RequestStationRestore();
        }
        public string RestoreId => "B4.Station";
        public bool BlocksGameplay => _owner && _owner.Features != null
            && _owner.Features.Profile.Uses(CampaignSystems.ManualSaves) && (!RestoreReady || Recovery != CampaignRecoveryPhase.Playing);
        internal void Initialize(NetMissionState owner)
        {
            if (_owner) return;
            _owner = owner; var scene = NetMissionWorld.Instance.gameObject.scene;
            _config = CampaignSaveSceneConfig.FindFor(scene);
            if (!_config) throw new ArgumentException("Falta CampaignSaveSceneConfig para ManualSaves.");
            _config.Validate(owner.Features.Profile);
            if (_config.Mission != NetMissionWorld.Instance.Director) throw new ArgumentException("ManualSaves usa otro director de misión.");
            _energyCatalog = EnergySceneConfig.FindFor(scene).Catalog.Capture();
            if (!HasStateAuthority) return; // El cliente nunca crea un almacén ni una cola local.
            var campaign = FusionCampaignAdapter.ForRunner(Runner);
            if (campaign == null || !campaign.IsActive) throw new ArgumentException("ManualSaves requiere campaña del anfitrión.");
            _session = campaign.GetSaveSession(_config, owner.Features.Profile, owner.Features.WorldEpoch);
            var settings = EnergySceneConfig.FindFor(scene).Settings;
            if (_session.Rules.Content.MaxEnergy != settings.Capacity || _session.Rules.Content.InitialEnergy != settings.Initial)
                throw new ArgumentException("Balance de guardado distinto a B2.");
            _queue = campaign.SaveQueue; _session.EnterEpoch(owner.Features.WorldEpoch);
            if (owner.Features.Profile.Uses(CampaignSystems.Health))
            {
                if (_session.Rules.Content.MaxLives != 3) throw new ArgumentException("Health requiere tres vidas iniciales.");
                if (_config.Data.Campaign.RestartDuringCountdown != RestartDuringCountdown.RestartsLevel)
                    throw new ArgumentException("Health requiere prioridad de R durante el aviso de victoria.");
                HealthRecovery = new CampaignRecoveryTransaction(owner.HealthConfig.Settings.GameOverSeconds);
                FullRestartHandler = RequestHealthRestart;
            }
            owner.Features.RegisterRestoreParticipant(this);
            foreach (var station in _config.Stations) station.Bind(owner.Features.RunId, owner.Features.WorldEpoch,
                () => owner.Features.AdmissionOpen && !BlocksGameplay);
            RestoreReady = false; Publish();
        }
        private void ObservePlayers()
        {
            _players.Clear();
            foreach (var player in NetPlayer.All)
                if (player && player.Runner == Runner && player.Object && player.Object.IsValid) _players.Add(player);
            _players.Sort((a, b) => (a.Object.InputAuthority == Runner.LocalPlayer ? 0 : 1)
                .CompareTo(b.Object.InputAuthority == Runner.LocalPlayer ? 0 : 1));
        }
        private ICampaignEnemyRestore[] Enemies()
        {
            var result = new List<ICampaignEnemyRestore>();
            foreach (var e in NetSentinel.All) if (e && e.GetComponent<NetSentinel>().Runner == Runner) result.Add(e);
            return result.ToArray();
        }
        private ManipulableBody[] Bodies()
        {
            _objects.Clear(); Runner.GetAllNetworkObjects(_objects); var result = new List<ManipulableBody>();
            foreach (var obj in _objects)
                if (obj && obj.IsValid && obj.HasStateAuthority && obj.GetComponent<NetManipulableBody>()
                    && !obj.GetComponent<SentinelController>()) result.Add(obj.GetComponent<ManipulableBody>());
            return result.ToArray();
        }
        internal bool PrepareArrival(in SimulationStep step)
        {
            if (!_owner || !HasStateAuthority || !Runner.IsForward) return true;
            if (!_session.RestorePending)
            {
                if (HealthRecovery != null && !_config.WorldReady(Enemies())) return Wait("EntryEnemies");
                if (!_entryCaptured && HealthRecovery != null && _session.Run.Recovery == CampaignRecoveryPhase.Playing)
                {
                    _session.SetLevelEntry(Capture(_session.Rules.Content.FindStart(_config.Level)).Station);
                    _entryCaptured = true;
                }
                if (_session.Latest == null)
                {
                    if (!_config.WorldReady(Enemies())) return Wait("InitialEnemies");
                    _session.SetInitialStation(Capture(_session.Rules.Content.FindStart(_config.Level)));
                }
                if (HealthRecovery != null && _restoredAnchor == 0 && _session.Run.Recovery == CampaignRecoveryPhase.Playing)
                    _restoredAnchor = _session.Rules.Content.FindStart(_config.Level).StationId;
                RestoreReady = true;
                return true;
            }
            if (FusionCampaignAdapter.ForRunner(Runner).LoadPending) return Wait("LoadPending");
            ObservePlayers();
            var campaign = FusionCampaignAdapter.ForRunner(Runner);
            if (!campaign.SceneMechanicsReady) return Wait("SceneMechanics");
            if (!FusionSessionGateway.Active.WorldReady) return Wait("GatewayWorld");
            if (_players.Count == 0 || _players[0].Object.InputAuthority != Runner.LocalPlayer) return Wait("HostPlayer");
            if (!_config.WorldReady(Enemies())) return Wait("Enemies");
            foreach (var p in _players)
                if (!p.GetComponent<NetLife>() || !p.GetComponent<NetLife>().IsHostInitialized
                    || !_owner.Features.TryGetResources(PlayerIdFor(p), out _)) return Wait("PlayerResources");
            if (_plan == null)
            {
                var host = _players[0]; var abilities = host.GetComponent<NetAbilities>();
                var actor = PlayerIdFor(host); ulong generation = abilities.InteractionGeneration;
                var intent = _owner.Features.Context(new CommandId(actor, checked(step.Tick + 1), generation));
                var restore = new CampaignRestoreRules(_session.Rules, _session.Run.RunId);
                var companion = _players.Count > 1 ? _players[1] : null;
                if (!restore.TryPlan(intent, _session.Run, _session.RestoreDocument, actor, generation, actor, generation, _owner.HealthConfig ? _owner.HealthConfig.Settings.Maximum : 1,
                    out _plan, out string error, companion ? PlayerIdFor(companion) : default,
                    companion ? companion.GetComponent<NetAbilities>().InteractionGeneration : 0))
                    throw new InvalidOperationException(error);
            }
            if (!_owner.Features.PrepareRestore(_plan.Request, out string prepareError)) return Wait("PrepareRestore:" + prepareError);
            ArrivalBlocker = null;
            _owner.Features.ApplyPreparedRestore();
            campaign.ObserveWorldEpoch(_owner.Features.WorldEpoch);
            _session.Restored(_plan.Request.Run);
            _owner.WorldEpoch = _owner.Features.WorldEpoch; ++_owner.FeatureRevision;
            _owner.Features.ResumeAfterRestore(); RestoreReady = true;
            foreach (var station in _config.Stations) station.Bind(_owner.RunId, _owner.WorldEpoch,
                () => _owner.Features.AdmissionOpen && !BlocksGameplay);
            _entryCaptured = true; _plan = null; Publish(); return true;
        }
        private static PlayerId PlayerIdFor(NetPlayer player) => new PlayerId(checked((ulong)player.Object.InputAuthority.PlayerId));
        public bool PrepareRestore(in CampaignRestoreRequest request, out string diagnostic)
        {
            diagnostic = "Faltan participantes o poses seguras de restauración.";
            if (_plan == null) return false;
            CampaignSaveProjection.EnergyWorld(_plan.Station, _energyCatalog);
            if (!WeaponInventoryValidation.IsValid(_owner.Equipment.Catalog, request.Save.Inventory)
                || !_config.PrepareWorld(_plan.Station, Enemies(), out diagnostic)) return false;
            foreach (var body in Bodies()) if (!body.CanRestoreCanonical) return false;
            _poses.Clear();
            foreach (var player in _players)
            {
                bool found = false;
                foreach (ulong poseId in _plan.CandidatePlayerPoses)
                {
                    Pose pose = _config.PoseFor(poseId);
                    if (!NetSpawnSelection.IsFreeForPlayer(pose, player.transform)) continue;
                    bool overlap = false;
                    foreach (var other in _poses.Values)
                        if (CampaignPoseRules.Overlap(other.position, pose.position)) overlap = true;
                    if (overlap) continue;
                    _poses.Add(player, pose); found = true; break;
                }
                if (!found) return false;
            }
            diagnostic = ""; return true;
        }
        public void ApplyRestore(in CampaignRestoreRequest request)
        {
            if (_owner.HealthConfig) FusionCampaignAdapter.ForRunner(Runner).Health.RestoreRoles(_owner.HealthConfig.Settings.Maximum);
            foreach (var body in Bodies()) body.RestoreCanonical();
            _config.ApplyWorld(_plan.Station, Enemies());
            foreach (var body in NetMagnetismBody.All)
                if (body && body.Runner == Runner && body.HasStateAuthority) body.Publish(body.Body.Polarity, body.Body.IsLatched);
            _owner.Progression.RestoreProgression(CampaignSaveProjection.BossMask(_plan.Station, _session.Rules.Content));
            _owner.Equipment.RestoreEquipment(request.Save.Inventory);
            _owner.Resources.RestoreRoleReserve(_plan.Station.EnergyFor(CampaignPlayerRole.Host),
                _plan.Station.EnergyFor(CampaignPlayerRole.Companion));
            double now = (double)Runner.Tick.Raw * Runner.DeltaTime;
            foreach (var pair in _poses)
            {
                _owner.Resources.RestorePersonal(PlayerIdFor(pair.Key), _plan.Station.EnergyFor(pair.Key.Object.InputAuthority == Runner.LocalPlayer
                    ? CampaignPlayerRole.Host : CampaignPlayerRole.Companion), 0, now);
                pair.Key.GetComponent<NetLife>().RestorePlayer(pair.Value, now);
            }
            _owner.Resources.RestoreWorld(CampaignSaveProjection.EnergyWorld(_plan.Station, _energyCatalog),
                Array.ConvertAll(_plan.Station.ConsumedRewards, id => new EntityId(id)));
            _restoredAnchor = _plan.Station.StationId;
            _owner.Equipment.PublishRestoredPlayers(_players); _owner.Resources.PublishRestoredResources();
        }
        private CampaignSaveDocument Capture(CampaignSafeRestoreProfile profile)
        {
            var enemies = new List<ulong>(); foreach (var e in Enemies()) if (e.IsPersistentlyNeutralized) enemies.Add(e.PersistentEnemyId.Value);
            return CampaignSaveProjection.Capture(_session, profile, _owner.Features.Permissions, _owner.DefeatedBossMask,
                _owner.Equipment.Snapshot, _owner.Resources.CaptureRoleEnergy(), _config.CaptureObjectives(),
                _config.CaptureMechanisms(), enemies.ToArray(), _energyCatalog, _owner.Resources.World.Snapshot,
                _owner.Resources.World.RewardedActors, _config.Transient?.CapturePartRecoveries(), _owner.Completed);
        }
        internal void EndStep(in SimulationStep step, bool restartAccepted)
        {
            if (!_owner || !HasStateAuthority || !Runner.IsForward) return;
            while (_queue.TryTake(out var result))
            {
                bool replacement = HealthRecovery?.ObserveWritten(result.Document, result.Success) ?? false;
                if (!replacement) _session.Confirm(result.Document, result.Success);
            }
            if (HealthRecovery?.Rules.Pending == true)
            {
                if (HealthRecovery.CanLoad(step.Time))
                {
                    if (HealthRecovery.Rules.IsGameOver) RestartAfterGameOver(); else if (!_session.RestorePending) RequestStationRestore();
                }
                Publish(); return;
            }
            if (!restartAccepted && _config.Level == LevelId.N3 && _owner.Completed)
            { var completed = _session.MarkCompleted(); if (completed != null) _queue.Enqueue(completed); }
            ObservePlayers(); var present = Array.ConvertAll(_players.ToArray(), p => PlayerIdFor(p));
            foreach (var station in _config.Stations) station.ForgetAbsent(present);
            foreach (var station in _config.Stations)
                foreach (var request in station.Drain())
                {
                    if (restartAccepted || BlocksGameplay) continue;
                    NetPlayer actor = null; foreach (var p in NetPlayer.All) if (p && p.Runner == Runner && PlayerIdFor(p) == request.Command.Player) actor = p;
                    if (!actor) continue;
                    var photo = Capture(_session.Rules.Content.FindStation(request.StationId));
                    if (!_session.Rules.CanCapture(request, _session.Run, photo, PlayerIdFor(actor), actor.GetComponent<NetAbilities>().InteractionGeneration,
                        actor.CampaignReady && !actor.GetComponent<NetLife>().IsDowned, _owner.Features.AdmissionOpen,
                        _config.Transient?.GrenadeInFlight ?? false, _config.NexusActive, restartAccepted, out _)) continue;
                    _session.Adopt(photo); _queue.Enqueue(photo);
                }
            Publish();
        }
        public void PersistRun(CampaignRunSnapshot run)
        {
            if (!HasStateAuthority || !Runner.IsForward) throw new InvalidOperationException("Solo el host persiste vidas.");
            _queue.Enqueue(_session.UpdateRun(run)); Publish();
        }
        public bool RequestStationRestore()
        {
            if (!HasStateAuthority || !Runner.IsForward || _session.RestorePending || _session.Run.Lives <= 0 || _session.RestoreDocument == null) return false;
            ulong epoch = checked(_owner.Features.WorldEpoch + 1);
            if (!FusionCampaignAdapter.ForRunner(Runner).RequestStationLoad(_session.RestoreDocument.Station.Level, epoch)) return false;
            _session.RequestRestore(); RestoreReady = false;
            _owner.Features.InvalidateWorld(epoch); _session.EnterEpoch(epoch); return true;
        }
        public bool RestartAfterGameOver()
        {
            var fresh = HealthRecovery?.Replacement;
            if (!HasStateAuthority || !Runner.IsForward || _session.Run.Recovery != CampaignRecoveryPhase.GameOver
                || fresh == null || !HealthRecovery.Durable) return false;
            ulong epoch = checked(_owner.Features.WorldEpoch + 1);
            var campaign = FusionCampaignAdapter.ForRunner(Runner);
            if (!campaign.RequestStationLoad(LevelId.N1, epoch, newRun: true, fresh.Station.LaunchRunId)) return false;
            campaign.ResumeNewCampaign(fresh);
            RestoreReady = false; _owner.Features.InvalidateWorld(epoch); return true;
        }
        private void Publish()
        {
            StationId = _session.ConfirmedStation; ConfirmedRevision = _session.ConfirmedRevision;
            NoticeRevision = _session.NoticeRevision; WriteSucceeded = _session.LastWriteSucceeded;
            TeamLives = _session.Run.Lives; Recovery = _session.Run.Recovery;
            RecoveryId = HealthRecovery?.Rules.RecoveryId ?? 0;
            RecoveryCause = HealthRecovery?.Rules.Cause ?? CampaignRecoveryCause.None;
            RecoveryUntil = (float)(HealthRecovery?.Rules.Until ?? 0);
            RecoveryLevel = _session.RestoreDocument?.Station.Level ?? LevelId.None;
            RecoveryStationId = _session.RestoreDocument?.Station.StationId ?? 0;
            RecoveryWriteFailed = HealthRecovery?.WriteFailed ?? false;
        }
        public void Subscribe(Action<string, int> listener)
        { StatusChanged += listener; listener?.Invoke(Message, TeamLives); }
        public void Unsubscribe(Action<string, int> listener) => StatusChanged -= listener;
        private string Message
        {
            get
            {
                if (NoticeRevision == 0) return "";
                if (!WriteSucceeded) return "No se pudo guardar";
                if (_config) foreach (var station in _config.Data.Stations)
                    if (station.StationId == StationId) return "Guardado — " + station.StationName;
                return "Guardado";
            }
        }
        public override void Render()
        {
            if (!_owner) return;
            if (_shownRecovery != RecoveryId || _shownRecoveryPhase != Recovery || _shownRecoveryFailed != (bool)RecoveryWriteFailed
                || _shownRecoveryUntil != RecoveryUntil || _shownLives != TeamLives)
            {
                _shownRecovery = RecoveryId; _shownRecoveryPhase = Recovery; _shownRecoveryFailed = RecoveryWriteFailed;
                _shownRecoveryUntil = RecoveryUntil; RecoveryChanged?.Invoke();
            }
            if (_shownNotice == NoticeRevision && _shownLives == TeamLives) return;
            _shownNotice = NoticeRevision; _shownLives = TeamLives; StatusChanged?.Invoke(Message, TeamLives);
        }
        private ulong _shownRecovery;
        private CampaignRecoveryPhase _shownRecoveryPhase;
        private bool _shownRecoveryFailed;
        private float _shownRecoveryUntil;
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (_config && hasState) foreach (var station in _config.Stations) station.Release();
            _owner = null;
        }
    }
}
