using System;
using System.Globalization;

namespace Fracture.Contracts
{
    /// <summary>Buzón QA secuenciado. Archivo completo «id comando»; nunca ejecuta dos veces un id.</summary>
    public sealed class CampaignQaControl
    {
        public int LastId { get; private set; }
        public bool LoadingActive { get; private set; }
        private bool _quitTaken;
        private bool _windowTaken;
        private bool _transitionStarted;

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
                    && parts[1] != "join" && parts[1] != "quit" && parts[1] != "mutate" && parts[1] != "sample")) return false;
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
