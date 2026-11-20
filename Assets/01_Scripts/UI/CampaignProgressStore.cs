using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    /// <summary>Preferencias locales pequeñas; los ensayos inyectan una clave distinta de producción.</summary>
    public sealed class CampaignProgressStore : ICampaignProgressStore
    {
        public const string DefaultKey = "fracture.campaign.progress.v1";
        public string Key { get; }
        /// <summary>La opción CLI prevalece sobre el inspector, también al volver al menú o cambiar de escena.</summary>
        public static CampaignProgressStore ForCampaign(string configuredQaKey)
        {
            string key = CampaignQaCommandLine.Current.ResolveProgressKey(configuredQaKey);
            return new CampaignProgressStore(string.IsNullOrWhiteSpace(key) ? DefaultKey : key);
        }
        public CampaignProgressStore(string key = DefaultKey)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Clave de progreso vacía.", nameof(key));
            Key = key;
        }
        public string Read() => PlayerPrefs.GetString(Key, string.Empty);
        public void Write(string value) => PlayerPrefs.SetString(Key, value);
        public void Save() => PlayerPrefs.Save();
    }
}
