using System;
using Fracture.Contracts;

namespace Fracture.UI
{
    /// <summary>La misma ruta de selección la usa el controller real y los dobles de EditMode.</summary>
    public sealed class CampaignMenuPresentation
    {
        private readonly ICampaignCatalog _catalog;
        private readonly ICampaignSceneLoader _loader;
        private LevelId _saved;
        private bool _hasProgress;
        private CampaignSaveLoadResult _manual;
        private readonly CampaignSaveStore _manualStore;
        private CampaignSaveDocument _importCandidate;
        private bool _awaitingWrites;
        private CampaignLaunchContext _operation;
        private bool _closed, _loadFinished;
        public bool IsLoading { get; private set; }
        public string Message { get; private set; }
        public event Action Changed;
        public string ContinueLabel => _manual != null ? "Continuar" : "Continuar - Nivel " + ((int)_saved).ToString();
        public string HostContinueLabel => _manual != null ? "Continuar campaña del anfitrión" : "Crear — " + ContinueLabel;
        public bool ManualSaves => _manual != null;
        public bool CanJoin => !_closed && !IsLoading && Available(_catalog.GetLevel(0));
        public bool CanStartNew => CanJoin && (_manual == null || (!CampaignSaveQueue.HasPendingWrites
            && (_manual.Status == CampaignSaveReadStatus.Valid || _manual.Status == CampaignSaveReadStatus.Missing)));
        public bool CanDiscardInvalid => !_closed && !IsLoading && _manual != null && _manualStore != null
            && _manual.Status == CampaignSaveReadStatus.Corrupt && _manualStore.CanArchive && !CampaignSaveQueue.HasPendingWrites;
        public bool TryDiscardInvalid()
        {
            if (!CanDiscardInvalid) return false;
            bool done = _manualStore.TryDiscardInvalid(out string message);
            // Releer siempre: un descarte parcial puede dejar el almacén en otro estado (p. ej. un registro válido).
            ReadManualSave();
            Message = message + (done || string.IsNullOrEmpty(Message) ? "" : "\n" + Message); Changed?.Invoke(); return done;
        }
        public bool CanContinue => !_closed && !IsLoading && _hasProgress && _catalog.IndexOf(_saved) >= 0
            && (_manual == null || !CampaignSaveQueue.HasPendingWrites)
            && Available(_catalog.GetLevel(_catalog.IndexOf(_saved)));
        public string ContinueExplanation => _manual?.Document?.Run.Recovery == CampaignRecoveryPhase.GameOver
            ? "Campaña agotada. Nueva partida vuelve a N1 con tres vidas."
            : _manual?.Document?.Station.CampaignCompleted == true ? "Campaña terminada. Continuar restaura la última estación."
            : !_hasProgress ? "Todavía no hay progreso guardado."
            : CanContinue || IsLoading ? string.Empty : _saved + " aun no disponible en esta version";

        public CampaignMenuPresentation(ICampaignCatalog catalog, ICampaignSceneLoader loader,
            LevelId saved, bool hasProgress, string notice = "")
        {
            if (catalog == null || !catalog.IsValid) throw new ArgumentException("Catálogo inválido.", nameof(catalog));
            _catalog = catalog; _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _saved = saved; _hasProgress = hasProgress; Message = notice;
        }
        public CampaignMenuPresentation(ICampaignCatalog catalog, ICampaignSceneLoader loader,
            CampaignSaveLoadResult manual, CampaignSaveStore store, CampaignSaveDocument importCandidate = null)
            : this(catalog, loader, manual?.Document?.Station.Level ?? LevelId.N1,
                manual?.Status == CampaignSaveReadStatus.Valid && manual.Document.Run.Lives > 0
                    && manual.Document.Run.Recovery != CampaignRecoveryPhase.GameOver, manual?.Diagnostic ?? "")
        {
            _manual = manual ?? throw new ArgumentNullException(nameof(manual));
            _manualStore = store ?? throw new ArgumentNullException(nameof(store));
            _importCandidate = importCandidate;
            _awaitingWrites = CampaignSaveQueue.HasPendingWrites;
        }

        /// <summary>Al volver al menú, esperar al escritor anterior y releer sus vidas antes de poder continuar.</summary>
        public void RefreshManualSave()
        {
            if (_closed || IsLoading || _manual == null) return;
            if (CampaignSaveQueue.HasPendingWrites) { _awaitingWrites = true; return; }
            if (!_awaitingWrites) return;
            _awaitingWrites = false; ReadManualSave();
            Changed?.Invoke();
        }
        private void ReadManualSave()
        {
            _manual = _manualStore.LoadForContinue();
            if (_manual.Status == CampaignSaveReadStatus.Missing && _importCandidate != null)
                _manual = CampaignSaveLoadResult.PreviewImport(_importCandidate);
            else _importCandidate = null;
            _saved = _manual.Document?.Station.Level ?? LevelId.N1;
            _hasProgress = _manual.Status == CampaignSaveReadStatus.Valid && _manual.Document.Run.Lives > 0
                && _manual.Document.Run.Recovery != CampaignRecoveryPhase.GameOver;
            Message = _manual.Diagnostic;
        }

        private bool Available(CampaignLevel level) => level.Enabled && _loader.CanLoad(level.ScenePath);
        public bool TryStartNew() => TryLaunch(false);
        public bool TryContinue() => TryLaunch(true);
        public bool TryHost(string room, bool resume) => TryLaunch(resume, SessionRole.Host, room);
        public bool TryJoin(string room) => TryLaunch(false, SessionRole.Client, room);
        private bool TryLaunch(bool resume, SessionRole role = SessionRole.None, string room = null)
        {
            RefreshManualSave();
            if (role != SessionRole.None && !SessionRequest.TryNormalizeName(room, out room)) return false;
            if (role == SessionRole.Client ? !CanJoin : resume ? !CanContinue : !CanStartNew) return false;
            if (resume && role != SessionRole.Client && _importCandidate != null)
            {
                bool imported = _manualStore.TryImportV1(_importCandidate, out string error);
                _importCandidate = null; ReadManualSave();
                if (!imported || !CanContinue) { Message = error; Changed?.Invoke(); return false; }
            }
            CampaignLevel target = _catalog.GetLevel(resume ? _catalog.IndexOf(_saved) : 0);
            var document = resume && role != SessionRole.Client ? _manual?.Document : null;
            _operation = new CampaignLaunchContext(document?.Station.LaunchRunId ?? Guid.NewGuid(), _catalog.CampaignId,
                target.Id, document == null ? 1 : checked(document.Run.WorldEpoch + 1), writesProgress: _manual == null);
            if (_manual != null && role != SessionRole.Client)
                CampaignSaveLaunch.Set(_manualStore, _manual.Document?.Revision ?? 0, document);
            else CampaignSaveLaunch.Clear();
            CampaignLaunchContext operation = _operation;
            IsLoading = true;
            _loadFinished = false;
            Message = "Cargando " + target.Id + "…";
            CampaignLaunch.Set(operation);
            SessionLaunch.Set(role, room);
            Changed?.Invoke();
            try { _loader.Load(target.ScenePath, success => OnLoaded(operation, success)); }
            catch (Exception) { OnLoaded(operation, false); }
            return true;
        }

        private void OnLoaded(CampaignLaunchContext operation, bool success)
        {
            if (_closed || !_operation.Equals(operation) || !IsLoading || _loadFinished) return;
            _loadFinished = true;
            if (success) return;
            CampaignLaunch.ClearIfMatches(operation);
            CampaignSaveLaunch.Clear();
            SessionLaunch.Set(SessionRole.None, null);
            IsLoading = false;
            Message = "No se pudo cargar el nivel. Puedes volver a intentarlo.";
            Changed?.Invoke();
        }

        // El contexto debe sobrevivir al menú que se descarga, pero no a un fallo obsoleto.
        public void Close() { _closed = true; }
    }
}
