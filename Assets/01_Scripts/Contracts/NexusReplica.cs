namespace Fracture.Contracts
{
    /// <summary>Reconstrucción por valor y descarte de épocas/versiones antiguas; no ejecuta reglas.</summary>
    public sealed class NexusReplica
    {
        public bool HasSnapshot { get; private set; }
        public NexusSnapshot Snapshot { get; private set; }
        public bool TryApply(NexusSnapshot state)
        {
            if (state.Epoch == 0 || state.Phase > NexusPhase.Stopped || state.WestShutter > NexusShutter.ClosePending
                || state.EastShutter > NexusShutter.ClosePending || state.Screen > NexusScreen.Cancelled
                || state.CounterweightAction > NexusAction.Executing || state.DefenceAction > NexusAction.Executing
                || state.Rejection > NexusRejection.Armour || state.Impacts < 0 || state.Impacts > 2
                || !Progress(state.WestProgress) || !Progress(state.EastProgress)
                || !NexusSettings.Finite(state.ScreenHeight) || state.ScreenHeight < 0
                || !NexusSettings.VectorFinite(state.CounterweightPosition)
                || (state.Phase != NexusPhase.F1 && (!state.WestSealed || !state.EastSealed))
                || state.Shield != (state.Phase == NexusPhase.F1)
                || (state.Phase == NexusPhase.Stopped && state.Impacts != 2)) return false;
            if (HasSnapshot && (state.Epoch < Snapshot.Epoch || (state.Epoch == Snapshot.Epoch
                && (state.Version <= Snapshot.Version || state.Tick < Snapshot.Tick || state.Phase < Snapshot.Phase
                    || state.Impacts < Snapshot.Impacts || (Snapshot.WestSealed && !state.WestSealed)
                    || (Snapshot.EastSealed && !state.EastSealed))))) return false;
            Snapshot = state; HasSnapshot = true; return true;
        }
        private static bool Progress(float n) => NexusSettings.Finite(n) && n >= 0 && n <= 1;
    }
}
