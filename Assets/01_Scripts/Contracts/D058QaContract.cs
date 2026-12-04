using System;

namespace Fracture.Contracts
{
    /// <summary>Contrato de humo B8 para la candidata completa B7.2. Un recorte necesita otro contrato explícito.</summary>
    public static class D058QaContract
    {
        public const string Version = "d058-smoke-v1";
        public const string NetworkVersion = "D058.1-B7.5";
        public static CampaignFeatureProfile ExpectedProfile() => new CampaignFeatureProfile("D058.1", (CampaignSystems)127,
            new[] {
                new CampaignCatalogStamp("parts", 7770595672249813719UL),
                new CampaignCatalogStamp("recipes", 7770595672249813719UL),
                new CampaignCatalogStamp("health", 9684032936166661994UL),
                new CampaignCatalogStamp("shared-rules", 10658623545893564462UL),
                new CampaignCatalogStamp("grenades", 12090927736784973968UL),
                new CampaignCatalogStamp("camouflage", 11655338556207884149UL)
            });

        public static bool ProfileReady(CampaignFeatureProfile profile) => profile != null
            && profile.Ruleset == CampaignRuleset.D058 && profile.Systems == (CampaignSystems)127
            && profile.Signature == ExpectedProfile().Signature;

        public static string ScenePath(LevelId level)
        {
            string name = level == LevelId.N1 ? "N1_Experimento_D058" : level == LevelId.N2 ? "N2_CampoMagnetico_D058"
                : level == LevelId.N3 ? "N3_AccesoNucleo_D058" : throw new ArgumentOutOfRangeException(nameof(level));
            return "Assets/00_Scenes/Campana/D058/" + name + ".unity";
        }
        public static bool CatalogReady(ICampaignCatalog catalog, string assetName, string networkVersion)
        {
            if (catalog == null || !catalog.IsValid || assetName != "Campana_D058" || catalog.CampaignId != "fracture"
                || networkVersion != NetworkVersion || catalog.Count != 3) return false;
            for (int i = 0; i < 3; ++i)
            {
                var row = catalog.GetLevel(i);
                if (row.Id != (LevelId)(i + 1) || !row.Enabled || row.ScenePath != ScenePath(row.Id) || row.IsFinal != (i == 2)) return false;
            }
            return true;
        }
        public static AbilityPermissionMask InitialPermissions(LevelId level) => level == LevelId.N1 ? AbilityPermissionMask.None
            : level == LevelId.N2 ? AbilityPermissionMask.Push | AbilityPermissionMask.Gravity
            : level == LevelId.N3 ? AbilityPermissionMask.Push | AbilityPermissionMask.Gravity | AbilityPermissionMask.Magnetism
            : throw new ArgumentOutOfRangeException(nameof(level));

        public static bool InitialInventory(WeaponInventorySnapshot inventory)
        {
            if (inventory == null || inventory.Weapons != InstalledWeapons.None || inventory.GrenadePrepared
                || inventory.GrenadeAbility != AbilityKind.None || inventory.Parts.Length != 9) return false;
            ulong[] ids = { 1001, 1002, 1003, 2001, 2002, 2003, 3001, 3002, 3003 };
            var parts = inventory.Parts;
            for (int i = 0; i < ids.Length; ++i)
                if (parts[i].Id != ids[i] || parts[i].State != WeaponPartState.Available || parts[i].Generation != 1 || parts[i].LocationId != 0) return false;
            return true;
        }
    }

    /// <summary>Diagnóstico de solo lectura que B7net debe implementar en su adaptador de camuflaje.
    /// El humo no crea reglas ni acepta la mera presencia del componente.</summary>
    public interface ID058QaCamouflageDiagnostics
    {
        bool QaCamouflageReady { get; }
        bool QaCamouflageAuthority { get; }
        bool QaCamouflageHasRules { get; }
        ulong QaCamouflageRun { get; }
        ulong QaCamouflageEpoch { get; }
        ulong QaCamouflageRevision { get; }
        CamouflageStatus QaCamouflageStatus { get; }
    }
}
