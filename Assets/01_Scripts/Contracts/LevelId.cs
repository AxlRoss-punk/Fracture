namespace Fracture.Contracts
{
    /// <summary>Identidad de contenido estable; nunca es un índice de Build Settings.</summary>
    public enum LevelId { None = 0, N1 = 1, N2 = 2, N3 = 3, N4 = 4, N5 = 5 }

    public enum RestartDuringCountdown { RestartsLevel = 0, Ignored = 1 }
}
