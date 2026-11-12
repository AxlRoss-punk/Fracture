using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Entrada que cada cliente envía al host por tick (F3-04). Solo intención: el host decide el movimiento.
    /// </summary>
    public struct NetPlayerInput : INetworkInput
    {
        public const int ButtonJump = 0;
        public const int ButtonSprint = 1;

        public Vector2 Move;      // x derecha, y adelante; magnitud <= 1
        public float Yaw;         // grados, absoluto
        public NetworkButtons Buttons;
    }
}
