using System;
using Fracture.Contracts;

namespace Fracture.Missions
{
    /// <summary>Una decisión de equipo DESPUÉS de todo el daño y ANTES de cualquier reaparición.</summary>
    public sealed class CampaignRecoveryRules
    {
        private readonly CampaignLivesRules _lives = new CampaignLivesRules();
        private readonly double _gameOverSeconds;
        public ulong RecoveryId { get; private set; }
        public CampaignRecoveryCause Cause { get; private set; }
        public double Until { get; private set; }
        public bool Pending { get; private set; }
        public bool IsGameOver { get; private set; }
        public CampaignRecoveryRules(double gameOverSeconds)
        {
            if (!double.IsFinite(gameOverSeconds) || gameOverSeconds <= 0) throw new ArgumentException("Aviso de game over inválido.");
            _gameOverSeconds = gameOverSeconds;
        }
        public bool Decide(CampaignRunSnapshot run, PlayerLifeState[] present, bool fullRestart, bool loading,
            double now, out CampaignRunSnapshot next)
        {
            next = run;
            if (Pending || loading || !double.IsFinite(now) || now < 0 || run.Recovery != CampaignRecoveryPhase.Playing
                || present == null || present.Length == 0) return false;
            bool active = Array.Exists(present, s => s == PlayerLifeState.Active);
            if (!fullRestart && active) return false;
            ulong id = checked(Math.Max(RecoveryId, run.Revision) + 1);
            if (!_lives.TrySpend(run, id, out next)) return false;
            RecoveryId = id; Cause = fullRestart ? CampaignRecoveryCause.LevelRestart : CampaignRecoveryCause.TeamDown;
            Pending = true; IsGameOver = next.Lives == 0; Until = 0; return true;
        }
        public void ArmGameOverNotice(double now)
        { if (Pending && IsGameOver && Until == 0) Until = now + _gameOverSeconds; }
        public bool CanLoad(double now, bool durable) => Pending && durable && (!IsGameOver || (Until > 0 && now >= Until));
    }
}
