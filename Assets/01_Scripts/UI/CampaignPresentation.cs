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
                    string transition = CampaignStory.Transition(snapshot.Target.Id);
                    return completed + " — " + snapshot.Target.Name + " en " + seconds + "…" + repeat + " — F10: menú"
                        + (string.IsNullOrEmpty(transition) ? string.Empty : "\n" + transition);
                case CampaignState.Loading: return "Cargando " + snapshot.Target.Id + "…";
                case CampaignState.Unavailable: return completed + " — " + snapshot.Message + repeat + " — F10: menú";
                case CampaignState.Final:
                    string ending = CampaignStory.EndingFor(snapshot.Current.Id);
                    return (string.IsNullOrEmpty(ending) ? string.Empty : ending + "\n")
                        + "Campaña completada" + repeat + " — F10: menú";
                default: return string.Empty;
            }
        }
    }
}
