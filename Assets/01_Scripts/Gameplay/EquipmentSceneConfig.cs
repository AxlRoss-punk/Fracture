using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class EquipmentSceneConfig : MonoBehaviour
    {
        [SerializeField] private WeaponRecipeData _recipes;
        [SerializeField] private WeaponProfileData _profile;
        [SerializeField] private LevelId _level = LevelId.N1;
        [SerializeField] private WeaponPartPickup[] _parts = Array.Empty<WeaponPartPickup>();
        public WeaponRecipeCatalog Catalog => _recipes ? _recipes.CreateCatalog() : throw new ArgumentException("Falta WeaponRecipeData.");
        public WeaponProfile Profile => _profile ? _profile.CreateProfile() : throw new ArgumentException("Falta WeaponProfileData.");
        public LevelId Level => _level;
        public WeaponPartPickup[] CaptureParts(CampaignFeatureProfile feature)
        {
            var catalog = Catalog; var profile = Profile;
            if (!feature.Uses(CampaignSystems.BossPermissions | CampaignSystems.Energy | CampaignSystems.Equipment))
                throw new ArgumentException("Equipment requiere B1 y B2 activos.");
            foreach (var stamp in feature.Catalogs)
                if ((stamp.Id == "parts" || stamp.Id == "recipes") && stamp.Signature != catalog.Signature)
                    throw new ArgumentException("Firma de partes/recetas distinta al perfil.");
            if (_parts == null || _parts.Length != 3) throw new ArgumentException("Se requieren tres partes por nivel.");
            var ids = new HashSet<ulong>();
            foreach (var part in _parts)
                if (!part || !part.isActiveAndEnabled || part.gameObject.scene != gameObject.scene
                    || !part.IsConfigured(_recipes, _level) || !ids.Add(part.ActionTargetId.Value))
                    throw new ArgumentException("Parte ausente, repetida o mal configurada.");
            // Una escena Equipment no puede conservar un segundo escritor de las piezas sustituidas.
            int activeParts = 0;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var old in root.GetComponentsInChildren<DevicePiecePickup>(true))
                    if (old.isActiveAndEnabled) throw new ArgumentException("Sustituir DevicePiecePickup por WeaponPartPickup en D058.");
                foreach (var part in root.GetComponentsInChildren<WeaponPartPickup>(true))
                    if (part.isActiveAndEnabled) ++activeParts;
            }
            if (activeParts != 3) throw new ArgumentException("El censo de escena contiene partes ajenas a la configuración.");
            return (WeaponPartPickup[])_parts.Clone();
        }
        public static EquipmentSceneConfig FindFor(Scene scene)
        {
            EquipmentSceneConfig found = null;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var item in root.GetComponentsInChildren<EquipmentSceneConfig>(true))
                { if (found || !item.isActiveAndEnabled) throw new ArgumentException("Se requiere una sola EquipmentSceneConfig activa."); found = item; }
            return found;
        }
    }
}
