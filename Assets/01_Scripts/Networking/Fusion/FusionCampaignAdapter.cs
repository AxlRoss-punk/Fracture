using System;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.UI;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Coordinación de campaña de una sala. La simulación decide; Update carga y guarda.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(FusionSessionGateway), typeof(SessionDebugMenu))]
    public sealed class FusionCampaignAdapter : MonoBehaviour
    {
        [SerializeField] private CampaignData _campaignData;
        [SerializeField] private LevelId _levelId = LevelId.N1;
        [SerializeField] private NetworkObject _statePrefab;
        [SerializeField] private string _qaProgressKey;
        private FusionSessionGateway _gateway;
        private NetworkRunner _runner;
        private NetCampaignState _state;
        private CampaignFlow _flow;
        private CampaignLoadCycle _cycle;
        private CampaignProgress _progress;
        private CampaignProgressStore _progressStore;
        private string _qaFingerprint;
        private CampaignLaunchContext _initial, _savedArrival;
        private bool _requested, _sceneBound, _hostArrivalPending, _restart, _failed;
        private ulong _restartTick;
        private string _boundPath;
        private double _preparingSince;
        private TMP_Text _loading;
        private CampaignSaveSession _saveSession;
        private CampaignSaveStore _saveStore;
        private CampaignSaveDocument _resumeSave;
        private ulong _saveRevision;
        private bool _manualSaves;
        internal CampaignSaveQueue SaveQueue { get; private set; }
        internal CampaignSaveSession GetSaveSession(CampaignSaveSceneConfig config, CampaignFeatureProfile profile, ulong epoch)
        {
            if (!_runner.IsServer) throw new InvalidOperationException("El cliente no crea sesiones de almacenamiento.");
            if (config.Data.Campaign != _campaignData) throw new ArgumentException("El guardado no usa el catálogo de la sala.");
            if (_saveSession != null && _saveSession.Rules.Content.ProfileSignature != profile.Signature)
                throw new ArgumentException("El perfil de guardado cambió entre niveles.");
            var arrival = _cycle != null && _cycle.IsLoading ? _cycle.Pending.Arrival : _cycle?.Current ?? _initial;
            if (_saveSession != null && _saveSession.LaunchRunId == arrival.RunId) return _saveSession;
            if (_saveStore == null) throw new ArgumentException("Falta el almacén de campaña del anfitrión.");
            _saveSession = new CampaignSaveSession(new CampaignSaveRules(config.Data.CreateContent(profile)),
                arrival.RunId, epoch, Math.Max(_saveRevision, CampaignSaveQueue.ReservedRevision), _resumeSave);
            _resumeSave = null;
            SaveQueue = new CampaignSaveQueue(_saveStore); return _saveSession;
        }
        internal bool LoadPending => _flow != null && _flow.Snapshot.State == CampaignState.Loading;
        internal void ObserveWorldEpoch(ulong epoch)
        { _flow?.ObserveWorldEpoch(epoch); _cycle?.ObserveWorldEpoch(epoch); }
        internal bool RequestStationLoad(LevelId level, ulong epoch, bool newRun = false, Guid newRunId = default)
        {
            if (_flow == null || !_runner.IsServer || !_flow.RequestStationLoad(level, epoch, l => SceneIndex(l) >= 0, newRun, newRunId)) return false;
            _state?.Publish(_flow.Snapshot, false); _gateway.CloseAdmission(); NetWindWorld.CloseForRunner(_runner); return true;
        }
        internal void ResumeNewCampaign(CampaignSaveDocument document)
        { _resumeSave = document; _saveRevision = document.Revision; }
        public CampaignData Data => _campaignData;
        internal BossProgressionCarry BossProgression { get; private set; } = new BossProgressionCarry();
        internal Fracture.Gameplay.EnergyCarry EnergyResources { get; } = new Fracture.Gameplay.EnergyCarry();
        internal Fracture.Gameplay.EquipmentCarry Equipment { get; } = new Fracture.Gameplay.EquipmentCarry();
        internal Fracture.Gameplay.PlayerHealthCarry Health { get; } = new Fracture.Gameplay.PlayerHealthCarry();
        public LevelId SceneLevel => _levelId;
        public bool IsActive => _requested && _runner != null;
        public CampaignSnapshot Snapshot { get; private set; }
        internal ulong ActionRunId => _flow != null ? CampaignActionContext.RunKey(_cycle != null && _cycle.IsLoading
            ? _cycle.Pending.Arrival.RunId : _flow.Snapshot.RunId) : 0;
        public string ProgressMessage => _progress?.Message ?? string.Empty;
        public event Action<CampaignSnapshot> SnapshotChanged;
        public static FusionCampaignAdapter ForRunner(NetworkRunner runner)
        {
            var owner = FusionSessionGateway.Active;
            return owner != null && owner.Runner == runner ? owner.Campaign : null;
        }

        public static int SceneIndex(CampaignLevel level)
        {
            if (!level.Enabled || string.IsNullOrWhiteSpace(level.ScenePath)) return -1;
            int index = SceneUtility.GetBuildIndexByScenePath(level.ScenePath);
            return index >= 0 && SceneUtility.GetScenePathByBuildIndex(index) == level.ScenePath
                && Application.CanStreamedLevelBeLoaded(index) ? index : -1;
        }
        internal bool Begin(FusionSessionGateway gateway, NetworkRunner runner, SessionRole role)
        {
            _gateway = gateway; _runner = runner;
            _initial = CampaignLaunch.Pending;
            CampaignLaunch.Clear();
            _requested = _initial.IsValid;
            if (!_requested) return true; // bancos y rutas QA anteriores conservan su composición
            if (!_campaignData || !_campaignData.IsValid || !_statePrefab
                || !_statePrefab.GetComponent<NetCampaignState>()
                || _initial.CampaignId != _campaignData.CampaignId
                || string.IsNullOrWhiteSpace(_campaignData.NetworkContentVersion)
                || !float.IsFinite(_campaignData.NetworkPreparationSeconds) || _campaignData.NetworkPreparationSeconds <= 0)
                return false;
            if (!Fracture.Gameplay.CampaignFeatureSceneConfig.TryResolve(gameObject.scene, out _, out var featureProfile, out _)) return false;
            _manualSaves = featureProfile.Uses(CampaignSystems.ManualSaves);
            if (!_manualSaves)
            {
                _progressStore = CampaignProgressStore.ForCampaign(_qaProgressKey);
                _progress = new CampaignProgress(_campaignData, _progressStore);
            }
            else if (role == SessionRole.Host)
            {
                _saveStore = CampaignSaveLaunch.Store; _saveRevision = CampaignSaveLaunch.StorageRevision;
                _resumeSave = CampaignSaveLaunch.Resume;
            }
            CampaignSaveLaunch.Clear();
            if (role == SessionRole.Host)
            {
                if (_initial.Level != _levelId || SceneIndex(Level(_levelId)) < 0) return false;
                _cycle = new CampaignLoadCycle(_initial);
                _flow = new CampaignFlow(_campaignData, _initial);
            }
            _preparingSince = Time.realtimeSinceStartupAsDouble;
            BuildLoadingNotice();
            return true;
        }
        private CampaignLevel Level(LevelId id)
        {
            int index = _campaignData != null ? _campaignData.IndexOf(id) : -1;
            return index >= 0 ? _campaignData.GetLevel(index) : default;
        }
        internal ulong SpawnEpoch => _cycle != null
            ? (_cycle.IsLoading ? _cycle.Pending.Arrival.Epoch : _cycle.Current.Epoch) : _state != null ? _state.Epoch : 0;
        internal bool SceneMechanicsReady
        {
            get
            {
                var layout = NetPhysicsWorld.Instance != null ? NetPhysicsWorld.Instance.Layout : null;
                if (!_sceneBound || layout == null || layout.gameObject.scene.path != _boundPath) return false;
                var config = Fracture.Physics.MagnetismSceneConfig.FindFor(layout.gameObject.scene);
                var magnetism = NetMagnetismWorld.ForRunner(_runner);
                if (config != null && (!config.IsConfigured || magnetism == null || magnetism.ConfigScene != layout.gameObject.scene)) return false;
                var windConfig = Fracture.Physics.WindSceneConfig.FindFor(layout.gameObject.scene);
                var wind = NetWindWorld.ForRunner(_runner);
                return windConfig == null || (wind != null && wind.ConfigScene == layout.gameObject.scene);
            }
        }
        internal bool CanAcceptPlayers => !IsActive || (_state != null && !_failed && CampaignReadiness.CanAccept(
            _state.Phase, _sceneBound, !_hostArrivalPending && _gateway.WorldReady
                && _gateway.LocalAvatar != null && _gateway.LocalAvatar.CampaignReady,
            NetMissionWorld.Instance != null && NetMissionWorld.Instance.CanAcceptPlayers)
            && !(_saveSession?.RestorePending ?? false)
            && (!NetMissionState.Current || !NetMissionState.Current.Saves || !NetMissionState.Current.Saves.BlocksGameplay));
        internal void Attach(NetCampaignState state) { if (IsActive && state.Runner == _runner) _state = state; }
        internal void SceneLoadStarted()
        {
            if (!IsActive) return;
            _sceneBound = false;
            _preparingSince = Time.realtimeSinceStartupAsDouble;
        }
        internal bool BindScene(FusionCampaignAdapter binding, string path)
        {
            if (!IsActive) return true;
            if (binding == null || binding.Data != _campaignData || Level(binding.SceneLevel).ScenePath != path) return false;
            if (_runner.IsServer && (_cycle.IsLoading ? _cycle.Pending.Target.Id : _cycle.Current.Level) != binding.SceneLevel) return false;
            _boundPath = path; _sceneBound = true; _hostArrivalPending = _runner.IsServer;
            return true;
        }
        internal bool CanBindPath(string path)
        {
            if (_runner.IsServer) return path == (_cycle.IsLoading ? _cycle.Pending.Target : Level(_cycle.Current.Level)).ScenePath;
            if (_state == null || _state.Epoch == 0) return true;
            return path == Level(_state.Phase == CampaignState.Loading ? _state.TargetLevel : _state.CurrentLevel).ScenePath;
        }
        internal void EnsureState()
        {
            if (!IsActive || !_runner.IsServer || !_sceneBound || _state != null) return;
            try { _runner.Spawn(_statePrefab, Vector3.zero, Quaternion.identity); }
            catch (Exception) { Fail("No se pudo crear el estado de campaña. Revisa los prefabs de la sala."); }
        }
        /// <summary>Reintento explícito de presentación; nunca invocar desde FixedUpdateNetwork.</summary>
        public bool RetryProgressSave() => _progress != null && _progress.Flush();

        // Se llama únicamente en avance del host. La llegada no depende de que termine el cliente.
        internal void HostTick(NetCampaignState state)
        {
            if (!IsActive || _failed || _flow == null) return;
            if (_hostArrivalPending && _gateway.WorldReady && _gateway.HasLocalAvatar)
            {
                if (_cycle.IsLoading)
                {
                    if (!_cycle.Arrive(_cycle.Pending.Arrival, _boundPath, true)) return;
                    _flow.Close(); _flow = new CampaignFlow(_campaignData, _cycle.Current);
                }
                _hostArrivalPending = false;
            }
            state.Publish(_flow.Snapshot, _initial.WritesProgress);
        }
        internal bool RestartPending(ulong tick) => _restart && _restartTick == tick;
        internal bool RequestRestart(in SimulationStep step)
        {
            if (!IsActive) return false;
            if (_runner.IsResimulation) return true;
            if (_flow != null && _flow.Snapshot.CanRestart && _flow.Snapshot.State != CampaignState.Loading)
            {
                var mission = NetMissionState.Current;
                if (mission && mission.Runner == _runner && mission.Features != null
                    && mission.Features.Profile.Uses(CampaignSystems.Health))
                    return mission.Saves && mission.Saves.RequestFullRestart();
                _restart = true; _restartTick = step.Tick;
                if (mission && mission.Runner == _runner && mission.Saves) mission.Saves.RequestFullRestart();
            }
            return true; // una política que ignora R tampoco debe ejecutar el reinicio anterior
        }
        internal void EndMissionTick(in SimulationStep step, bool completed)
        {
            if (!IsActive || _failed || _flow == null || _state == null || _hostArrivalPending) return;
            _flow.Step(step, completed, _restart && _restartTick == step.Tick, level => SceneIndex(level) >= 0);
            _restart = false;
            _state.Publish(_flow.Snapshot, _initial.WritesProgress);
            if (_flow.Snapshot.State == CampaignState.Loading) NetWindWorld.CloseForRunner(_runner);
        }
        internal bool MatchesReady(NetPlayer player, in NetPlayerInput input)
        {
            if (!IsActive) return true;
            return _sceneBound && !_hostArrivalPending && _state != null && CampaignReadiness.CanConfirmArrival(_state.Phase)
                && input.CampaignReady && player.GetComponent<NetLife>() != null
                && player.GetComponent<NetLife>().IsHostInitialized && player.GetComponent<NetAbilities>() != null
                && player.GetComponent<NetAbilities>().IsHostInitialized
                && CampaignReadiness.MatchesArrival(_state.CurrentLevel, _state.Epoch, _state.TransitionId,
                    input.CampaignLevel, input.CampaignEpoch, input.CampaignOperation, player.CampaignEpoch);
        }
        internal bool CanConfirmLocal(NetPlayer player)
        {
            if (!IsActive || !SceneMechanicsReady || _state == null || !_state.Object.IsValid || !player) return false;
            NetMissionState mission = NetMissionState.Current;
            return CampaignReadiness.CanConfirmArrival(_state.Phase) && _boundPath == Level(_state.CurrentLevel).ScenePath
                && mission != null && mission.Runner == _runner && mission.CampaignEpoch == _state.Epoch
                && player.Runner == _runner && player.CampaignEpoch == _state.Epoch;
        }
        internal void StampInput(ref NetPlayerInput input, NetPlayer player)
        {
            if (!IsActive || _state == null) return;
            input.CampaignEpoch = _state.Epoch; input.CampaignOperation = _state.TransitionId;
            input.CampaignLevel = _state.CurrentLevel; input.CampaignReady = CanConfirmLocal(player);
        }

        internal void Pump()
        {
            CampaignSaveQueue.PumpAll();
            if (!IsActive || _failed || !_runner.IsRunning) return;
            EnsureState();
            // Fail puede cerrar sincrónicamente y End libera el runner durante EnsureState.
            if (!IsActive || _failed || !_runner.IsRunning) return;
            if (_runner.IsServer && _flow != null && _flow.TryTakeLoadRequest(level => SceneIndex(level) >= 0, out var load))
            {
                if (!_cycle.Begin(load) || !_cycle.TryDispatch(SceneIndex, out int index) || !_runner.IsSceneAuthority)
                { Fail("No se pudo preparar el nivel de campaña."); return; }
                _gateway.CloseAdmission();
                _gateway.RetireScene();
                _preparingSince = Time.realtimeSinceStartupAsDouble;
                DispatchLoad(index, load.Arrival);
            }
            if (_state != null && Guid.TryParse(_state.RunId.ToString(), out Guid run) && run != Guid.Empty)
            {
                Snapshot = new CampaignSnapshot(_state.Phase, Level(_state.CurrentLevel), Level(_state.TargetLevel),
                    run, _state.Epoch, _state.TransitionId, _state.DeadlineTick * (double)_runner.DeltaTime,
                    _state.CanRestart, _state.Message.ToString());
                NetPlayer local = _gateway.LocalAvatar;
                if (CanConfirmLocal(local) && local.CampaignReady)
                {
                    var arrival = new CampaignLaunchContext(run, _campaignData.CampaignId, _state.CurrentLevel,
                        _state.Epoch, _state.TransitionId, _state.WritesProgress, true);
                    if (_progress != null && !_savedArrival.Equals(arrival))
                    {
                        _savedArrival = arrival;
                        _progress.RecordArrival(arrival, true);
                        bool saved = _progress.Flush();
                        TraceQa("save", saved: saved);
                    }
                }
                if (CampaignQaCommandLine.Current.IsValid)
                {
                    string fingerprint = Snapshot.RunId + ":" + Snapshot.Current.Id + ":" + Snapshot.State
                        + ":" + Snapshot.Epoch + ":" + Snapshot.OperationId + ":" + QaPlayers()
                        + ":" + (CanConfirmLocal(local) && local.CampaignReady);
                    if (_qaFingerprint != fingerprint) { _qaFingerprint = fingerprint; TraceQa("state"); }
                }
                SnapshotChanged?.Invoke(Snapshot);
            }
            bool preparing = !_sceneBound || _state == null || _hostArrivalPending
                || _state.Phase == CampaignState.Loading || _gateway.LocalAvatar == null
                || !_gateway.LocalAvatar.CampaignReady
                || (NetMissionState.Current && NetMissionState.Current.Runner == _runner
                    && NetMissionState.Current.Saves && NetMissionState.Current.Saves.BlocksGameplay);
            if (!preparing) _preparingSince = Time.realtimeSinceStartupAsDouble;
            else if (Time.realtimeSinceStartupAsDouble - _preparingSince > _campaignData.NetworkPreparationSeconds)
            { Fail("No se pudo preparar el nivel a tiempo. Has vuelto al menú."); return; }
            if (_loading != null)
            {
                _loading.transform.parent.gameObject.SetActive(preparing);
                _loading.text = Snapshot.IsValid && Snapshot.State == CampaignState.Loading
                    ? CampaignPresentation.Format(Snapshot, _runner.Tick.Raw * (double)_runner.DeltaTime)
                    : "Preparando nivel… — F10: menú";
            }
        }
        private async void DispatchLoad(int index, CampaignLaunchContext arrival)
        {
            NetworkRunner runner = _runner;
            TraceQa("load", target: arrival.Level.ToString());
            try { await runner.LoadScene(SceneRef.FromIndex(index), LoadSceneMode.Single); }
            catch (Exception)
            {
                if (IsActive && _runner == runner && _cycle.IsLoading && _cycle.Pending.Arrival.Equals(arrival))
                    Fail("No se pudo cargar el nivel. Has vuelto al menú.");
            }
        }
        internal void Fail(string message)
        {
            if (_failed) return;
            _failed = true;
            TraceQa("failure");
            SessionLaunch.SetNotice(message);
            _gateway.GetComponent<SessionDebugMenu>()?.ReturnToMenu();
        }
        internal void End()
        {
            _saveSession = null; _saveStore = null; _resumeSave = null; SaveQueue = null;
            _progress = null; _progressStore = null; _saveRevision = 0; _manualSaves = false;
            BossProgression = new BossProgressionCarry();
            _flow?.Close(); _cycle?.Close();
            _requested = false; _runner = null; _state = null; _flow = null; _cycle = null;
            _sceneBound = _hostArrivalPending = _restart = _failed = false;
            _savedArrival = default; Snapshot = default;
            _qaFingerprint = null;
            if (_loading != null) Destroy(_loading.transform.parent.gameObject);
            _loading = null;
        }

        // Solo con CLI de campaña QA. Identidades locales se comparan antes/después, nunca entre procesos.
        [Serializable]
        private sealed class QaEntry
        {
            public string eventName, role, room, players, run, level, phase, key, highest, readback, scene, target, runner;
            public int player, deadlineTick, tick;
            public ulong epoch, operation;
            public bool ready, saved;
        }
        private string QaPlayers()
        {
            var ids = new System.Collections.Generic.List<int>();
            foreach (PlayerRef player in _runner.ActivePlayers) ids.Add(player.PlayerId);
            ids.Sort();
            return string.Join(",", ids);
        }
        internal void TraceQa(string eventName, bool saved = false, string target = "")
        {
            if (!CampaignQaCommandLine.Current.IsValid || _runner == null || !_runner.IsRunning) return;
            bool state = _state != null && _state.Object != null && _state.Object.IsValid;
            NetPlayer local = _gateway.LocalAvatar;
            string raw = string.Empty;
            if (eventName == "save")
            {
                try { raw = _progressStore.Read(); }
                catch (Exception) { saved = false; }
            }
            Debug.Log("[QA-Campaign] " + JsonUtility.ToJson(new QaEntry
            {
                eventName = eventName, role = _runner.IsServer ? "Host" : "Client",
                runner = _runner.GetEntityId().ToString(), player = _runner.LocalPlayer.PlayerId, room = _runner.SessionInfo.Name,
                tick = _runner.Tick.Raw,
                players = QaPlayers(), run = state ? _state.RunId.ToString() : string.Empty,
                level = state ? _state.CurrentLevel.ToString() : string.Empty, phase = state ? _state.Phase.ToString() : string.Empty,
                epoch = state ? _state.Epoch : 0, operation = state ? _state.TransitionId : 0,
                deadlineTick = state ? _state.DeadlineTick : 0, key = _progressStore?.Key,
                highest = _progress?.HighestReached.ToString(), readback = raw, saved = saved,
                ready = CanConfirmLocal(local) && local.CampaignReady,
                scene = SceneManager.GetActiveScene().path, target = target
            }));
        }
        private void BuildLoadingNotice()
        {
            var canvas = new GameObject("AvisoCargaCampana", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
            canvas.transform.SetParent(transform, false);
            var view = canvas.GetComponent<Canvas>(); view.renderMode = RenderMode.ScreenSpaceOverlay; view.sortingOrder = 100;
            var text = new GameObject("Aviso", typeof(RectTransform), typeof(TextMeshProUGUI));
            text.transform.SetParent(canvas.transform, false);
            _loading = text.GetComponent<TMP_Text>(); _loading.fontSize = 28; _loading.alignment = TextAlignmentOptions.Center;
            _loading.raycastTarget = false; _loading.color = Color.white;
            var rect = (RectTransform)text.transform; rect.anchorMin = new Vector2(.1f, .4f); rect.anchorMax = new Vector2(.9f, .6f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
