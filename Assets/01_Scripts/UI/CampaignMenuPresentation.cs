using System;
using Fracture.Contracts;

namespace Fracture.UI
{
    /// <summary>La misma ruta de selección la usa el controller real y los dobles de EditMode.</summary>
    public sealed class CampaignMenuPresentation
    {
        private readonly ICampaignCatalog _catalog;
        private readonly ICampaignSceneLoader _loader;
        private readonly LevelId _saved;
        private readonly bool _hasProgress;
        private CampaignLaunchContext _operation;
        private bool _closed, _loadFinished;
        public bool IsLoading { get; private set; }
        public string Message { get; private set; }
        public event Action Changed;
        public string ContinueLabel => "Continuar - Nivel " + ((int)_saved).ToString();
        public bool CanStartNew => !_closed && !IsLoading && Available(_catalog.GetLevel(0));
        public bool CanContinue => !_closed && !IsLoading && _hasProgress && _catalog.IndexOf(_saved) >= 0
            && Available(_catalog.GetLevel(_catalog.IndexOf(_saved)));
        public string ContinueExplanation => !_hasProgress ? "Todavía no hay progreso guardado."
            : CanContinue || IsLoading ? string.Empty : _saved + " aun no disponible en esta version";

        public CampaignMenuPresentation(ICampaignCatalog catalog, ICampaignSceneLoader loader,
            LevelId saved, bool hasProgress, string notice = "")
        {
            if (catalog == null || !catalog.IsValid) throw new ArgumentException("Catálogo inválido.", nameof(catalog));
            _catalog = catalog; _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _saved = saved; _hasProgress = hasProgress; Message = notice;
        }

        private bool Available(CampaignLevel level) => level.Enabled && _loader.CanLoad(level.ScenePath);
        public bool TryStartNew() => TryLaunch(false);
        public bool TryContinue() => TryLaunch(true);
        public bool TryHost(string room, bool resume) => TryLaunch(resume, SessionRole.Host, room);
        public bool TryJoin(string room) => TryLaunch(false, SessionRole.Client, room);
        private bool TryLaunch(bool resume, SessionRole role = SessionRole.None, string room = null)
        {
            if (role != SessionRole.None && !SessionRequest.TryNormalizeName(room, out room)) return false;
            if (resume ? !CanContinue : !CanStartNew) return false;
            CampaignLevel target = _catalog.GetLevel(resume ? _catalog.IndexOf(_saved) : 0);
            _operation = new CampaignLaunchContext(Guid.NewGuid(), _catalog.CampaignId, target.Id);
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
            SessionLaunch.Set(SessionRole.None, null);
            IsLoading = false;
            Message = "No se pudo cargar el nivel. Puedes volver a intentarlo.";
            Changed?.Invoke();
        }

        // El contexto debe sobrevivir al menú que se descarga, pero no a un fallo obsoleto.
        public void Close() { _closed = true; }
    }
}
