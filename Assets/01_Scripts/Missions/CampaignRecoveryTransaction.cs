using System;
using Fracture.Contracts;

namespace Fracture.Missions
{
    /// <summary>Protocolo común de persistencia: un cobro y confirmación durable antes de cargar.</summary>
    public sealed class CampaignRecoveryTransaction
    {
        public CampaignRecoveryRules Rules { get; }
        public CampaignSaveDocument Replacement { get; private set; }
        private CampaignSaveDocument _loss;
        public bool Durable { get; private set; }
        public bool WriteFailed { get; private set; }
        public CampaignRecoveryTransaction(double gameOverSeconds) => Rules = new CampaignRecoveryRules(gameOverSeconds);
        public bool Begin(CampaignSaveSession session, PlayerLifeState[] present, bool fullRestart, LevelId level,
            bool loading, double now, Action<CampaignRunSnapshot> persistRun, Action<CampaignSaveDocument> enqueue)
        {
            if (!Rules.Decide(session.Run, present, fullRestart, loading, now, out var next)) return false;
            if (fullRestart && next.Lives > 0) session.SelectLevelEntry(level);
            persistRun(next); // Exactamente una vez por RecoveryId; nunca se vuelve a ejecutar al confirmar E/S.
            _loss = session.Latest;
            if (next.Lives == 0)
            {
                Replacement = session.Rules.NewCampaign(Guid.NewGuid(), session.NextStorageRevision,
                    checked(session.Run.WorldEpoch + 1));
                enqueue(Replacement);
            }
            return true;
        }
        /// <returns>true si la confirmación pertenece a la nueva partida y no a Session.Run.</returns>
        public bool ObserveWritten(CampaignSaveDocument document, bool success)
        {
            if (Replacement != null && document.Run.RunId == Replacement.Run.RunId)
            {
                if (document.Revision == Replacement.Revision && !Durable) { Durable = success; WriteFailed = !success; }
                return true;
            }
            if (_loss != null && document.Run.RunId == _loss.Run.RunId && document.Revision == _loss.Revision)
            { if (!Durable) { if (Replacement == null) Durable = success; WriteFailed = !success; } }
            return false;
        }
        public bool CanLoad(double now)
        {
            if (Durable) Rules.ArmGameOverNotice(now);
            return Rules.CanLoad(now, Durable);
        }
    }
}
