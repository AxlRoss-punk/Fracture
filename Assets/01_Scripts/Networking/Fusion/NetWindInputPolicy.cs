using Fracture.Contracts;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Validación compartida por despacho y cierre del lote; sin dependencias del runner.</summary>
    public static class NetWindInputPolicy
    {
        public static bool CanActivate(NetPlayerInput input, DeviceAssemblySnapshot device, AbilityKind kind)
            => input.DeviceEpoch == device.Epoch && device.Allows(kind)
                && input.TrySelection(out var selection) && selection == kind;
        public static bool MatchesFeatures(in NetPlayerInput input, CampaignFeatureProfile profile, ulong runId, ulong epoch)
            => profile != null && (profile.Ruleset == CampaignRuleset.Legacy
                || (input.FeatureSignature == profile.Signature && input.RunId == runId && runId != 0
                    && input.WorldEpoch == epoch && epoch != 0));
        public static bool CanAct(NetPlayerInput input, bool active, bool ready, bool completed, bool restarting,
            int lifeGeneration, ulong campaignEpoch) => active && ready && !completed && !restarting
                && input.Capturing && input.MatchesContext(lifeGeneration, campaignEpoch);

        /// <summary>Un tick sin entrada (paquete perdido o tardío) no rearma: solo conserva el bloqueo que ya hubiera.
        /// Las fronteras reales (captura, vida, misión) siguen exigiendo liberación.</summary>
        public static bool WaitingAfterMissingInput(bool waiting) => waiting;

        /// <summary>Un límite de captura/vida/misión requiere una liberación observada; mantener clic no rearma.</summary>
        public static bool SkipActions(NetPlayerInput input, bool waiting, out bool stillWaiting)
        {
            stillWaiting = waiting && (input.Buttons.IsSet(NetPlayerInput.ButtonFire)
                || input.Buttons.IsSet(NetPlayerInput.ButtonMagneticRemove) || input.Buttons.IsSet(NetPlayerInput.ButtonMagneticReset)
                || input.Buttons.IsSet(NetPlayerInput.ButtonGrenadePrepare) || input.Buttons.IsSet(NetPlayerInput.ButtonGrenadeThrow));
            return waiting;
        }
    }

    /// <summary>Base de resultados de presentación. La entrada tardía y una época nueva no emiten historia.</summary>
    public sealed class NetWindResultCursor
    {
        private bool _observed;
        private ulong _epoch;
        private uint _version;
        public bool Observe(ulong worldEpoch, ulong resultEpoch, uint version)
        {
            bool emit = _observed && _epoch == worldEpoch && _version != version && resultEpoch == worldEpoch;
            _observed = true; _epoch = worldEpoch; _version = version;
            return emit;
        }
    }
}
