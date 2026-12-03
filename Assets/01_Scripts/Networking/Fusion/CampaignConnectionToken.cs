using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Fracture.Contracts;
using Fracture.Missions;

namespace Fracture.Networking.FusionAdapter
{
    public static class CampaignConnectionToken
    {
        // Se compara el catálogo incluido, no solo nombres o niveles escritos en disco.
        public static byte[] Create(CampaignData catalog, Func<CampaignLevel, int> sceneIndex, bool campaign = true)
            => CreateWithProfile(catalog, sceneIndex, campaign, null);
        public static byte[] CreateWithProfile(CampaignData catalog, Func<CampaignLevel, int> sceneIndex, bool campaign,
            CampaignFeatureProfile profile = null)
        {
            var content = new StringBuilder("fracture/fusion-host/campaign/2|");
            content.Append(campaign).Append('|');
            if (catalog == null) content.Append("banco-sin-campana");
            else
            {
                if (!catalog.IsValid) throw new ArgumentException("Catálogo inválido.");
                content.Append(catalog.CampaignId).Append('|').Append(catalog.NetworkContentVersion)
                    .Append('|').Append(catalog.VictoryCountdownSeconds.ToString("R", CultureInfo.InvariantCulture))
                    .Append('|').Append((int)catalog.RestartDuringCountdown)
                    .Append('|').Append(catalog.NetworkPreparationSeconds.ToString("R", CultureInfo.InvariantCulture));
                for (int i = 0; i < catalog.Count; ++i)
                {
                    CampaignLevel level = catalog.GetLevel(i);
                    content.Append('|').Append((int)level.Id).Append(':').Append(level.ScenePath)
                        .Append(':').Append(level.Enabled).Append(':').Append(level.IsFinal)
                        .Append(':').Append(sceneIndex(level));
                }
            }
            // Legacy conserva exactamente el token anterior. La firma D058 incluye recetas y reglas compartidas.
            if (profile != null && profile.Ruleset != CampaignRuleset.Legacy)
                content.Append("|features/1|").Append((int)profile.Ruleset).Append('|')
                    .Append(profile.Signature.ToString(CultureInfo.InvariantCulture));
            using (var hash = SHA256.Create()) return hash.ComputeHash(Encoding.UTF8.GetBytes(content.ToString()));
        }
        public static bool Matches(byte[] expected, byte[] received)
        {
            if (expected == null || received == null || expected.Length != received.Length) return false;
            for (int i = 0; i < expected.Length; ++i) if (expected[i] != received[i]) return false;
            return true;
        }
    }
}
