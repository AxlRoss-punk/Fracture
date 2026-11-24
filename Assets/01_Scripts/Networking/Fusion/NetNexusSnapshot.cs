using Fracture.Contracts;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Capacidad fija: dos rejillas, dos persianas, una pantalla, un K y una defensa.</summary>
    public struct NetNexusSnapshot : INetworkStruct
    {
        public ulong Epoch, Tick, Version, PhaseUntil, StunnedUntil, ActionUntil, DefenceUntil, RejectionUntil;
        public NetworkBool Started, WestSealed, EastSealed, Shield, DefenceActivated;
        public byte Phase, WestShutter, EastShutter, Screen, CounterweightAction, DefenceAction, Rejection;
        public int Impacts;
        public float WestProgress, EastProgress, ScreenHeight;
        public Vector3 CounterweightPosition;
        public static NetNexusSnapshot From(NexusSnapshot s) => new NetNexusSnapshot
        {
            Epoch = s.Epoch, Tick = s.Tick, Version = s.Version, PhaseUntil = s.PhaseUntil, StunnedUntil = s.StunnedUntil,
            ActionUntil = s.ActionUntil, DefenceUntil = s.DefenceUntil, RejectionUntil = s.RejectionUntil,
            Started = s.Started, WestSealed = s.WestSealed, EastSealed = s.EastSealed, Shield = s.Shield,
            DefenceActivated = s.DefenceActivated, Phase = (byte)s.Phase, WestShutter = (byte)s.WestShutter,
            EastShutter = (byte)s.EastShutter, Screen = (byte)s.Screen, CounterweightAction = (byte)s.CounterweightAction,
            DefenceAction = (byte)s.DefenceAction, Rejection = (byte)s.Rejection, Impacts = s.Impacts,
            WestProgress = s.WestProgress, EastProgress = s.EastProgress, ScreenHeight = s.ScreenHeight,
            CounterweightPosition = s.CounterweightPosition
        };
        public NexusSnapshot ToSnapshot() => new NexusSnapshot
        {
            Epoch = Epoch, Tick = Tick, Version = Version, PhaseUntil = PhaseUntil, StunnedUntil = StunnedUntil,
            ActionUntil = ActionUntil, DefenceUntil = DefenceUntil, RejectionUntil = RejectionUntil,
            Started = Started, WestSealed = WestSealed, EastSealed = EastSealed, Shield = Shield,
            DefenceActivated = DefenceActivated, Phase = (NexusPhase)Phase, WestShutter = (NexusShutter)WestShutter,
            EastShutter = (NexusShutter)EastShutter, Screen = (NexusScreen)Screen,
            CounterweightAction = (NexusAction)CounterweightAction, DefenceAction = (NexusAction)DefenceAction,
            Rejection = (NexusRejection)Rejection, Impacts = Impacts, WestProgress = WestProgress, EastProgress = EastProgress,
            ScreenHeight = ScreenHeight, CounterweightPosition = CounterweightPosition
        };
    }
}
