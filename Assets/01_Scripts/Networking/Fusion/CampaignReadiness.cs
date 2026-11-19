using Fracture.Contracts;

namespace Fracture.Networking.FusionAdapter
{
    public static class CampaignReadiness
    {
        /// <summary>El compañero lento no bloquea al host; el mundo y el jugador host sí deben estar listos.</summary>
        public static bool CanAccept(CampaignState phase, bool sceneBound, bool hostReady, bool missionAccepts)
            => phase == CampaignState.Playing && sceneBound && hostReady && missionAccepts;

        public static bool MatchesArrival(LevelId current, ulong epoch, ulong operation, LevelId receivedLevel,
            ulong receivedEpoch, ulong receivedOperation, ulong avatarEpoch)
            => epoch > 0 && current != LevelId.None && current == receivedLevel && epoch == receivedEpoch
                && epoch == avatarEpoch && operation == receivedOperation;
    }
}
