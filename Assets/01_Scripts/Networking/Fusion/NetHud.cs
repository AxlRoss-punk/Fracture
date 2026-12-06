using Fracture.AI;
using Fracture.Contracts;
using Fracture.UI;
using Fracture.Gameplay;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// HUD del jugador local en la sala cooperativa (F4-02). Reutiliza el HudPresenter del MVP (habilidades con
    /// recarga, objetivo, estado y R) alimentándolo con el estado replicado, y añade el panel del compañero
    /// (estado y distancia). Solo presenta: no decide nada. -fracture-report registra lo que muestra.
    /// </summary>
    public sealed class NetHud : MonoBehaviour
    {
        [SerializeField] private HudPresenter _presenter;
        [SerializeField] private MissionBriefingView _briefing;
        [SerializeField] private ControlsHintView _controls;
        [SerializeField] private BaseShotFeedbackView _baseShotFeedback;
        [SerializeField] private EnergyHudView _energy;
        [SerializeField] private CampaignSaveStatusView _saves;
        [SerializeField] private PlayerHealthView _health;
        private NetLife _healthOwn, _healthCompanion;
        private NetSaveAdapter _healthSaves;
        internal static void ValidateHealth(UnityEngine.SceneManagement.Scene scene)
        {
            NetHud found = null;
            foreach (var root in scene.GetRootGameObjects()) foreach (var hud in root.GetComponentsInChildren<NetHud>(true))
            {
                if (found || !hud.isActiveAndEnabled || !hud._presenter || !hud._health || !hud._health.isActiveAndEnabled || !hud._health.IsConfigured)
                    throw new System.ArgumentException("Health requiere un NetHud activo con PlayerHealthView/TMP configurado.");
                found = hud;
            }
            if (!found) throw new System.ArgumentException("Falta NetHud para Health.");
        }
        private void BindHealth()
        {
            var mission = NetMissionState.Current;
            if (!mission || mission.Features == null || !mission.Features.Profile.Uses(CampaignSystems.Health)) return;
            if (!_health || !_health.isActiveAndEnabled || !_health.IsConfigured)
            { mission.RejectResourceConfiguration("Health requiere PlayerHealthView activo en NetHud."); return; }
            var own = _local ? _local.GetComponent<NetLife>() : null;
            NetLife mate = null;
            foreach (var life in NetLife.All)
                if (life && life != own && life.Runner == _runner && life.Object && life.Object.IsValid) { mate = life; break; }
            if (own == _healthOwn && mate == _healthCompanion && mission.Saves == _healthSaves) return;
            UnbindHealth();
            _healthOwn = own; _healthCompanion = mate; _healthSaves = mission.Saves;
            if (_healthOwn) _healthOwn.HealthChanged += PresentHealth;
            if (_healthOwn) _healthOwn.ShieldChanged += PresentHealth;
            if (_healthCompanion) _healthCompanion.HealthChanged += PresentHealth;
            if (_healthSaves) _healthSaves.RecoveryChanged += PresentHealth;
            if (_health) _health.Bind(() => Now);
            if (_presenter) _presenter.SetHealthMode(true);
            if (_saves) _saves.LivesShownByHealth = true;
            PresentHealth();
        }
        private void PresentHealth()
        {
            if (!_health || !_healthOwn || !_healthOwn.Object || !_healthOwn.Object.IsValid || !_healthSaves) return;
            _health.PresentShield(_healthOwn.ShieldSnapshot);
            _health.Present(new PlayerHealthHudSnapshot(_healthOwn.HealthSnapshot, _healthOwn.IsDowned,
                _healthCompanion && _healthCompanion.Object && _healthCompanion.Object.IsValid ? _healthCompanion.HealthSnapshot : default,
                _healthCompanion && _healthCompanion.IsDowned, _healthSaves.TeamLives, _healthSaves.Recovery,
                _healthSaves.RecoveryCause, _healthSaves.RecoveryLevel, _healthSaves.RecoveryUntil, _healthSaves.RecoveryWriteFailed,
                _healthSaves.RecoveryDestination));
        }
        private void UnbindHealth()
        {
            if (_healthOwn) _healthOwn.HealthChanged -= PresentHealth;
            if (_healthOwn) _healthOwn.ShieldChanged -= PresentHealth;
            if (_healthCompanion) _healthCompanion.HealthChanged -= PresentHealth;
            if (_healthSaves) _healthSaves.RecoveryChanged -= PresentHealth;
            _healthOwn = null; _healthCompanion = null; _healthSaves = null;
            if (_health) _health.Clear();
            if (_presenter) _presenter.SetHealthMode(false);
            if (_saves) _saves.LivesShownByHealth = false;
        }
        private NetSaveAdapter _saveSource;
        private void BindSaves()
        {
            var source = NetMissionState.Current ? NetMissionState.Current.Saves : null;
            if (_saveSource == source) return;
            if (_saveSource && _saves) _saveSource.Unsubscribe(_saves.Present);
            _saveSource = source;
            if (_saveSource && _saves) _saveSource.Subscribe(_saves.Present);
        }
        private NetPlayerResources _energySource;
        private float _energyCapacity = -1f;

        // Presentación de la réplica propia: misma condición que ResourceFull en el host.
        private bool CapsuleFull()
        {
            if (!_energySource || !_energySource.Object || !_energySource.Object.IsValid || !_healthOwn) return false;
            if (_energyCapacity < 0f)
            {
                var config = EnergySceneConfig.FindFor(gameObject.scene);
                _energyCapacity = config ? config.Settings.Capacity : 0f;
            }
            return CapsulePromptRules.IsFull(_energySource.Resources.Energy, _energyCapacity, _healthOwn.ShieldSnapshot);
        }
        [SerializeField] private InventoryView _inventory;
        private NetPlayerEquipment _equipmentSource;
        private NetEquipmentAdapter _commonEquipment;
        private void ToggleInventory() { if (_inventory && _equipmentSource) _inventory.Toggle(); }
        [SerializeField] private ObjectiveMarkerView[] _markers = new ObjectiveMarkerView[0];
        [SerializeField] private TargetHighlighter _highlighter;
        private bool _briefingOffered;
        private bool _restartKnown;
        private uint _restartCount;
        [SerializeField] private float _pushCooldown = 0.6f;
        [SerializeField] private float _gravityCooldown = 1.5f;

        private NetPlayer _local;
        private NetworkRunner _runner;
        private bool _bound;
        private TMP_Text _teammate;
        private bool _report;
        private float _nextReport;
        private string _lastTeammate = string.Empty;
        private AbilityKind _selected = (AbilityKind)(-1);
        private FusionCampaignAdapter _campaign;
        private CampaignSnapshot _campaignSnapshot;
        private readonly NetCampaignStoryAdapter _story = new NetCampaignStoryAdapter();
        private DeviceAssemblySceneConfig _device;

        private void BindCampaign()
        {
            var campaign = FusionSessionGateway.Active != null ? FusionSessionGateway.Active.Campaign : null;
            if (_campaign == campaign) return;
            if (_campaign != null) _campaign.SnapshotChanged -= OnCampaign;
            _campaign = campaign;
            if (_campaign != null) { _campaign.SnapshotChanged += OnCampaign; OnCampaign(_campaign.Snapshot); }
        }
        private void OnCampaign(CampaignSnapshot snapshot)
        {
            _campaignSnapshot = snapshot;
            if (_presenter == null || !_bound) return;
            _presenter.SetCampaign(snapshot);
            _presenter.SetCampaignMessage(_campaign != null ? _campaign.ProgressMessage : string.Empty);
        }

        /// <summary>Texto actual del panel del compañero (para pruebas y registros).</summary>
        public string TeammateText => _teammate != null ? _teammate.text : string.Empty;

        private void Awake()
        {
            foreach (string argument in System.Environment.GetCommandLineArgs())
                if (argument == "-fracture-report") _report = true;
            _report |= Application.isEditor;
            BuildTeammatePanel();
        }

        private void OnEnable()
        {
            PlayerSyncCallbacks.LocalInventoryToggled += ToggleInventory;
            ClearGuidance();
            bool equipment = CampaignFeatureSceneConfig.TryResolve(gameObject.scene, out _, out var profile, out _)
                && profile.Uses(CampaignSystems.Equipment);
            _device = equipment ? null : DeviceAssemblySceneConfig.FindFor(gameObject.scene);
            if (_device) _device.SnapshotChanged += OnDevice;
        }
        private void OnDevice(DeviceAssemblySnapshot state) { if (_bound && _presenter) _presenter.SetDevice(state); }

        private void BuildTeammatePanel()
        {
            Canvas canvas = _presenter != null ? _presenter.GetComponentInParent<Canvas>() : null;
            if (canvas == null) return;
            var go = new GameObject("Companero", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            var background = go.GetComponent<Image>();
            background.color = new Color(0.04f, 0.06f, 0.14f, 0.75f);
            background.raycastTarget = false;
            var rect = background.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-16f, -16f);
            rect.sizeDelta = new Vector2(330f, 74f);
            var textGo = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(go.transform, false);
            _teammate = textGo.GetComponent<TextMeshProUGUI>();
            _teammate.fontSize = 22;
            _teammate.alignment = TextAlignmentOptions.Left;
            _teammate.color = Color.white;
            _teammate.raycastTarget = false;
            var textRect = _teammate.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12f, 4f);
            textRect.offsetMax = new Vector2(-12f, -4f);
            go.SetActive(false);
        }

        private double Now => _runner != null ? (double)_runner.Tick.Raw * _runner.DeltaTime : 0d;

        private void Update()
        {
            if (_presenter == null) return;
            BindCampaign();
            BindSaves();
            // Al cambiar de nivel el avatar anterior queda retirado: sus propiedades de red ya no se leen.
            if (_local != null && _campaignSnapshot.IsValid && _local.Object != null && _local.Object.IsValid
                && _local.CampaignEpoch != _campaignSnapshot.Epoch)
            { _local = null; if (_bound) Unbind(); }
            if (_local == null || _local.Object == null || !_local.Object.IsValid)
            {
                _local = null;
                foreach (NetPlayer player in NetPlayer.All)
                    if (player != null && player.Object != null && player.Object.IsValid && player.HasInputAuthority
                        && (!_campaignSnapshot.IsValid || player.CampaignEpoch == _campaignSnapshot.Epoch))
                    { _local = player; break; }
                if (_local == null)
                {
                    if (_bound) Unbind();
                    return;
                }
                _runner = _local.Runner;
            }
            NetAbilities abilities = _local.GetComponent<NetAbilities>();
            NetLife life = _local.GetComponent<NetLife>();
            BindHealth();
            if (!_bound)
            {
                // R-03: recargas con los datos de balance reales del avatar (no constantes duplicadas).
                _presenter.Bind(() => Now, abilities != null ? abilities.PushCooldown : _pushCooldown,
                    abilities != null ? abilities.GravityCooldown : _gravityCooldown);
                _bound = true;
                if (_baseShotFeedback) _baseShotFeedback.Bind(abilities);
                OnDevice(_device ? _device.Snapshot : DeviceAssemblySnapshot.Unrestricted);
                OnCampaign(_campaignSnapshot);
                _selected = (AbilityKind)(-1);
                _lastResultTick = abilities != null ? abilities.LastResultTick : 0; // sin mensajes históricos
                if (_teammate != null) _teammate.transform.parent.gameObject.SetActive(true);
            }

            var id = new PlayerId(checked((ulong)_local.Object.InputAuthority.PlayerId));

            // Habilidad seleccionada y recargas (replicadas por el host)
            AbilityKind selected = PlayerSyncCallbacks.LocalSelectedAbility;
            if (selected != _selected) { _selected = selected; _presenter.SetSelected(selected); }
            NetMissionState mission = NetMissionState.Current;
            if (_inventory && mission && mission.Features != null && mission.Features.Profile.Uses(CampaignSystems.Equipment))
            {
                var source = _local.GetComponent<NetPlayerEquipment>();
                var common = mission.Equipment;
                if (source && common && common.Snapshot != null && source.Selection.Player.IsValid
                    && (_equipmentSource != source || _commonEquipment != common))
                {
                    _equipmentSource = source; _commonEquipment = common;
                    _inventory.Bind(common.Catalog, common, source);
                }
            }
            if (_energy && mission && mission.Features != null && mission.Features.Profile.Uses(CampaignSystems.Energy))
            {
                var source = _local.GetComponent<NetPlayerResources>();
                if (source && _energySource != source && source.Resources.Player.IsValid)
                {
                    var config = EnergySceneConfig.FindFor(gameObject.scene);
                    _energySource = source;
                    _energy.Bind(source, config.Settings, () => Now, mission.Features,
                        // Al volver al menú el HUD aún puede pintar un fotograma con el avatar ya despawneado.
                        kind => source && source.Object && source.Object.IsValid && kind == source.Resources.Ability ? source.SelectedCost : (float?)null);
                }
            }
            if (mission != null) ObserveRestart(mission.RestartCount, abilities != null ? abilities.LastResultTick : 0);
            PresentAmbush(mission);
            bool active = (life == null || !life.IsDowned) && (mission == null || !mission.Completed);
            if (abilities != null)
            {
                _presenter.SetState(new AbilityState(id, AbilityKind.Push, abilities.PushReadyTick * (double)_runner.DeltaTime, 1, active));
                _presenter.SetState(new AbilityState(id, AbilityKind.Gravity, abilities.GravityReadyTick * (double)_runner.DeltaTime, 1, active));
                // R-04: retícula según la consulta del host para la habilidad elegida
                var reason = (TargetQueryReason)abilities.TargetReason;
                _presenter.SetTarget(reason == TargetQueryReason.Valid ? new TargetQueryResult(reason, TargetStub.Instance) : new TargetQueryResult(reason));
                // TargetObject ya lo eligió el host. No convertirlo en Valid: alteraría la retícula magnética.
                // Al cambiar de habilidad, descartar también el objetivo de la selección anterior en vuelo.
                bool highlight = selected == AbilityKind.Magnetism ? reason == TargetQueryReason.NoTarget
                    : (selected == AbilityKind.Push || selected == AbilityKind.Gravity) && reason == TargetQueryReason.Valid;
                if (_highlighter != null) _highlighter.SetTarget(active && highlight ? abilities.TargetObject : null);
                // R-04: mensaje del último resultado confirmado por el host (una vez por resultado)
                if (abilities.LastResultTick != _lastResultTick)
                {
                    _lastResultTick = abilities.LastResultTick;
                    _presenter.ShowResult(new ActionResult(default, (ActionReason)abilities.LastResultReason, default, (ulong)Mathf.Max(0, _lastResultTick)));
                }
                // R-04: aviso de E con el progreso individual de este jugador (D-024)
                if (abilities.FocusSaveStation != 0)
                    _presenter.SetInteraction("Guardar campaña", new ObjectiveSnapshot(new ObjectiveId(abilities.FocusSaveStation), false, abilities.FocusProgress));
                else if (abilities.FocusWeaponPart != 0) _presenter.SetInstantInteraction("Parte " + abilities.FocusWeaponPart);
                else if (abilities.FocusEnergyValue > 0) _presenter.SetCapsuleInteraction("Cápsula +" + abilities.FocusEnergyValue.ToString("0"), CapsuleFull());
                else if (abilities.FocusTrapAction != 0) _presenter.SetTrapInteraction(abilities.FocusTrapAction == 1);
                else if (abilities.FocusDevicePiece != 0 && _device)
                {
                    ulong piece = abilities.FocusDevicePiece;
                    _presenter.SetInteraction(_device.Catalog?.Find(piece)?.Name ?? "Pieza",
                        new ObjectiveSnapshot(DeviceAssemblySnapshot.InteractionId(piece), _device.Snapshot.HasPiece(piece), 0f));
                }
                else if (abilities.FocusObjective != 0)
                    _presenter.SetInteraction(FindStabilizerName(abilities.FocusObjective),
                        new ObjectiveSnapshot(new ObjectiveId((ulong)abilities.FocusObjective), abilities.FocusActivated, abilities.FocusProgress));
                else _presenter.SetInteraction(string.Empty, default);
            }

            // R-03: estado del jugador con gracia y reaparición bloqueada reales; umbrales de R desde los datos
            if (life != null)
            {
                _presenter.SetLife(new PlayerLifeSnapshot(id, life.State, (ulong)Mathf.Max(1, life.LifeGeneration),
                    life.RespawnAt, life.GraceUntil, life.RespawnBlocked));
                _presenter.SetRetry(new RetrySnapshot(life.RetryHeldSeconds > 0.01f, false, life.RetryHeldSeconds, life.CheckpointHold, life.RestartHold));
            }

            // Misión replicada; R-02: tiempo de misión del host (no el reloj global)
            if (mission != null && mission.TryGetSnapshot(out var missionSnapshot)) PresentMission(missionSnapshot);

            UpdateTeammate(life);
            ReportHud(abilities, life, mission);
        }

        private void PresentMission(MissionSnapshot snapshot)
        {
            if (!_briefingOffered && Available(_briefing))
            {
                _briefingOffered = true;
                // F3-08c: ventana inicial de la misión, nunca diez segundos nuevos por entrar tarde.
                // Si ya hay progreso permanente se omite; reaparecer/reiniciar no vuelve a ofrecerla.
                if (snapshot.ActivatedCount == 0)
                    _briefing.Bind(() => Now, snapshot, snapshot.MissionTime);
            }
            if (Available(_briefing)) _briefing.SetMission(snapshot);
            _story.Present(_presenter, _briefing, _campaignSnapshot, snapshot, _runner);
            if (Available(_controls)) _controls.Show(snapshot);
            if (_markers != null)
                foreach (ObjectiveMarkerView marker in _markers)
                    if (Available(marker)) marker.Show(snapshot);
        }

        private void ObserveRestart(uint restart, int resultTick)
        {
            if ((!_restartKnown && restart > 0) || (_restartKnown && restart != _restartCount))
            {
                _briefingOffered = true;
                if (_briefing != null) _briefing.Unbind();
                if (_highlighter != null) _highlighter.SetTarget(null);
                _lastResultTick = resultTick; // no presentar la confirmación de la misión anterior
            }
            _restartKnown = true;
            _restartCount = restart;
        }

        private static bool Available(UnityEngine.Behaviour view) => view && view.enabled && view.gameObject.activeInHierarchy;

        private void ClearGuidance()
        {
            if (_briefing != null) _briefing.Unbind();
            if (_controls != null) _controls.Clear();
            if (_markers != null)
                foreach (ObjectiveMarkerView marker in _markers) if (marker != null) marker.Clear();
            if (_highlighter != null) _highlighter.SetTarget(null);
        }

        // D-062: aviso «¡Emboscada!» derivado en cada máquina de su réplica del inventario común; sin RPC.
        private AmbushRules _ambushNotice;
        private SentinelController[] _ambushTemplates;
        private bool[] _ambushPulses;
        private bool _ambushResolved;
        private NetEquipmentAdapter _ambushSource;
        private ulong _ambushRun;
        private void PresentAmbush(NetMissionState mission)
        {
            var common = mission ? mission.Equipment : null;
            if (!common || !common.Object || !common.Object.IsValid || common.Snapshot == null) return;
            if (!_ambushResolved)
            {
                _ambushResolved = true;
                try
                {
                    if (NetAmbushAdapter.TryCapture(gameObject.scene, out _ambushTemplates, out _, out var ids))
                    { _ambushNotice = new AmbushRules(ids); _ambushPulses = new bool[ids.Length]; }
                }
                catch (System.ArgumentException error) { Debug.LogError("[Emboscada] " + error.Message, this); }
            }
            if (_ambushNotice == null) return;
            if (_ambushSource != common || _ambushRun != common.EquipmentRun)
            { _ambushNotice.Reset(); _ambushSource = common; _ambushRun = common.EquipmentRun; }
            // Solo fotos coherentes: el cliente puede ver la época nueva antes de decodificar su inventario, y al entrar
            // tarde presenta primero el inventario inicial. La primera foto coherente nunca avisa.
            bool coherent = common.EquipmentEpoch != 0 && common.Snapshot.EquipmentRevision == common.EquipmentRevision;
            int woke = coherent ? _ambushNotice.Observe(common.Snapshot, common.EquipmentEpoch, _ambushPulses) : 0;
            // Visor dormido/despierto en host y cliente desde la última foto coherente (también actores nuevos tras R).
            for (int i = 0; i < _ambushTemplates.Length; ++i)
            {
                var actor = NetAmbushAdapter.Resolve(_runner, _ambushTemplates[i]);
                var presenter = actor ? actor.GetComponent<SentinelStatePresenter>() : null;
                if (presenter) presenter.SetDormant(!_ambushNotice.IsAwake(i));
            }
            if (woke == 0) return;
            for (int i = 0; i < _ambushPulses.Length; ++i)
            {
                if (!_ambushPulses[i]) continue;
                var actor = NetAmbushAdapter.Resolve(_runner, _ambushTemplates[i]);
                var net = actor ? actor.GetComponent<NetSentinel>() : null;
                if (net && net.Object && net.Object.IsValid && !net.Neutralized)
                { _presenter.ShowNotice(AmbushRules.Notice); return; }
            }
        }

        private void Unbind()
        {
            UnbindHealth();
            if (_saveSource && _saves) _saveSource.Unsubscribe(_saves.Present);
            _saveSource = null;
            if (_inventory) _inventory.Unbind();
            _equipmentSource = null; _commonEquipment = null;
            if (_energy) _energy.Unbind();
            _energySource = null;
            if (_baseShotFeedback) _baseShotFeedback.Bind(null);
            _story.Unbind();
            _ambushNotice?.Reset(); _ambushSource = null; _ambushRun = 0;
            if (_presenter != null) _presenter.Unbind();
            _bound = false;
            ClearGuidance();
            if (_teammate != null) _teammate.transform.parent.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            PlayerSyncCallbacks.LocalInventoryToggled -= ToggleInventory;
            if (_device) _device.SnapshotChanged -= OnDevice;
            _device = null;
            if (_campaign != null) _campaign.SnapshotChanged -= OnCampaign;
            _campaign = null; _campaignSnapshot = default;
            Unbind();
        }

        private string _lastHud = string.Empty;
        private float _nextHudReport;

        private void ReportHud(NetAbilities abilities, NetLife life, NetMissionState mission)
        {
            if (!_report || abilities == null || Time.unscaledTime < _nextHudReport) return;
            string hud = "retícula " + (TargetQueryReason)abilities.TargetReason
                + " | E " + (abilities.FocusObjective != 0 ? FindStabilizerName(abilities.FocusObjective) + " " + (abilities.FocusActivated ? "activado" : Mathf.FloorToInt(abilities.FocusProgress * 100f) + "%") : "-")
                + " | último resultado " + (ActionReason)abilities.LastResultReason
                + (life != null ? " | gracia " + (life.GraceUntil > Now ? "sí" : "no") + " | bloqueo " + (bool)life.RespawnBlocked : string.Empty)
                + (mission != null ? " | tiempo misión " + mission.MissionTime.ToString("F1") + " s" + (mission.Completed ? " (final)" : string.Empty) : string.Empty);
            if (hud == _lastHud) return;
            _lastHud = hud;
            _nextHudReport = Time.unscaledTime + 1f;
            Debug.Log("[HUD] " + (_local.HasStateAuthority ? "host" : "cliente") + " " + hud);
        }

        private int _lastResultTick;
        private Fracture.Missions.Stabilizer[] _stabilizers;

        private string FindStabilizerName(int objective)
        {
            if (_stabilizers == null) _stabilizers = FindObjectsByType<Fracture.Missions.Stabilizer>(FindObjectsSortMode.None);
            foreach (var stabilizer in _stabilizers)
                if (stabilizer != null && stabilizer.Id.Value == (ulong)objective) return stabilizer.DisplayName;
            return "Estabilizador";
        }

        /// <summary>Objetivo representativo para colorear la retícula (el HUD solo usa la validez).</summary>
        private sealed class TargetStub : IManipulable
        {
            public static readonly TargetStub Instance = new TargetStub();
            public Fracture.Contracts.EntityId Id => new Fracture.Contracts.EntityId(1);
            public ManipulationCapabilities Capabilities => ManipulationCapabilities.Push | ManipulationCapabilities.Gravity;
        }

        private void UpdateTeammate(NetLife ownLife)
        {
            if (_teammate == null) return;
            NetPlayer mate = null;
            foreach (NetPlayer player in NetPlayer.All) if (player != null && player != _local && player.Object != null && player.Object.IsValid) { mate = player; break; }
            string text;
            if (mate == null) text = "Compañero: esperando…";
            else
            {
                NetLife mateLife = mate.GetComponent<NetLife>();
                float distance = Vector3.Distance(_local.transform.position, mate.transform.position);
                string state = mateLife != null && mateLife.IsDowned ? "DERRIBADO" : "activo";
                text = "Compañero (jugador " + mate.Object.InputAuthority.PlayerId + ")\n" + state + " · " + distance.ToString("F0") + " m"
                    + (mateLife != null && mateLife.RetryHeldSeconds > 0.01f ? " · mantiene R " + mateLife.RetryHeldSeconds.ToString("F1") + " s" : string.Empty);
            }
            _teammate.text = text;
            _teammate.color = mate != null && mate.GetComponent<NetLife>() != null && mate.GetComponent<NetLife>().IsDowned ? new Color(1f, 0.5f, 0.3f) : Color.white;
            if (_report && text != _lastTeammate && Time.unscaledTime >= _nextReport)
            {
                _nextReport = Time.unscaledTime + 1f;
                _lastTeammate = text;
                Debug.Log("[HUD] " + (_local.HasStateAuthority ? "host" : "cliente") + " panel compañero: " + text.Replace("\n", " | "));
            }
        }
    }
}
