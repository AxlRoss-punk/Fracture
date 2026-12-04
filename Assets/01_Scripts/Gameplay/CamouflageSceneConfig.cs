using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Gameplay
{
    /// <summary>Censo B7 de escondites del nivel y balance firmado. La autoridad lo consulta; los clientes solo presentan.</summary>
    [DisallowMultipleComponent]
    public sealed class CamouflageSceneConfig : MonoBehaviour
    {
        [SerializeField] private CamouflageData _data;
        [SerializeField] private CamouflageVolume[] _volumes = Array.Empty<CamouflageVolume>();
        public CamouflageSettings Settings => _data ? _data.Capture() : throw new ArgumentException("Falta CamouflageData.");
        public bool Contains(Vector3 feet) => CamouflageVolume.AnyContains(_volumes, feet);

        public void Validate(CampaignFeatureProfile profile)
        {
            if (!isActiveAndEnabled || !profile.Uses(CampaignSystems.Camouflage))
                throw new ArgumentException("Camouflage necesita el sistema activo y una configuración activa.");
            _ = Settings;
            if (_volumes == null || _volumes.Length == 0) throw new ArgumentException("Faltan escondites B7.");
            var seen = new HashSet<CamouflageVolume>();
            foreach (var volume in _volumes)
                if (!volume || volume.gameObject.scene != gameObject.scene || !seen.Add(volume) || !volume.IsValid)
                    throw new ArgumentException("Censo de escondites inválido (nulo, repetido, de otra escena o sin trigger).");
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var volume in root.GetComponentsInChildren<CamouflageVolume>(true))
                    if (!seen.Contains(volume)) throw new ArgumentException("Escondite sin declarar en Camouflage.");
            bool signed = false;
            foreach (var stamp in profile.Catalogs) if (stamp.Id == "camouflage") signed = stamp.Signature == _data.Signature;
            if (!signed) throw new ArgumentException("Firma camouflage ausente o distinta al balance B7.");
        }

        public static CamouflageSceneConfig FindFor(Scene scene)
        {
            CamouflageSceneConfig found = null;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var item in root.GetComponentsInChildren<CamouflageSceneConfig>(true))
                { if (found || !item.isActiveAndEnabled) throw new ArgumentException("Debe existir una sola configuración Camouflage activa."); found = item; }
            return found;
        }

        public static CamouflageSceneConfig ResolveFor(Scene scene, CampaignFeatureProfile profile)
        {
            if (profile.Ruleset != CampaignRuleset.D058 || !profile.Uses(CampaignSystems.Camouflage)) return null;
            var config = FindFor(scene);
            if (!config) throw new ArgumentException("Falta CamouflageSceneConfig para Camouflage.");
            config.Validate(profile); return config;
        }
    }
}
