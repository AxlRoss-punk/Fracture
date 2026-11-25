using System;

namespace Fracture.QA
{
    // Datos de montaje QA, sin balance ni dependencias de Unity. Solo N1bRunner los consume.
    internal sealed class N1bSceneBank
    {
        internal readonly struct Point
        {
            public readonly float X, Y, Z;
            public Point(float x, float y, float z) { X = x; Y = y; Z = z; }
        }

        public readonly string Key, Scene, TemplateName;
        public readonly int BodyCount, TargetCatalog, StabilizerCount;
        public string Target => "C" + TargetCatalog;
        public readonly Point TemplatePosition, BoxB, OperatorB, BoxC, OperatorC, PlayerFall;
        public readonly bool PrepareSentinel;
        // Se aplica respecto de la pose observada de S1; la caída está dentro de Zona_Caida.
        public readonly Point PreparationOffset = new Point(-4, 0, 0);
        public readonly Point SentinelFall = new Point(8, -4, 30);
        public readonly Point Refuge = new Point(-2, 0, 3);

        private N1bSceneBank(string key, string scene, int count, int catalog, string template,
            Point original, Point boxB, Point operatorB, bool prepare, int stabilizers = 2)
        {
            Key = key; Scene = scene; BodyCount = count; TargetCatalog = catalog; TemplateName = template;
            TemplatePosition = original; BoxB = boxB; OperatorB = operatorB; PrepareSentinel = prepare;
            StabilizerCount = stabilizers;
            // Caja c entera sobre Suelo_Z2_Este (x 10–12): en x=9,7 solo apoyaba 0,2 m, caía sola antes del
            // empuje programado (+1 s) y el empuje salía Blocked en todos los tramos (F5-1fg/b, Claude 25-nov).
            BoxC = new Point(10.55f, .55f, 30); OperatorC = new Point(11.6f, 0, 30);
            PlayerFall = new Point(8, 0, 30);
        }

        // N1 conserva su objetivo lógico C1 y todas las poses anteriores.
        private static readonly N1bSceneBank[] Banks =
        {
            // N1 también prepara S1: patrulla Z2 y derribaba al operador del banco c (Sentinel en vez de Fall; Claude, 25-nov).
            new N1bSceneBank("N1", "N1_Experimento", 5, 1, "", default,
                new Point(0, .55f, 8), new Point(-3, 0, 8), true),
            new N1bSceneBank("N2", "N2_CampoMagnetico", 5, 1, "Caja_01", new Point(2, .5f, 10),
                new Point(2, .55f, 10), new Point(2, 0, 13), true),
            new N1bSceneBank("N3", "N3_AccesoNucleo", 10, 1, "Caja_W1_10", new Point(-3, .5f, 9),
                // N3 usa hitos de viento/NEXUS; los dos estabilizadores heredados están inactivos.
                new Point(-3, .55f, 9), new Point(-3, 0, 12), true, stabilizers: 0)
        };

        public static N1bSceneBank ForScene(string scene) => Array.Find(Banks, b => b.Scene == scene);
    }
}
