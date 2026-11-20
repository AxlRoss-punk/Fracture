using System;
using System.Globalization;

namespace Fracture.Contracts
{
    /// <summary>Plan QA: primera pulsación tras victoria (D-028); HoldTicks solo mide la observación en destino.</summary>
    public sealed class CampaignQaTickPlan
    {
        public long Deadline { get; private set; }
        public long PressTick { get; private set; }
        public int HoldTicks { get; private set; }
        public long ReleaseTick { get; private set; }
        public bool StartsInDestination { get; private set; }
        public CampaignQaTickPlan(long deadline, double restartHold, double delta, int offset)
            : this(deadline, DurationTicks(restartHold, delta), offset) { }
        public CampaignQaTickPlan(long deadline, int holdTicks, int offset)
        {
            if (holdTicks < 1) throw new ArgumentOutOfRangeException("holdTicks");
            HoldTicks = holdTicks;
            Deadline = deadline;
            PressTick = checked(deadline + offset);
            if (PressTick < 1) throw new ArgumentOutOfRangeException("deadline");
        }
        // Una R nueva en destino debe soltarse antes de CheckpointHold. La R que ya
        // estaba pulsada al llegar conserva la observación larga de bloqueo de época.
        public void ObserveArrival(long arrivalTick, int checkpointTicks)
        {
            if (arrivalTick < 1 || checkpointTicks < 2) throw new ArgumentOutOfRangeException("arrivalTick");
            StartsInDestination = PressTick >= arrivalTick;
            ReleaseTick = StartsInDestination ? checked(PressTick + Math.Max(1, (checkpointTicks - 1) / 2)) : 0;
        }
        public bool Held(long tick) { return tick >= PressTick && (ReleaseTick == 0 || tick < ReleaseTick); }
        public static int DurationTicks(double duration, double delta)
        {
            if (double.IsNaN(duration) || double.IsInfinity(duration) || duration <= 0
                || double.IsNaN(delta) || double.IsInfinity(delta) || delta <= 0)
                throw new ArgumentOutOfRangeException("duration");
            return checked((int)Math.Ceiling(duration / delta));
        }
    }

    /// <summary>Buzón QA secuenciado. Archivo completo «id comando»; nunca ejecuta dos veces un id.</summary>
    public sealed class CampaignQaControl
    {
        public int LastId { get; private set; }
        public bool LoadingActive { get; private set; }
        private bool _quitTaken;
        private bool _windowTaken;
        private bool _transitionStarted;
        private double _retryStart = double.NaN, _retryHold;
        public bool RetryActive { get; private set; }

        // Solo genera el botón QA: el umbral y la decisión siguen en RetryHold/NetLife.
        public void BeginRetry(double restartHold)
        {
            if (double.IsNaN(restartHold) || double.IsInfinity(restartHold) || restartHold <= 0)
                throw new ArgumentOutOfRangeException(nameof(restartHold));
            _retryStart = double.NaN; _retryHold = restartHold + 2; RetryActive = true;
        }
        public void EndRetry() => RetryActive = false;
        public bool RetryHeld(in SimulationStep step)
        {
            if (!RetryActive) return false;
            if (double.IsNaN(_retryStart)) _retryStart = step.Time;
            double elapsed = step.Time - _retryStart;
            // Liberación inicial para desbloquear la época actual; luego una sola pulsación.
            return elapsed >= 0.5 && elapsed < 0.5 + _retryHold;
        }

        public void SceneStarted(bool transitioning = true)
        {
            LoadingActive = true;
            _transitionStarted |= transitioning;
        }
        public void SceneDone() => LoadingActive = false;

        // El callback real prevalece sobre el snapshot, que Fusion puede publicar después.
        private bool IsAt(string target, string phase, bool transitioning) => transitioning
            && (target == "Loading" ? LoadingActive
                : target == "VictoryCountdown" && !LoadingActive && !_transitionStarted && phase == "VictoryCountdown");

        public bool TakeWindowAt(string target, string phase, bool transitioning, bool solo, int milliseconds)
        {
            if (_windowTaken || !solo || milliseconds <= 0 || !IsAt(target, phase, transitioning)) return false;
            _windowTaken = true;
            return true;
        }

        public void ResetTransition()
        {
            LoadingActive = _quitTaken = _windowTaken = _transitionStarted = false;
        }

        public bool TryTake(string text, out string command)
        {
            command = null;
            if (string.IsNullOrWhiteSpace(text)) return false;
            var parts = text.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2 || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int id)
                || id <= LastId || (parts[1] != "menu" && parts[1] != "new" && parts[1] != "continue"
                    && parts[1] != "join" && parts[1] != "quit" && parts[1] != "mutate" && parts[1] != "sample"
                    && parts[1] != "retry")) return false;
            LastId = id;
            command = parts[1];
            return true;
        }

        public bool TakeQuitAt(string configuredPhase, string phase, bool transitioning)
        {
            if (_quitTaken || !IsAt(configuredPhase, phase, transitioning)) return false;
            _quitTaken = true;
            return true;
        }
    }
}
