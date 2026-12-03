using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class PlayerHealthSceneConfig : MonoBehaviour
    {
        [SerializeField] private PlayerHealthData _data;
        [SerializeField] private PlayerHazardData[] _hazardCatalog = Array.Empty<PlayerHazardData>();
        [SerializeField] private PlayerHazardVolume[] _hazards = Array.Empty<PlayerHazardVolume>();
        public PlayerHealthData Data => _data;
        public PlayerHealthSettings Settings => _data ? _data.Capture() : throw new ArgumentException("Falta PlayerHealthData.");
        public void Validate(CampaignFeatureProfile profile)
        {
            if (!isActiveAndEnabled || !profile.Uses(CampaignSystems.ManualSaves | CampaignSystems.Energy | CampaignSystems.Equipment | CampaignSystems.BossPermissions))
                throw new ArgumentException("Health necesita B1–B4 y una configuración activa.");
            var settings = Settings;
            if (_hazardCatalog == null || _hazards == null) throw new ArgumentException("Falta el censo explícito de peligros.");
            var data = new HashSet<PlayerHazardData>();
            foreach (var item in _hazardCatalog)
            { if (!item || !data.Add(item)) throw new ArgumentException("Catálogo de peligros inválido."); item.Validate(); }
            var ids = new HashSet<ulong>(); var seen = new HashSet<PlayerHazardVolume>();
            foreach (var hazard in _hazards)
            {
                if (!hazard || hazard.gameObject.scene != gameObject.scene || !seen.Add(hazard)) throw new ArgumentException("Censo de peligros inválido.");
                hazard.Validate();
                if (!ids.Add(hazard.Id) || !data.Contains(hazard.Data)) throw new ArgumentException("Peligro repetido o fuera de catálogo.");
            }
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var hazard in root.GetComponentsInChildren<PlayerHazardVolume>(true))
                    if (!seen.Contains(hazard)) throw new ArgumentException("Peligro sin declarar en Health.");
            bool signed = false;
            foreach (var stamp in profile.Catalogs) if (stamp.Id == "health") signed = stamp.Signature == CombineSignature(14695981039346656037UL);
            if (!signed) throw new ArgumentException("Firma health ausente o distinta al balance B5.");
        }
        public ulong CombineSignature(ulong previous)
        {
            ulong hash = _data ? _data.CombineSignature(previous) : throw new ArgumentException("Falta PlayerHealthData.");
            if (_hazardCatalog == null) throw new ArgumentException("Falta catálogo de peligros.");
            foreach (var data in _hazardCatalog) hash = data ? data.CombineSignature(hash) : throw new ArgumentException("Peligro sin datos.");
            return hash;
        }
        public void Sample(PlayerHealthRules health, Vector3 center, double now, bool grace)
        { foreach (var hazard in _hazards) hazard.Sample(health, center, now, grace); }
        public static PlayerHealthSceneConfig FindFor(Scene scene)
        {
            PlayerHealthSceneConfig found = null;
            foreach (var root in scene.GetRootGameObjects()) foreach (var item in root.GetComponentsInChildren<PlayerHealthSceneConfig>(true))
            { if (found || !item.isActiveAndEnabled) throw new ArgumentException("Debe existir una sola configuración Health activa."); found = item; }
            return found;
        }
        public static PlayerHealthSceneConfig ResolveFor(Scene scene, CampaignFeatureProfile profile)
        {
            if (profile.Ruleset != CampaignRuleset.D058 || !profile.Uses(CampaignSystems.Health)) return null;
            var config = FindFor(scene);
            if (!config) throw new ArgumentException("Falta PlayerHealthSceneConfig para Health.");
            config.Validate(profile); return config;
        }
    }
}
