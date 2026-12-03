using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    [CreateAssetMenu(menuName = "Fracture/Campaign Feature Data")]
    public sealed class CampaignFeatureData : ScriptableObject
    {
        [Serializable]
        public sealed class CatalogEntry
        {
            public string Id;
            [Tooltip("Firma canónica positiva del catálogo. Cambiar al modificar recetas o reglas compartidas.")]
            public ulong Signature;
        }
        [SerializeField] private CampaignRuleset _ruleset = CampaignRuleset.D058;
        [SerializeField] private string _contentVersion = "D058.1";
        [SerializeField] private CampaignSystems _systems = CampaignSystems.None;
        [SerializeField] private int _parts = 9, _weapons = 3, _grenades = 1, _players = 2, _milestones = 8;
        [SerializeField] private CatalogEntry[] _catalogs = Array.Empty<CatalogEntry>();
        public CampaignFeatureProfile CreateProfile()
        {
            if (_ruleset == CampaignRuleset.Legacy) return CampaignFeatureProfile.Legacy;
            if (_ruleset != CampaignRuleset.D058 || _catalogs == null)
                throw new ArgumentException("Perfil de campaña desconocido o sin catálogos.");
            var stamps = new CampaignCatalogStamp[_catalogs.Length];
            for (int i = 0; i < stamps.Length; ++i)
            {
                var row = _catalogs[i];
                if (row == null || row.Signature == 0) throw new ArgumentException("Falta una firma de catálogo D-058.");
                stamps[i] = new CampaignCatalogStamp(row.Id, row.Signature);
            }
            return new CampaignFeatureProfile(_contentVersion, _systems, stamps,
                _parts, _weapons, _grenades, _players, _milestones);
        }
    }
}
