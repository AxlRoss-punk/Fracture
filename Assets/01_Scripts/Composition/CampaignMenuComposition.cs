using Fracture.Missions;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.UI;
using UnityEngine;

namespace Fracture.Offline
{
    /// <summary>Enlaza Missions con UI sin introducir una referencia de UI a Missions.</summary>
    [DefaultExecutionOrder(-300), DisallowMultipleComponent]
    public sealed class CampaignMenuComposition : MonoBehaviour
    {
        [SerializeField] private CampaignData _campaignData;
        [SerializeField] private MainMenuController _menu;
        [Tooltip("Vacío usa producción; para QA usar fracture.qa.campaign.<caso>.")]
        [SerializeField] private string _qaProgressKey;
        [SerializeField] private CampaignFeatureData _features;
        [SerializeField] private CampaignSaveData _manualSaves;
        [SerializeField] private WeaponRecipeData _recipes;
        [SerializeField] private string _qaSavePrefix;

        private void Awake()
        {
            if (!_campaignData) return;
            if (!_menu || !_campaignData.IsValid)
            {
                const string error = "CampaignMenuComposition requiere menú y catálogo de campaña válidos.";
                Debug.LogError(error, this); if (_menu) _menu.RejectCampaign(error); return;
            }
            // MainMenuController informa el parseo inválido; nunca leer producción en ese caso.
            if (Fracture.Contracts.CampaignQaCommandLine.Current.Error != null) return;
            if (_features || _manualSaves)
            {
                try
                {
                    if (!_features) throw new System.ArgumentException("Falta el perfil del menú D058.");
                    var profile = _features.CreateProfile();
                    if (!profile.Uses(CampaignSystems.ManualSaves))
                    {
                        if (_manualSaves) throw new System.ArgumentException("El catálogo manual exige ManualSaves activo.");
                        ConfigureLegacy(); return;
                    }
                    if (!_manualSaves || _manualSaves.Campaign != _campaignData || !_recipes)
                        throw new System.ArgumentException("Menú D058 sin catálogo de guardado/recetas.");
                    if (CampaignQaCommandLine.Current.Requested && string.IsNullOrEmpty(_qaSavePrefix))
                        throw new System.ArgumentException("El menú QA requiere su prefijo aislado de guardado v2.");
                    var rules = new CampaignSaveRules(_manualSaves.CreateContent(profile));
                    var recipes = _recipes.CreateCatalog();
                    foreach (var stamp in profile.Catalogs)
                        if ((stamp.Id == "parts" || stamp.Id == "recipes") && stamp.Signature != recipes.Signature)
                            throw new System.ArgumentException("Firma de recetas del menú distinta al perfil.");
                    bool Validate(CampaignSaveDocument d, out string error)
                    {
                        if (!rules.Validate(d, out error)) return false;
                        if (WeaponInventoryValidation.IsValid(recipes, d.Station.Inventory)) return true;
                        error = "Inventario incompatible con las recetas."; return false;
                    }
                    var saves = CampaignSaveFiles.Open(_campaignData.CampaignId, Validate, _qaSavePrefix);
                    var loaded = saves.Load();
                    CampaignSaveDocument importCandidate = null;
                    if (loaded.Status == CampaignSaveReadStatus.Missing)
                    {
                        string raw = CampaignProgressStore.ForCampaign(_qaProgressKey).Read();
                        if (!string.IsNullOrEmpty(raw))
                        {
                            if (!rules.TryImportV1(raw, System.Guid.NewGuid(), System.Guid.NewGuid().ToString("N"), out var imported, out string error))
                                loaded = CampaignSaveLoadResult.Unavailable(CampaignSaveReadStatus.Corrupt, error);
                            else { importCandidate = imported; loaded = CampaignSaveLoadResult.PreviewImport(imported); }
                        }
                    }
                    _menu.ConfigureManualCampaign(_campaignData, loaded, saves, importCandidate: importCandidate); return;
                }
                catch (System.Exception error)
                { Debug.LogError(error.Message, this); _menu.RejectCampaign(error.Message); return; }
            }
            ConfigureLegacy();
        }
        private void ConfigureLegacy()
        {
            var store = CampaignProgressStore.ForCampaign(_qaProgressKey);
            var progress = new CampaignProgress(_campaignData, store);
            _menu.ConfigureCampaign(_campaignData, progress.HighestReached, progress.HasProgress, progress.Message);
        }
    }
}
