using Fracture.Contracts;

namespace Fracture.UI
{
    /// <summary>Historia compartida por la presentación individual y cooperativa.</summary>
    public static class CampaignStory
    {
        public static string Intro(LevelId level)
        {
            switch (level)
            {
                case LevelId.N1:
                    return "Un experimento fallido abrió fracturas dimensionales en el complejo. NEXUS, la inteligencia que lo administra, ha vuelto hostiles sus sistemas.";
                case LevelId.N2:
                    return "El sector magnético sigue bajo el control de NEXUS. Estabilizar sus fracturas permitirá avanzar hacia el núcleo.";
                case LevelId.N3:
                    return "NEXUS aguarda en el núcleo del complejo. El entorno es la clave para detenerla y estabilizar las fracturas.";
                default: return string.Empty;
            }
        }

        public static string Transition(LevelId target)
        {
            switch (target)
            {
                case LevelId.N2:
                    return "La ruta al sector magnético está abierta; NEXUS aún controla el complejo.";
                case LevelId.N3:
                    return "El camino al núcleo está abierto; ha llegado el momento de detener a NEXUS.";
                default: return string.Empty;
            }
        }

        public static string Ending => "NEXUS ha quedado fuera de servicio y las fracturas se han estabilizado. El complejo vuelve a estar bajo control.";
    }
}
