using Fracture.Contracts;
using UnityEngine;

namespace Fracture.QA
{
    /// <summary>Marca errores nativos durante toda la corrida, también después de cerrar el plan N1.</summary>
    public static class CampaignQaLogMonitor
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            Application.logMessageReceived -= OnLog;
            if (CampaignQaCommandLine.Current.Requested)
            {
                Application.logMessageReceived += OnLog;
                Debug.Log("[QA-Campaign-Monitor] active");
                if (CampaignQaCommandLine.Current.D058) D058QaRuntime.Boot();
                else CampaignQaRuntime.Boot();
            }
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                Debug.Log("[QA-Campaign-Error] " + type + ": " + message);
            else CampaignQaRuntime.ObserveTrace(message);
        }
    }
}
