using System;
using Fracture.Contracts;

namespace Fracture.UI
{
    public delegate bool CampaignSaveValidator(CampaignSaveDocument document, out string diagnostic);

    public sealed class CampaignSaveLoadResult
    {
        public static CampaignSaveLoadResult PreviewImport(CampaignSaveDocument candidate)
        {
            if (candidate == null || !candidate.Station.ImportedFromV1) throw new ArgumentException("Falta la importación v1 validada.");
            return new CampaignSaveLoadResult(CampaignSaveReadStatus.Valid, candidate,
                diagnostic: "Progreso v1: se importará al continuar.");
        }
        public static CampaignSaveLoadResult Unavailable(CampaignSaveReadStatus status, string diagnostic)
        {
            if (status == CampaignSaveReadStatus.Valid || status == CampaignSaveReadStatus.Missing)
                throw new ArgumentException("Usar un estado de error explícito.");
            return new CampaignSaveLoadResult(status, diagnostic: diagnostic);
        }
        public CampaignSaveReadStatus Status { get; }
        public CampaignSaveDocument Document { get; }
        public bool RecoveredPrevious { get; }
        public string Diagnostic { get; }
        internal int Slot { get; }
        internal CampaignSaveLoadResult(CampaignSaveReadStatus status, CampaignSaveDocument document = null,
            int slot = -1, bool recovered = false, string diagnostic = "")
        { Status = status; Document = document; Slot = slot; RecoveredPrevious = recovered; Diagnostic = diagnostic; }
    }

    /// <summary>Escritor local autoritativo, usado fuera de la simulación. Dos registros autosuficientes;
    /// no hay puntero activo cuya escritura pueda perder el último registro válido. No toca v1 ni QA.</summary>
    public sealed class CampaignSaveStore
    {
        public const string DefaultPrefix = "fracture.campaign.save.v2.";
        private readonly ICampaignSaveSlotStorage _storage;
        private readonly CampaignSaveValidator _validate;
        private readonly string[] _keys;
        private readonly bool _canWrite;
        private readonly object _gate = new object();
        private Func<CampaignSaveDocument, CampaignSaveDocument> _gameOverRecovery;
        public void ConfigureGameOverRecovery(Func<CampaignSaveDocument, CampaignSaveDocument> createNew)
            => _gameOverRecovery = createNew ?? throw new ArgumentNullException(nameof(createNew));
        /// <summary>Menú B5: una salida durante la escritura nunca vuelve a ofrecer la foto avanzada agotada.</summary>
        public CampaignSaveLoadResult LoadForContinue()
        {
            lock (_gate)
            {
                var loaded = LoadCore();
                if (_gameOverRecovery == null || !_canWrite || CampaignSaveQueue.HasPendingWrites
                    || loaded.Status != CampaignSaveReadStatus.Valid || loaded.Document.Run.Lives > 0) return loaded;
                var fresh = _gameOverRecovery(loaded.Document);
                if (!TrySave(fresh, out string message))
                    return CampaignSaveLoadResult.Unavailable(CampaignSaveReadStatus.IoFailure, message);
                return LoadCore();
            }
        }
        public CampaignSaveStore(ICampaignSaveSlotStorage storage, CampaignSaveValidator validate,
            bool isLocalAuthority, string prefix = DefaultPrefix)
        {
            if (string.IsNullOrWhiteSpace(prefix) || !prefix.StartsWith(DefaultPrefix, StringComparison.Ordinal))
                throw new ArgumentException("El guardado necesita su espacio de claves v2.");
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _validate = validate ?? throw new ArgumentNullException(nameof(validate));
            _canWrite = isLocalAuthority; _keys = new[] { prefix + "0", prefix + "1" };
        }

        public bool CanArchive => _canWrite && _storage is ICampaignSaveSlotArchive;
        /// <summary>Solo para un guardado inválido (corrupto o de otra firma de contenido): aparta ambos registros
        /// como respaldo, sin borrarlos. Nunca toca un guardado válido, de versión posterior o ilegible por E/S.</summary>
        public bool TryDiscardInvalid(out string message)
        {
            lock (_gate)
            {
                message = "No se pudo descartar el guardado.";
                if (!CanArchive || CampaignSaveQueue.HasPendingWrites || LoadCore().Status != CampaignSaveReadStatus.Corrupt) return false;
                try { foreach (var key in _keys) ((ICampaignSaveSlotArchive)_storage).Archive(key); }
                catch (Exception) { return false; }
                if (LoadCore().Status != CampaignSaveReadStatus.Missing) return false;
                message = "Guardado anterior apartado como respaldo. Ya puedes empezar una partida nueva.";
                return true;
            }
        }
        public CampaignSaveLoadResult Load()
        {
            lock (_gate) return LoadCore();
        }
        private CampaignSaveLoadResult LoadCore()
        {
            var states = new CampaignSaveReadStatus[2]; var documents = new CampaignSaveDocument[2];
            byte[][] bytes = new byte[2][];
            for (int i = 0; i < 2; ++i)
            {
                try
                {
                    bytes[i] = _storage.Read(_keys[i]);
                    states[i] = CampaignSaveCodec.Decode(bytes[i], out documents[i]);
                    if (states[i] == CampaignSaveReadStatus.Valid && !_validate(documents[i], out _))
                    { states[i] = CampaignSaveReadStatus.Corrupt; documents[i] = null; }
                }
                catch (Exception)
                { states[i] = CampaignSaveReadStatus.IoFailure; documents[i] = null; }
            }
            foreach (var state in states)
                if (state == CampaignSaveReadStatus.FutureVersion)
                    return new CampaignSaveLoadResult(state, diagnostic: "Guardado de una versión posterior; se conserva sin sobrescribir.");
            foreach (var state in states)
                if (state == CampaignSaveReadStatus.IoFailure)
                    return new CampaignSaveLoadResult(state, diagnostic: "No se pudo leer el guardado.");
            int best = -1;
            for (int i = 0; i < 2; ++i)
                if (states[i] == CampaignSaveReadStatus.Valid && (best < 0 || documents[i].Revision > documents[best].Revision)) best = i;
            if (best >= 0)
            {
                int other = 1 - best;
                // Dos registros distintos con igual revisión no tienen un orden recuperable.
                if (states[other] == CampaignSaveReadStatus.Valid && documents[best].Revision == documents[other].Revision
                    && !Equal(bytes[best], bytes[other]))
                    return new CampaignSaveLoadResult(CampaignSaveReadStatus.Corrupt, diagnostic: "Revisión de guardado ambigua.");
                return new CampaignSaveLoadResult(CampaignSaveReadStatus.Valid, documents[best], best,
                    states[other] == CampaignSaveReadStatus.Corrupt,
                    states[other] == CampaignSaveReadStatus.Corrupt ? "Se recuperó el último registro válido; otro registro está dañado." : "");
            }
            bool missing = states[0] == CampaignSaveReadStatus.Missing && states[1] == CampaignSaveReadStatus.Missing;
            return new CampaignSaveLoadResult(missing ? CampaignSaveReadStatus.Missing : CampaignSaveReadStatus.Corrupt,
                diagnostic: missing ? "" : "Guardado inválido; no se inicia una partida nueva automáticamente.");
        }

        /// <summary>Publica una importación explícita solo cuando ambos registros v2 están ausentes.
        /// El importador puro ya interpretó v1; este almacén nunca modifica su clave original.</summary>
        public bool TryImportV1(CampaignSaveDocument imported, out string message)
        {
            lock (_gate)
            {
                message = "No se pudo importar el progreso anterior";
                if (!_canWrite || imported == null || !imported.Station.ImportedFromV1
                    || LoadCore().Status != CampaignSaveReadStatus.Missing) return false;
                return TrySave(imported, out message);
            }
        }

        public bool TrySave(CampaignSaveDocument document, out string message)
        {
            lock (_gate)
            {
                message = "No se pudo guardar";
                if (!_canWrite || document == null) return false;
                try
                {
                    if (!_validate(document, out _)) return false;
                    var previous = LoadCore();
                    if (previous.Status != CampaignSaveReadStatus.Missing && previous.Status != CampaignSaveReadStatus.Valid) return false;
                    if (previous.Document != null && document.Revision <= previous.Document.Revision) return false;
                    int target = previous.Slot < 0 ? 0 : 1 - previous.Slot;
                    byte[] bytes = CampaignSaveCodec.Encode(document);
                    _storage.WriteAtomic(_keys[target], bytes);
                    byte[] readback = _storage.Read(_keys[target]);
                    if (!Equal(bytes, readback) || CampaignSaveCodec.Decode(readback, out var verified) != CampaignSaveReadStatus.Valid
                        || !_validate(verified, out _)) return false;
                    message = "Guardado"; return true;
                }
                catch (Exception) { return false; }
            }
        }

        private static bool Equal(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; ++i) if (a[i] != b[i]) return false;
            return true;
        }
    }
}
