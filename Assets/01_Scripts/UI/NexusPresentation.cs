using Fracture.Contracts;

namespace Fracture.UI
{
    public static class NexusPresentation
    {
        public static string Phase(NexusSnapshot state)
        {
            switch (state.Phase)
            {
                case NexusPhase.Transition: return "Refrigeración sellada";
                case NexusPhase.F2: return "NEXUS — Fase 2";
                case NexusPhase.Stopped: return "NEXUS detenido";
                default: return "NEXUS — Fase 1";
            }
        }
        public static string Rejection(NexusRejection reason)
        {
            switch (reason)
            {
                case NexusRejection.TooLight: return "Demasiado ligera para sellar";
                case NexusRejection.Armour: return "Blindaje: golpea la banda superior";
                default: return string.Empty;
            }
        }
    }
}
