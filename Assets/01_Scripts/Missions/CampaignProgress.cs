using System;
using System.Globalization;
using Fracture.Contracts;

namespace Fracture.Missions
{
    /// <summary>Esquema v1: versión|campaña|LevelId. El orden lo da el catálogo, nunca el número del enum.</summary>
    public sealed class CampaignProgress
    {
        public const int SchemaVersion = 1;
        private readonly ICampaignCatalog _catalog;
        private readonly ICampaignProgressStore _store;
        private bool _dirty, _protected;
        public LevelId HighestReached { get; private set; }
        public bool HasProgress { get; private set; }
        public string Message { get; private set; } = string.Empty;
        public bool IsReadOnly => _protected;

        public CampaignProgress(ICampaignCatalog catalog, ICampaignProgressStore store)
        {
            if (catalog == null || !catalog.IsValid) throw new ArgumentException("Catálogo inválido.", nameof(catalog));
            _catalog = catalog; _store = store ?? throw new ArgumentNullException(nameof(store));
            HighestReached = catalog.GetLevel(0).Id;
            string raw;
            try { raw = store.Read(); }
            catch (Exception) { _protected = true; Message = "No se pudo leer el progreso. Se inicia en N1."; return; }
            if (string.IsNullOrEmpty(raw)) return;
            string[] parts = raw.Split('|');
            if (int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int version)
                && version > SchemaVersion)
            { _protected = true; Message = "Progreso de una versión posterior; se conserva sin sobrescribir."; return; }
            if (parts.Length != 3 || parts[0] != "1" || parts[1] != catalog.CampaignId
                || !Enum.TryParse(parts[2], out LevelId level) || level.ToString() != parts[2]
                || level == LevelId.None || !Enum.IsDefined(typeof(LevelId), level))
            { Message = "Progreso inválido; se inicia en N1."; return; }
            HighestReached = level;
            HasProgress = true;
        }

        /// <summary>Solo el adaptador de llegada, con misión/avatar listos, puede conceder un nivel.</summary>
        public bool RecordArrival(CampaignLaunchContext arrival, bool sceneReady)
        {
            if (!sceneReady || !arrival.IsValid || !arrival.WritesProgress
                || arrival.CampaignId != _catalog.CampaignId) return false;
            int index = _catalog.IndexOf(arrival.Level);
            if (index < 0 || !_catalog.GetLevel(index).Enabled) return false;
            int savedIndex = _catalog.IndexOf(HighestReached);
            // Un ID conocido que esta versión omitió no es corrupción y no se puede rebajar sin conocer su orden.
            if (HasProgress && (savedIndex < 0 || index <= savedIndex)) return false;
            HighestReached = arrival.Level;
            HasProgress = true;
            _dirty = !_protected;
            return true;
        }

        /// <summary>Llamar en presentación/Update, nunca desde la simulación o una resimulación.</summary>
        public bool Flush()
        {
            if (_protected) return false;
            if (!_dirty) return true;
            try
            {
                _store.Write("1|" + _catalog.CampaignId + "|" + HighestReached);
                _store.Save();
                _dirty = false;
                Message = string.Empty;
                return true;
            }
            catch (Exception) { Message = "No se pudo guardar el progreso"; return false; }
        }
    }
}
