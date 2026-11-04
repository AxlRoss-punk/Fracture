using UnityEngine;

namespace Fracture.Contracts
{
    /// <summary>Comprueba la cápsula en una pose de la raíz, ignorando triggers y al propio jugador.</summary>
    public interface IPlayerPoseWorld
    {
        bool IsPoseFree(PlayerId player, in Pose pose);
    }
}
