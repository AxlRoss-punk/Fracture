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
        [SerializeField] private PlayerHealthData _health;
        [SerializeField] private GrenadeData _grenades;
        [SerializeField] private PartRecoveryData _partRecovery;
        [SerializeField] private CamouflageData _camouflage;
        [SerializeField] private PlayerHazardData[] _healthHazards = new PlayerHazardData[0];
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
                    if (profile.Uses(CampaignSystems.Grenades))
                    {
                        ulong signature = GrenadeSceneConfig.Signature(_grenades, _partRecovery); bool signed = false;
                        foreach (var stamp in profile.Catalogs) if (stamp.Id == "grenades") signed = stamp.Signature == signature;
                        if (!signed) throw new System.ArgumentException("Firma grenades del menú incompatible.");
                    }
                    if (profile.Uses(CampaignSystems.Camouflage))
                    {
                        if (!_camouflage) throw new System.ArgumentException("Menú Camouflage sin balance.");
                        bool signed = false;
                        foreach (var stamp in profile.Catalogs) if (stamp.Id == "camouflage") signed = stamp.Signature == _camouflage.Signature;
                        if (!signed) throw new System.ArgumentException("Firma camouflage del menú incompatible.");
                    }
                    if (profile.Uses(CampaignSystems.Health))
                    {
                        if (!_health || _healthHazards == null) throw new System.ArgumentException("Menú Health sin balance y catálogo de peligros.");
                        ulong healthSignature = _health.CombineSignature(14695981039346656037UL);
                        foreach (var hazard in _healthHazards)
                            healthSignature = hazard ? hazard.CombineSignature(healthSignature) : throw new System.ArgumentException("Peligro de menú sin datos.");
                        bool signed = false;
                        foreach (var stamp in profile.Catalogs) if (stamp.Id == "health") signed = stamp.Signature == healthSignature;
                        if (!signed) throw new System.ArgumentException("Firma health del menú incompatible.");
                    }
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
                        if (profile.Uses(CampaignSystems.Health) && d.LevelEntry == null)
                        { error = "Health requiere la foto durable de entrada al nivel."; return false; }
                        if (d.LevelEntry != null && !WeaponInventoryValidation.IsValid(recipes, d.LevelEntry.Inventory))
                        { error = "Inventario de entrada incompatible."; return false; }
                        if (WeaponInventoryValidation.IsValid(recipes, d.Station.Inventory)) return true;
                        error = "Inventario incompatible con las recetas."; return false;
                    }
                    var saves = CampaignSaveFiles.Open(_campaignData.CampaignId, Validate, _qaSavePrefix);
                    if (profile.Uses(CampaignSystems.Health)) saves.ConfigureGameOverRecovery(exhausted => rules.NewCampaign(
                        System.Guid.NewGuid(), checked(System.Math.Max(exhausted.Revision, CampaignSaveQueue.ReservedRevision) + 1),
                        checked(exhausted.Run.WorldEpoch + 1)));
                    var loaded = saves.LoadForContinue();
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
