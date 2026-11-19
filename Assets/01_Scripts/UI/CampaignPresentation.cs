using System;
using Fracture.Contracts;

namespace Fracture.UI
{
    public static class CampaignPresentation
    {
        /// <summary>Solo texto. Alcanzar cero en presentación nunca solicita una carga.</summary>
        public static string Format(CampaignSnapshot snapshot, double now)
        {
            if (!snapshot.IsValid || snapshot.State == CampaignState.Playing) return string.Empty;
            string completed = snapshot.Current.Id + " completado";
            string repeat = snapshot.CanRestart ? " — R: repetir " + snapshot.Current.Id : string.Empty;
            switch (snapshot.State)
            {
                case CampaignState.VictoryCountdown:
                    int seconds = (int)Math.Ceiling(Math.Max(0d, snapshot.CountdownUntil - now));
                    return completed + " — " + snapshot.Target.Name + " en " + seconds + "…" + repeat + " — F10: menú";
                case CampaignState.Loading: return "Cargando " + snapshot.Target.Id + "…";
                case CampaignState.Unavailable: return completed + " — " + snapshot.Message + repeat + " — F10: menú";
                case CampaignState.Final: return "Campaña completada" + repeat + " — F10: menú";
                default: return string.Empty;
            }
        }
    }
}
