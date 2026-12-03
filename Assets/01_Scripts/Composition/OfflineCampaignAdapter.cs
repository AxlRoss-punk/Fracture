using System;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Offline
{
    /// <summary>Ejecuta los efectos locales del flujo. Sin datos/contexto conserva el laboratorio y QA existentes.</summary>
    [DisallowMultipleComponent]
    public sealed class OfflineCampaignAdapter : MonoBehaviour
    {
        [SerializeField] private CampaignData _campaignData;
        [SerializeField] private LevelId _levelId = LevelId.N1;
        [SerializeField] private string _menuScene = "Menu_Principal";
        [Tooltip("Vacío usa producción; inyectar una clave aislada en ensayos de persistencia.")]
        [SerializeField] private string _qaProgressKey;
        private OfflineSimulationDriver _driver;
        private PlayerInputReader _input;
        private ICampaignSceneLoader _loader;
        private ICampaignProgressStore _store;
        private CampaignFlow _flow;
        private CampaignProgress _progress;
        private CampaignLaunchContext _context;
        private CampaignLaunchContext _dispatchedOperation;
        private bool _arrivalConfirmed, _requireRetryRelease, _dispatched, _loadCallbackFinished, _returnToMenu;
        public bool IsCampaign => _flow != null;
        public CampaignData Data => _campaignData;
        public CampaignLaunchContext LaunchContext => _context;
        public void ObserveWorldEpoch(ulong epoch) => _flow?.ObserveWorldEpoch(epoch);
        public bool RequestStationLoad(LevelId level, ulong epoch, bool newRun = false)
            => _flow != null && _flow.RequestStationLoad(level, epoch, Available, newRun);
        public bool BlocksGameplay => IsCampaign && Snapshot.State != CampaignState.Playing;
        public CampaignSnapshot Snapshot => _flow?.Snapshot ?? default;
        public event Action<CampaignSnapshot> SnapshotChanged;
        public event Action<string> ProgressMessageChanged;

        /// <summary>Inyección para QA antes de Initialize; no altera las preferencias de producción.</summary>
        public void ConfigureServices(ICampaignSceneLoader loader, ICampaignProgressStore store)
        {
            if (_flow != null) throw new InvalidOperationException("La campaña ya está inicializada.");
            _loader = loader; _store = store;
        }

        public void Initialize(OfflineSimulationDriver driver, PlayerInputReader input)
        {
            if (!_campaignData || !enabled || !gameObject.activeInHierarchy) return;
            // Una escena directa no es una llegada de campaña: incluye -fracture-scene y bancos QA.
            if (!CampaignLaunch.Pending.IsValid) return;
            if (!_campaignData.IsValid || _campaignData.IndexOf(_levelId) < 0
                || _campaignData.GetLevel(_campaignData.IndexOf(_levelId)).ScenePath != gameObject.scene.path
                || !CampaignLaunch.TryConsume(_campaignData.CampaignId, _levelId, out _context))
            { CampaignLaunch.Clear(); Debug.LogError("Llegada de campaña incompatible con el catálogo o la escena.", this); return; }
            _driver = driver; _input = input;
            _loader = _loader ?? new CampaignSceneLoader();
            _flow = new CampaignFlow(_campaignData, _context);
            _requireRetryRelease = _context.RequireRetryRelease;
            _flow.SnapshotChanged += OnSnapshot;
            if (_context.WritesProgress && !(driver.Features?.Profile.Uses(CampaignSystems.ManualSaves) ?? false))
            {
                _store = _store ?? CampaignProgressStore.ForCampaign(_qaProgressKey);
                _progress = new CampaignProgress(_campaignData, _store);
            }
        }

        public void Subscribe(Action<CampaignSnapshot> listener)
        { SnapshotChanged += listener; listener?.Invoke(Snapshot); }
        public void Unsubscribe(Action<CampaignSnapshot> listener) => SnapshotChanged -= listener;

        public bool FilterRetryHeld(bool held)
        {
            if (!_requireRetryRelease) return held;
            if (!held) _requireRetryRelease = false;
            return false;
        }

        /// <summary>El driver llama tras victoria/derribo y RetryHold, una vez por paso.</summary>
        public void EndStep(in SimulationStep step, bool victoryConfirmed, bool restartRequested)
            => _flow?.Step(step, victoryConfirmed, restartRequested, Available);

        private bool Available(CampaignLevel level) => level.Enabled && _loader.CanLoad(level.ScenePath);
        private void OnSnapshot(CampaignSnapshot snapshot)
        {
            if (snapshot.State == CampaignState.Loading)
            {
                _driver.SetPlayerActive(false);
                _input.SetGameplayEnabled(false, releaseCursor: true);
                _input.DiscardPendingActions();
            }
            SnapshotChanged?.Invoke(snapshot);
        }

        private void Update()
        {
            if (_flow == null || !_driver || !_driver.enabled) return;
            // Ni la intención ni AsyncOperation.completed acreditan llegada; comprobar el mundo local enlazado.
            if (!_arrivalConfirmed && _driver.IsCampaignReady && gameObject.scene == SceneManager.GetActiveScene())
            {
                _arrivalConfirmed = true;
                if (_progress != null)
                {
                    _progress.RecordArrival(_context, sceneReady: true);
                    _progress.Flush();
                    if (!string.IsNullOrEmpty(_progress.Message)) ProgressMessageChanged?.Invoke(_progress.Message);
                }
            }
            if (_returnToMenu)
            {
                _returnToMenu = false;
                if (Application.CanStreamedLevelBeLoaded(_menuScene)) SceneManager.LoadScene(_menuScene);
                return;
            }
            if (!_flow.TryTakeLoadRequest(Available, out CampaignLoadRequest request)) return;
            _dispatched = true;
            _dispatchedOperation = request.Arrival;
            _loadCallbackFinished = false;
            CampaignLaunch.Set(request.Arrival);
            CampaignFlow flow = _flow;
            try { _loader.Load(request.Target.ScenePath, success => OnLoaded(flow, request.Arrival, success)); }
            catch (Exception) { OnLoaded(flow, request.Arrival, false); }
        }

        private void OnLoaded(CampaignFlow flow, CampaignLaunchContext operation, bool success)
        {
            if (!this || !isActiveAndEnabled || _flow != flow || !_dispatched
                || _loadCallbackFinished || !_dispatchedOperation.Equals(operation)) return;
            _loadCallbackFinished = true;
            if (success || !flow.ReportLoadFailure(operation)) return;
            CampaignLaunch.ClearIfMatches(operation);
            _dispatched = false;
            SessionLaunch.SetNotice("No se pudo cargar el nivel de campaña.");
            _returnToMenu = true;
        }

        private void OnDisable()
        {
            if (_flow == null) return;
            _flow.SnapshotChanged -= OnSnapshot;
            _flow.Close();
            // En una carga despachada el destino necesita el buzón. Menú/F10 lo cancelan explícitamente.
            if (!_dispatched) CampaignLaunch.ClearIfMatches(_context);
        }
    }
}
