using UnityEngine;

namespace Fracture.Contracts
{
    public interface ICampaignEnemyRestore
    {
        EntityId PersistentEnemyId { get; }
        bool IsPersistentlyNeutralized { get; }
        bool CanRestoreEnemy { get; }
        void RestoreNeutralizedSilently();
    }
    public interface ICampaignMechanismPersistence
    {
        ulong PersistentMechanismId { get; }
        bool MatchesPose(ulong poseId, Vector3 position, Vector3 euler);
        bool TryCapture(out CampaignMechanismState state);
        bool CanRestore(CampaignMechanismState state);
        void Restore(CampaignMechanismState state);
    }
    /// <summary>B6 implementa el estado transitorio y las alternativas/ciclos; su ausencia bloquea Grenades+ManualSaves.</summary>
    public interface ICampaignSaveTransientState
    {
        bool GrenadeInFlight { get; }
        CampaignPartRecovery[] CapturePartRecoveries();
        void RestorePartRecoveries(CampaignPartRecovery[] recoveries);
    }
}
