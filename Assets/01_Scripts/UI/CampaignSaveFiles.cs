using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Fracture.UI
{
    public static class CampaignSaveFiles
    {
        public static CampaignSaveStore Open(string campaignId, CampaignSaveValidator validate, string qaPrefix = null)
        {
            bool qa = !string.IsNullOrEmpty(qaPrefix);
            if (qa && !qaPrefix.StartsWith(CampaignSaveStore.DefaultPrefix + "qa.", StringComparison.Ordinal))
                throw new ArgumentException("QA requiere un prefijo v2.qa dedicado.");
            string key = campaignId + (qa ? ":" + qaPrefix : "");
            string folder = BitConverter.ToString(Encoding.UTF8.GetBytes(key)).Replace("-", "");
            // Solo el espacio nuevo B8: no cambiar la ubicación del respaldo ni de los guardados anteriores.
            if (qa && qaPrefix.StartsWith("fracture.campaign.save.v2.qa.D058.", StringComparison.Ordinal))
                using (var sha = SHA256.Create())
                    folder = "D058-" + BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(key)), 0, 16).Replace("-", "");
            return new CampaignSaveStore(new CampaignFileSlotStorage(Path.Combine(Application.persistentDataPath,
                "CampaignSaves", folder)), validate, true, qa ? qaPrefix : CampaignSaveStore.DefaultPrefix);
        }
    }
}
