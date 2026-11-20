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

        public void SceneStarted() => LoadingActive = true;
        public void SceneDone() => LoadingActive = false;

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
            if (_quitTaken || string.IsNullOrEmpty(configuredPhase) || !transitioning
                || (configuredPhase == "Loading" && !LoadingActive)
                || (configuredPhase == "VictoryCountdown" && LoadingActive)
                || !string.Equals(configuredPhase, phase, StringComparison.Ordinal)) return false;
            _quitTaken = true;
            return true;
        }
    }
}
