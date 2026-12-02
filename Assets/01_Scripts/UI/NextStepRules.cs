using Fracture.Contracts;

namespace Fracture.UI
{
    /// <summary>Solo presentación. No impone orden a objetivos ni consulta el mundo físico.</summary>
    public static class NextStepRules
    {
        public static string Evaluate(GuidanceLevel level, NextStepTexts texts, MissionSnapshot? mission,
            MagnetismState? mechanism = null, NexusSnapshot? nexus = null, DeviceAssemblySnapshot? device = null)
        {
            if (texts == null || !mission.HasValue || mission.Value.Count == 0 || mission.Value.IsCompleted)
                return string.Empty;
            MissionSnapshot state = mission.Value;
            string assembly = device.HasValue ? DevicePresentation.NextStep(device.Value) : string.Empty;
            if (assembly.Length > 0) return assembly;
            if (state.ExitOpen) return texts.Exit ?? string.Empty;
            if (!state.First.IsActivated) return texts.First ?? string.Empty;

            if (level == GuidanceLevel.N2 && !state.Second.IsActivated)
            {
                if (!mechanism.HasValue) return texts.SecondWithoutMechanism ?? string.Empty;
                if (!GateIsOpen(mechanism.Value)) return texts.OpenMechanism ?? string.Empty;
            }

            // N3 tiene tres hitos: A+B no bastan para enviar al jugador a la salida.
            // Una foto de NEXUS de otra época no sustituye al progreso de esta misión.
            if (level == GuidanceLevel.N3 && nexus.HasValue && nexus.Value.Epoch == state.Epoch)
            {
                switch (nexus.Value.Phase)
                {
                    case NexusPhase.F1: return texts.NexusCooling ?? string.Empty;
                    case NexusPhase.Transition: return texts.NexusTransition ?? string.Empty;
                    case NexusPhase.F2: return texts.NexusImpact ?? string.Empty;
                    case NexusPhase.Stopped: return texts.AwaitConfirmation ?? string.Empty;
                }
            }
            return (!state.Second.IsActivated ? texts.Second : texts.Remaining) ?? string.Empty;
        }

        // Durante el cierre pendiente el panel sigue abierto por seguridad, también sin captura.
        public static bool GateIsOpen(MagnetismState state) => state.MechanismActive || state.GateClosePending;
    }
}
