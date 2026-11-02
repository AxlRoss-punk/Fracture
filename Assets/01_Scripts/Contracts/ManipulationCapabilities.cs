using System;

namespace Fracture.Contracts
{
    [Flags]
    public enum ManipulationCapabilities
    {
        None = 0,
        Push = 1,
        Gravity = 2
    }
}
