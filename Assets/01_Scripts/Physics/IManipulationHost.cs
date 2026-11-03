using Fracture.Contracts;

namespace Fracture.Physics
{
    /// <summary>Cede la pose a la física antes de aplicar una habilidad. True exige un cuerpo dinámico.</summary>
    public interface IManipulationHost
    {
        bool PrepareForManipulation(ManipulationCapabilities kind);
    }
}
