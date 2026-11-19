namespace Fracture.Contracts
{
    /// <summary>Puerto optativo, no serializado. Sin argumentos QA permanece null.</summary>
    public interface IScriptedPlayerInput
    {
        PlayerInputFrame Sample(in SimulationStep step);
    }

    /// <summary>El plan de teletransporte usa cada tick recogido, incluso en un lote de Fusion.</summary>
    public interface IScriptedInputClock
    {
        bool UseInputTick { get; }
    }

    /// <summary>Botón QA mantenido para transportar un único flanco entre polls de Fusion.</summary>
    public interface IScriptedAbilityHold
    {
        bool AbilityHeld { get; }
    }

    public interface ISimulationObserver
    {
        void BeforeStep(in SimulationStep step);
        void InputConsumed(in PlayerInputFrame input, in SimulationStep step, ulong player);
        void AfterStep(in SimulationStep step);
        void AuthorityEvent(string name, string actor, string target, string value,
            UnityEngine.Vector3 position, string detail, int sourceTick, int sequence);
    }

    public static class SimulationInstrumentation
    {
        public static ISimulationObserver Observer;
        public static IScriptedPlayerInput BootInput;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { Observer = null; BootInput = null; }
    }
}
