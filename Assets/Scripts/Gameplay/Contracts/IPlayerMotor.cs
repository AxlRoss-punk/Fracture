namespace Fracture.Contracts
{
    /// <summary>Motor conducido por la composición offline o la autoridad de red.</summary>
    public interface IPlayerMotor
    {
        /// <summary>Aplica un paso válido una sola vez. No captura entrada ni elige reloj.</summary>
        void Simulate(in PlayerInputFrame input, in SimulationStep step);
    }
}
