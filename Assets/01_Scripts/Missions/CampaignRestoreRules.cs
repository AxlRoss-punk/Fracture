using System;
using Fracture.Contracts;

namespace Fracture.Missions
{
    /// <summary>Datos para el conductor existente; no es otro coordinador ni carga escenas.</summary>
    public sealed class CampaignRestorePlan
    {
        public CampaignStationSnapshot Station { get; }
        public CampaignRestoreRequest Request { get; }
        private readonly ulong[] _poses;
        public ulong[] CandidatePlayerPoses => (ulong[])_poses.Clone();
        internal CampaignRestorePlan(CampaignStationSnapshot station, CampaignRestoreRequest request, ulong[] poses)
        { Station = station; Request = request; _poses = (ulong[])poses.Clone(); }
        /// <summary>El adaptador usa su cargador asíncrono y OperationId existentes. D-058 no escribe v1 por llegada.</summary>
        public CampaignLaunchContext Arrival(ulong operationId)
            => new CampaignLaunchContext(Station.LaunchRunId, Station.CampaignId, Station.Level,
                Request.Run.WorldEpoch, operationId, writesProgress: false, requireRetryRelease: true);
    }

    public sealed class CampaignRestoreRules
    {
        private readonly CampaignSaveRules _saves;
        private readonly ulong _runId;
        private ulong _lastPlannedEpoch;
        public CampaignRestoreRules(CampaignSaveRules saves, ulong runId)
        {
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            if (runId == 0) throw new ArgumentException("Partida sin identidad.");
            _runId = runId;
        }

        /// <summary>La intención pertenece a la época actual; la foto de estación puede ser histórica.
        /// Un plan aceptado se entrega una vez. Si Prepare falla, reintentar ese mismo plan en B0.
        /// Las vidas proceden del contador vigente, nunca de document.Run ni de la estación.</summary>
        public bool TryPlan(in CampaignActionContext intent, CampaignRunSnapshot current,
            CampaignSaveDocument document, PlayerId actor, ulong actorGeneration, PlayerId host,
            ulong hostGeneration, float safeHealth, out CampaignRestorePlan plan, out string diagnostic,
            PlayerId companion = default, ulong companionGeneration = 0)
        {
            plan = null; diagnostic = "Restauración obsoleta o no disponible.";
            if (current.RunId != _runId || !intent.Matches(_runId, current.WorldEpoch, actor, actorGeneration)
                || current.WorldEpoch <= _lastPlannedEpoch || current.WorldEpoch == ulong.MaxValue
                || current.Revision == ulong.MaxValue || current.Lives <= 0
                || (current.Recovery != CampaignRecoveryPhase.Playing && current.Recovery != CampaignRecoveryPhase.Preparing)
                || document == null || document.Station.RunId != current.RunId
                || current.Lives > _saves.Content.MaxLives || current.WorldEpoch < document.Run.WorldEpoch
                || current.Revision < document.Run.Revision
                || current.LastSaveId != document.Station.SaveId || !host.IsValid || hostGeneration == 0
                || !float.IsFinite(safeHealth) || safeHealth <= 0
                || (companion.IsValid && (companion == host || companionGeneration == 0))) return false;
            if (!_saves.Validate(document, out diagnostic)) return false;
            var run = new CampaignRunSnapshot(current.RunId, current.WorldEpoch + 1, current.Revision + 1,
                current.Lives, CampaignRecoveryPhase.Restoring, current.LastSaveId);
            var request = new CampaignRestoreRequest(run,
                document.Station.ToRestoreRecord(host, hostGeneration, safeHealth, companion, companionGeneration));
            plan = new CampaignRestorePlan(document.Station, request,
                _saves.Content.FindStation(document.Station.StationId).PlayerPoseIds);
            _lastPlannedEpoch = current.WorldEpoch; diagnostic = ""; return true;
        }
    }
}
