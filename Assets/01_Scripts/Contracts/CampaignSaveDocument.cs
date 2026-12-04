using System;

namespace Fracture.Contracts
{
    /// <summary>La revisión del documento avanza también al perder vidas, sin cambiar la foto de estación.</summary>
    public sealed class CampaignSaveDocument
    {
        public const int CurrentVersion = 2;
        public ulong Revision { get; }
        public CampaignStationSnapshot Station { get; }
        public CampaignRunSnapshot Run { get; }
        public CampaignStationSnapshot LevelEntry { get; }
        public CampaignSaveDocument(ulong revision, CampaignStationSnapshot station, CampaignRunSnapshot run,
            CampaignStationSnapshot levelEntry = null)
        {
            if (revision == 0 || station == null || run.RunId != station.RunId || run.WorldEpoch == 0
                || run.LastSaveId != station.SaveId || station.Revision > revision || run.Revision > revision
                || (run.Lives == 0) != (run.Recovery == CampaignRecoveryPhase.GameOver))
                throw new ArgumentException("Documento de campaña incoherente.");
            if (levelEntry != null && (levelEntry.Level != station.Level || levelEntry.RunId != run.RunId
                || levelEntry.Revision > revision)) throw new ArgumentException("Entrada de nivel incoherente.");
            Revision = revision; Station = station; Run = run; LevelEntry = levelEntry;
        }
    }

    public enum CampaignSaveReadStatus { Missing, Valid, Corrupt, FutureVersion, IoFailure }

    /// <summary>Se implementa en UI. Claves v2 aisladas; null significa ausente, no error.
    /// WriteAtomic debe publicar todos los bytes o conservar el destino, y persistir antes de retornar.
    /// Solo un escritor autoritativo por campaña. Nunca invocar desde simulación/resimulación.</summary>
    public interface ICampaignSaveSlotStorage
    {
        byte[] Read(string key);
        void WriteAtomic(string key, byte[] bytes);
    }
    /// <summary>Opcional: aparta un registro sin borrarlo (renombrado a respaldo) para descartar un guardado inválido.</summary>
    public interface ICampaignSaveSlotArchive
    {
        void Archive(string key);
    }
}
