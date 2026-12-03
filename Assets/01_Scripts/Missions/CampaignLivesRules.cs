using Fracture.Contracts;

namespace Fracture.Missions
{
    /// <summary>El identificador crece dentro de la partida; callbacks repetidos nunca cobran dos veces.</summary>
    public sealed class CampaignLivesRules
    {
        private ulong _lastRecovery;
        public bool TrySpend(CampaignRunSnapshot current, ulong recoveryId, out CampaignRunSnapshot next)
        {
            next = current;
            if (recoveryId == 0 || recoveryId <= _lastRecovery || recoveryId <= current.Revision || current.Lives <= 0
                || current.Recovery != CampaignRecoveryPhase.Playing) return false;
            _lastRecovery = recoveryId;
            next = new CampaignRunSnapshot(current.RunId, current.WorldEpoch, checked(current.Revision + 1), current.Lives - 1,
                current.Lives == 1 ? CampaignRecoveryPhase.GameOver : CampaignRecoveryPhase.Preparing, current.LastSaveId);
            return true;
        }
    }
}
