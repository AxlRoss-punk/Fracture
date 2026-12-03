using System;
using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.Missions
{
    /// <summary>Estado vivo compartido: confirmar E/S no rebobina vidas; la estación sigue el último documento durable.</summary>
    public sealed class CampaignSaveSession
    {
        public CampaignSaveRules Rules { get; }
        public CampaignRunSnapshot Run { get; private set; }
        public CampaignSaveDocument Latest { get; private set; }
        private CampaignStationSnapshot _restorable;
        private CampaignStationSnapshot _restoreTarget;
        private readonly Dictionary<LevelId, CampaignStationSnapshot> _entries = new Dictionary<LevelId, CampaignStationSnapshot>();
        private CampaignStationSnapshot Target => _restoreTarget ?? _restorable;
        public CampaignStationSnapshot EntryFor(LevelId level) => _entries.TryGetValue(level, out var entry) ? entry : null;
        public void SetLevelEntry(CampaignStationSnapshot entry)
        {
            if (entry == null || entry.RunId != Run.RunId || Rules.Content.FindStart(entry.Level)?.StationId != entry.StationId)
                throw new ArgumentException("Foto de entrada de otro nivel o partida.");
            _entries[entry.Level] = entry;
        }
        public void SelectLevelEntry(LevelId level)
        { _restoreTarget = EntryFor(level) ?? throw new InvalidOperationException("Falta la foto de entrada al nivel."); }
        public CampaignSaveDocument RestoreDocument => Target == null ? null : new CampaignSaveDocument(
            Math.Max(StorageRevision, Math.Max(Run.Revision, Target.Revision)), Target, new CampaignRunSnapshot(Run.RunId,
                Run.WorldEpoch, Run.Revision, Run.Lives, Run.Recovery, Target.SaveId), EntryFor(Target.Level));
        public ulong ConfirmedRevision { get; private set; }
        public ulong ConfirmedStation { get; private set; }
        public ulong NoticeRevision { get; private set; }
        public bool LastWriteSucceeded { get; private set; }
        public bool RestorePending { get; private set; }
        public ulong StorageRevision { get; private set; }
        public Guid LaunchRunId { get; }
        public CampaignSaveSession(CampaignSaveRules rules, Guid launchRunId, ulong epoch, ulong storageRevision,
            CampaignSaveDocument resume = null)
        {
            Rules = rules ?? throw new ArgumentNullException(nameof(rules)); LaunchRunId = launchRunId;
            StorageRevision = storageRevision;
            Run = new CampaignRunSnapshot(CampaignActionContext.RunKey(launchRunId), epoch, 1,
                rules.Content.MaxLives, CampaignRecoveryPhase.Playing);
            if (resume == null) return;
            if (!rules.Validate(resume, out var error) || resume.Station.LaunchRunId != launchRunId)
                throw new ArgumentException(error);
            Latest = resume; Run = resume.Run; StorageRevision = Math.Max(storageRevision, resume.Revision);
            _restorable = resume.Station;
            if (resume.LevelEntry != null) SetLevelEntry(resume.LevelEntry);
            else if (Rules.Content.FindStart(resume.Station.Level)?.StationId == resume.Station.StationId)
                SetLevelEntry(resume.Station);
            ConfirmedRevision = resume.Revision; ConfirmedStation = resume.Station.StationId;
            RestorePending = Run.Lives > 0 && Run.Recovery != CampaignRecoveryPhase.GameOver;
            if (RestorePending) Run = new CampaignRunSnapshot(Run.RunId, Run.WorldEpoch, Run.Revision,
                Run.Lives, CampaignRecoveryPhase.Preparing, Run.LastSaveId);
        }
        public ulong NextStorageRevision => checked(Math.Max(StorageRevision, Run.Revision) + 1);
        public void Adopt(CampaignSaveDocument document)
        {
            if (!Rules.Validate(document, out var error) || document.Run.RunId != Run.RunId
                || document.Revision <= StorageRevision) throw new ArgumentException(error);
            Latest = document; Run = document.Run; StorageRevision = document.Revision;
        }
        public void SetInitialStation(CampaignSaveDocument baseline)
        {
            if (Latest != null) return;
            Adopt(baseline); // Solo memoria; llegar nunca publica un guardado.
            _restorable = baseline.Station;
        }
        /// <summary>B5 decide el coste una sola vez y entrega el contador autoritativo completo.</summary>
        public CampaignSaveDocument UpdateRun(CampaignRunSnapshot current)
        {
            if (Latest == null || current.RunId != Run.RunId || current.WorldEpoch < Run.WorldEpoch
                || current.Revision <= Run.Revision || current.Lives > Run.Lives || current.Lives > Rules.Content.MaxLives
                || current.LastSaveId != Run.LastSaveId || _restorable == null) throw new ArgumentException("Contador de vidas obsoleto.");
            var target = Target;
            var persisted = new CampaignRunSnapshot(current.RunId, current.WorldEpoch, current.Revision, current.Lives,
                current.Recovery, target.SaveId);
            var doc = new CampaignSaveDocument(Math.Max(NextStorageRevision, current.Revision), target, persisted, EntryFor(target.Level));
            Adopt(doc); return doc;
        }
        public void RequestRestore()
        {
            if (RestorePending || _restorable == null || Run.Lives == 0 || Run.Recovery == CampaignRecoveryPhase.GameOver)
                throw new InvalidOperationException("Sin estación o campaña agotada.");
            RestorePending = true;
            Run = new CampaignRunSnapshot(Run.RunId, Run.WorldEpoch, checked(Run.Revision + 1), Run.Lives,
                CampaignRecoveryPhase.Preparing, Target.SaveId);
        }
        public CampaignSaveDocument MarkCompleted()
        {
            if (_restorable == null || Latest?.Station.CampaignCompleted == true || RestorePending) return null;
            ulong revision = NextStorageRevision;
            var station = _restorable.WithCompletion(revision);
            var run = new CampaignRunSnapshot(Run.RunId, Run.WorldEpoch, Run.Revision, Run.Lives, Run.Recovery, station.SaveId);
            var document = new CampaignSaveDocument(revision, station, run, EntryFor(station.Level));
            Adopt(document); return document;
        }
        public void Restored(CampaignRunSnapshot run)
        {
            if (!RestorePending || run.RunId != Run.RunId || run.WorldEpoch <= Run.WorldEpoch || run.Lives != Run.Lives)
                throw new ArgumentException("Llegada de restauración obsoleta.");
            Run = new CampaignRunSnapshot(run.RunId, run.WorldEpoch, run.Revision, run.Lives,
                CampaignRecoveryPhase.Playing, run.LastSaveId); RestorePending = false; _restoreTarget = null;
        }
        public void EnterEpoch(ulong epoch)
        {
            if (epoch <= Run.WorldEpoch) return;
            Run = new CampaignRunSnapshot(Run.RunId, epoch, checked(Run.Revision + 1), Run.Lives,
                Run.Recovery, Run.LastSaveId);
        }
        public void Confirm(CampaignSaveDocument written, bool success)
        {
            if (written == null || written.Run.RunId != Run.RunId || written.Revision > StorageRevision)
                throw new ArgumentException("Confirmación de otra sesión.");
            NoticeRevision = checked(NoticeRevision + 1); LastWriteSucceeded = success;
            if (!success || written.Revision <= ConfirmedRevision) return;
            ConfirmedRevision = written.Revision; ConfirmedStation = written.Station.StationId;
            // El documento más reciente puede persistir vidas con una foto anterior a una captura pendiente.
            // Elegir por revisión de almacenamiento, igual que Load, no por revisión histórica de estación.
            _restorable = written.Station;
        }
    }
}
