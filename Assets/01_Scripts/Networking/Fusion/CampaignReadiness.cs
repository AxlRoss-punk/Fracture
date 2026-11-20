using Fracture.Contracts;

namespace Fracture.Networking.FusionAdapter
{
    public static class CampaignReadiness
    {
        /// <summary>Un compañero lento también puede llegar a un nivel ya terminado y participar en R.</summary>
        public static bool CanConfirmArrival(CampaignState phase)
            => phase == CampaignState.Playing || phase == CampaignState.VictoryCountdown
                || phase == CampaignState.Unavailable || phase == CampaignState.Final;

        /// <summary>El compañero lento no bloquea al host; el mundo y el jugador host sí deben estar listos.</summary>
        public static bool CanAccept(CampaignState phase, bool sceneBound, bool hostReady, bool missionAccepts)
            => phase == CampaignState.Playing && sceneBound && hostReady && missionAccepts;

        /// <summary>Crear al host y recrear miembros admitidos no constituye una admisión nueva.</summary>
        public static bool CanSpawnMember(bool localHost, bool existingMember, bool admissionOpen)
            => localHost || existingMember || admissionOpen;

        public static bool MatchesArrival(LevelId current, ulong epoch, ulong operation, LevelId receivedLevel,
            ulong receivedEpoch, ulong receivedOperation, ulong avatarEpoch)
            => epoch > 0 && current != LevelId.None && current == receivedLevel && epoch == receivedEpoch
                && epoch == avatarEpoch && operation == receivedOperation;
    }
}
