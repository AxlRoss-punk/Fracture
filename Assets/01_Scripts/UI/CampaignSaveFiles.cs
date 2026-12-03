using System;
using System.IO;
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
            return new CampaignSaveStore(new CampaignFileSlotStorage(Path.Combine(Application.persistentDataPath,
                "CampaignSaves", folder)), validate, true, qa ? qaPrefix : CampaignSaveStore.DefaultPrefix);
        }
    }
}
