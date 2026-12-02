using System;

namespace Fracture.UI
{
    public enum GuidanceLevel { N1, N2, N3 }

    /// <summary>Textos serializados en la vista de cada nivel, comunes a Offline y Fusion.</summary>
    [Serializable]
    public sealed class NextStepTexts
    {
        public string First, Second, Remaining, OpenMechanism, SecondWithoutMechanism, Exit;
        public string NexusCooling, NexusTransition, NexusImpact, AwaitConfirmation;
        public string EncounterHint;
        public string DeviceReturn;

        public static NextStepTexts ForLevel(GuidanceLevel level)
        {
            switch (level)
            {
                case GuidanceLevel.N2: return new NextStepTexts
                {
                    EncounterHint = "Suspende y carga − la misma pieza: inferior o apoyo lateral. Backspace restablece piezas magnéticas.",
                    First = "Activa el estabilizador A del ensamblaje (oeste)",
                    Second = "Cruza la compuerta y activa el estabilizador B del generador (fondo, oeste)",
                    SecondWithoutMechanism = "Activa el estabilizador B del generador (tras la compuerta, fondo, oeste)",
                    OpenMechanism = "Abre la compuerta: suspende una caja con Gravedad (2) y cárgala con Magnetismo − (4) bajo el imán",
                    Exit = "Ve a la salida (norte)"
                };
                case GuidanceLevel.N3: return new NextStepTexts
                {
                    First = "Habilita el acceso: carga una caja con Magnetismo − (4) y, desde detrás, lánzala con Viento (5) hacia el imán +",
                    Second = "Sella las dos rejillas de refrigeración con cajas",
                    Remaining = "Detén NEXUS: golpea la banda superior con objetos del entorno",
                    NexusCooling = "Sella las dos rejillas de refrigeración con cajas",
                    NexusTransition = "Refrigeración sellada: prepara un objeto para golpear la banda superior",
                    NexusImpact = "Golpea la banda superior de NEXUS con objetos del entorno",
                    AwaitConfirmation = "Espera la confirmación de los objetivos de NEXUS",
                    Exit = "Ve a la salida (norte)"
                };
                default: return new NextStepTexts
                {
                    // Sufijo de la pista de la pieza: también se lee en la zona de aparición, no solo desde Z2.
                    DeviceReturn = "zona inicial; si avanzaste, vuelve por el paso sur",
                    EncounterHint = "Prepara el tiro con la caja; o suspende y empuja al Centinela al foso; o rodea al oeste. Activa A.",
                    First = "Activa el estabilizador A (laboratorio, oeste)",
                    Second = "Activa el estabilizador B",
                    Exit = "Ve a la salida"
                };
            }
        }
    }
}
