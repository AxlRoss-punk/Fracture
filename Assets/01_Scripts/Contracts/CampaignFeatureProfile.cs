using System;
using System.Collections.Generic;
using System.Globalization;

namespace Fracture.Contracts
{
    public interface ICampaignFeatureDiagnostics
    {
        string Diagnostic { get; }
        event Action<string> CompatibilityRejected;
    }
    public enum CampaignRuleset { Legacy = 0, D058 = 58 }
    [Flags]
    public enum CampaignSystems
    {
        None = 0, BossPermissions = 1, Energy = 2, Equipment = 4, Grenades = 8,
        Health = 16, ManualSaves = 32, Camouflage = 64
    }

    public readonly struct CampaignCatalogStamp
    {
        public string Id { get; }
        public ulong Signature { get; }
        public CampaignCatalogStamp(string id, ulong signature) { Id = id; Signature = signature; }
    }

    /// <summary>Copia inmutable del perfil. No consulta assets ni activa sistemas por presencia de objetos.</summary>
    public sealed class CampaignFeatureProfile
    {
        public static CampaignFeatureProfile Legacy { get; } = new CampaignFeatureProfile();
        public CampaignRuleset Ruleset { get; }
        public string ContentVersion { get; }
        public CampaignSystems Systems { get; }
        public int PartCapacity { get; }
        public int WeaponCapacity { get; }
        public int GrenadeCapacity { get; }
        public int PlayerCapacity { get; }
        public int MilestoneCapacity { get; }
        public ulong Signature { get; }
        private readonly CampaignCatalogStamp[] _catalogs;
        public CampaignCatalogStamp[] Catalogs => (CampaignCatalogStamp[])_catalogs.Clone();
        private CampaignFeatureProfile()
        { ContentVersion = "legacy"; _catalogs = Array.Empty<CampaignCatalogStamp>(); }

        public CampaignFeatureProfile(string contentVersion, CampaignSystems systems,
            CampaignCatalogStamp[] catalogs, int parts = 9, int weapons = 3, int grenades = 1,
            int players = 2, int milestones = 8)
        {
            const CampaignSystems known = CampaignSystems.BossPermissions | CampaignSystems.Energy
                | CampaignSystems.Equipment | CampaignSystems.Grenades | CampaignSystems.Health
                | CampaignSystems.ManualSaves | CampaignSystems.Camouflage;
            if (string.IsNullOrWhiteSpace(contentVersion) || (systems & ~known) != 0
                || parts != 9 || weapons != 3 || grenades != 1 || players != 2 || milestones != 8
                || catalogs == null)
                throw new ArgumentException("Perfil D-058 incompleto o capacidades incompatibles (9/3/1/2/8).");
            _catalogs = (CampaignCatalogStamp[])catalogs.Clone();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stamp in _catalogs)
                if (string.IsNullOrWhiteSpace(stamp.Id) || stamp.Signature == 0 || !ids.Add(stamp.Id))
                    throw new ArgumentException("Firma de catálogo ausente, nula o repetida.");
            if (!ids.Contains("parts") || !ids.Contains("recipes") || !ids.Contains("shared-rules"))
                throw new ArgumentException("El perfil necesita firmas de parts, recipes y shared-rules.");
            Array.Sort(_catalogs, (a, b) => StringComparer.Ordinal.Compare(a.Id, b.Id));
            Ruleset = CampaignRuleset.D058; ContentVersion = contentVersion; Systems = systems;
            PartCapacity = parts; WeaponCapacity = weapons; GrenadeCapacity = grenades;
            PlayerCapacity = players; MilestoneCapacity = milestones;
            // Longitud + caracteres: los separadores contenidos en un ID no pueden alterar la estructura.
            ulong hash = 14695981039346656037UL;
            Action<string> add = value =>
            {
                hash = unchecked((hash ^ (ulong)value.Length) * 1099511628211UL);
                foreach (char c in value) hash = unchecked((hash ^ c) * 1099511628211UL);
            };
            add("fracture/d058/profile/1"); add(contentVersion); add(((int)systems).ToString(CultureInfo.InvariantCulture));
            foreach (int capacity in new[] { parts, weapons, grenades, players, milestones })
                add(capacity.ToString(CultureInfo.InvariantCulture));
            foreach (var stamp in _catalogs) { add(stamp.Id); add(stamp.Signature.ToString(CultureInfo.InvariantCulture)); }
            Signature = hash == 0 ? 1 : hash;
        }
        public bool Uses(CampaignSystems system) => (Systems & system) == system;
        public bool Matches(CampaignRuleset ruleset, ulong signature)
            => Ruleset == ruleset && Signature == signature;
    }
}
