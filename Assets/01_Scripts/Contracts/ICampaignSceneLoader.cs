using System;

namespace Fracture.Contracts
{
    /// <summary>Puerto local asíncrono. Terminar la carga no confirma misión/avatar ni concede progreso.</summary>
    public interface ICampaignSceneLoader
    {
        bool CanLoad(string scenePath);
        void Load(string scenePath, Action<bool> completed);
    }
}
