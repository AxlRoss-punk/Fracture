using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.UI
{
    public enum StoryTrigger { Entry, Arrival, Ending, Objective, Receiver, WestSealed, EastSealed, PhaseTwo }

    /// <summary>Id editorial permanente; Objective usa el Id real de MissionData, nunca su posición o rótulo.</summary>
    public readonly struct CampaignStoryRecord
    {
        public readonly string Id, Text;
        public readonly LevelId Level;
        public readonly StoryTrigger Trigger;
        public readonly ulong Objective;
        public readonly int Order;
        public CampaignStoryRecord(string id, LevelId level, StoryTrigger trigger, string text, ulong objective = 0, int order = 0)
        { Id = id; Level = level; Trigger = trigger; Text = text; Objective = objective; Order = order; }
    }

    /// <summary>Única tabla de contenido. Añadir filas no requiere cambiar los adaptadores ni las escenas.</summary>
    public static class CampaignStoryTable
    {
        public static IReadOnlyList<CampaignStoryRecord> Records { get; } = System.Array.AsReadOnly(new[]
        {
            new CampaignStoryRecord("n1.entry", LevelId.N1, StoryTrigger.Entry,
                "Un experimento fallido abrió fracturas dimensionales; NEXUS volvió hostiles los sistemas. Reconstruye el dispositivo con las piezas del laboratorio."),
            new CampaignStoryRecord("n1.stabilizer.west", LevelId.N1, StoryTrigger.Objective,
                "Estabilizador A activo. La fractura oeste del laboratorio está contenida.", 1),
            new CampaignStoryRecord("n1.stabilizer.east", LevelId.N1, StoryTrigger.Objective,
                "Estabilizador B activo. La fractura este del laboratorio está contenida.", 2),
            new CampaignStoryRecord("n2.arrival", LevelId.N2, StoryTrigger.Arrival,
                "El laboratorio está estabilizado. Avanza al sector magnético: NEXUS aún controla el complejo."),
            new CampaignStoryRecord("n2.entry", LevelId.N2, StoryTrigger.Entry,
                "NEXUS mantiene las fracturas del sector magnético. Recupera el núcleo de magnetismo y despeja el paso al núcleo del complejo."),
            new CampaignStoryRecord("n2.stabilizer.west", LevelId.N2, StoryTrigger.Objective,
                "Estabilizador A activo. La fractura oeste de la planta está contenida.", 1),
            new CampaignStoryRecord("n2.receiver", LevelId.N2, StoryTrigger.Receiver,
                "Pieza capturada por el receptor. La compuerta magnética deja paso."),
            new CampaignStoryRecord("n2.stabilizer.east", LevelId.N2, StoryTrigger.Objective,
                "Estabilizador B activo. La fractura este de la planta está contenida.", 2),
            new CampaignStoryRecord("n3.arrival", LevelId.N3, StoryTrigger.Arrival,
                "La planta está estabilizada y la ruta al núcleo está abierta. Entra para detener a NEXUS."),
            new CampaignStoryRecord("n3.entry", LevelId.N3, StoryTrigger.Entry,
                "NEXUS alimenta las fracturas desde el núcleo del complejo. Recupera el núcleo de viento y abre el acceso para detenerla."),
            new CampaignStoryRecord("n3.access", LevelId.N3, StoryTrigger.Objective,
                "Acceso habilitado. La compuerta queda abierta hacia la cámara de NEXUS.", 1, order: 10),
            new CampaignStoryRecord("n3.grate.west", LevelId.N3, StoryTrigger.WestSealed,
                "Rejilla oeste sellada. NEXUS pierde una vía de refrigeración.", order: 20),
            new CampaignStoryRecord("n3.grate.east", LevelId.N3, StoryTrigger.EastSealed,
                "Rejilla este sellada. NEXUS pierde una vía de refrigeración.", order: 20),
            new CampaignStoryRecord("n3.cooling", LevelId.N3, StoryTrigger.Objective,
                "Refrigeración sellada. NEXUS inicia el cambio de fase.", 2, order: 30),
            new CampaignStoryRecord("n3.phase.two", LevelId.N3, StoryTrigger.PhaseTwo,
                "El escudo de NEXUS ha caído. La banda superior queda expuesta a impactos de piezas.", order: 40),
            new CampaignStoryRecord("n3.stopped", LevelId.N3, StoryTrigger.Objective,
                "NEXUS detenido. La salida de la cámara está abierta.", 3, order: 50),
            new CampaignStoryRecord("n3.ending", LevelId.N3, StoryTrigger.Ending,
                "NEXUS ha quedado fuera de servicio y las fracturas se han estabilizado. El complejo vuelve a estar bajo control.")
        });

        public static string Text(LevelId level, StoryTrigger trigger)
        {
            foreach (var row in Records) if (row.Level == level && row.Trigger == trigger) return row.Text;
            return string.Empty;
        }
    }
}
