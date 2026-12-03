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
        public readonly int BodyCount, TargetCatalog, StabilizerCount, SentinelCount;
        public string Target => "C" + TargetCatalog;
        public readonly Point TemplatePosition, BoxB, OperatorB, BoxC, OperatorC, PlayerFall;
        public readonly bool PrepareSentinel;
        // Se aplica respecto de la pose observada de S1; la caída está dentro de Zona_Caida.
        public readonly Point PreparationOffset = new Point(-4, 0, 0);
        // Dentro de Zona_Caida de cada escena: N1/N2 (8, −5, 30); N3 la movió al ducto (9, −5, 24) en F5-10.g.
        public readonly Point SentinelFall;
        public readonly Point Refuge = new Point(-2, 0, 3);

        private N1bSceneBank(string key, string scene, int count, int catalog, string template,
            Point original, Point boxB, Point operatorB, bool prepare, int stabilizers = 2, int sentinels = 2,
            Point? sentinelFall = null, Point? boxC = null, Point? operatorC = null, Point? playerFall = null)
        {
            Key = key; Scene = scene; BodyCount = count; TargetCatalog = catalog; TemplateName = template;
            TemplatePosition = original; BoxB = boxB; OperatorB = operatorB; PrepareSentinel = prepare;
            StabilizerCount = stabilizers; SentinelCount = sentinels;
            SentinelFall = sentinelFall ?? new Point(8, -4, 30);
            // Banco c en el borde norte del foso, igual en N1/N2 (Claude 25-nov): caja entera sobre Suelo_Z2_Norte
            // (z 33,25–34,25; en x=9,7 del borde este caía sola antes del empuje, F5-1fg/b) y operador al norte con
            // holgura para la cápsula de red de radio 0,5 (en x=11,6 invadía Pared_Este; Codex BX). Empuje hacia −z.
            // N3 (F5-10.g): ducto circular centrado en (9, 24), radio ≈2; mismo patrón, caja a 0,25 m del borde norte (z 26).
            BoxC = boxC ?? new Point(8, .55f, 33.75f); OperatorC = operatorC ?? new Point(8, 0, 35.2f);
            PlayerFall = playerFall ?? new Point(8, 0, 30);
        }

        // N1 conserva C1. D-053 añade C6 y S3 al final de sus catálogos.
        private static readonly N1bSceneBank[] Banks =
        {
            // N1 también prepara S1: patrulla Z2 y derribaba al operador del banco c (Sentinel en vez de Fall; Claude, 25-nov).
            // Caja y operador de b quedan al este del pasillo de B (borde x=-4,2).
            // c conserva el banco del foso de Z2, fuera del montaje de Z1.
            new N1bSceneBank("N1", "N1_Experimento", 6, 1, "", default,
                new Point(0, .55f, 8), new Point(-3, 0, 8), true, sentinels: 3),
            // D-053 añade Caja_07 y S4 detrás del Guardián (S3); conserva las identidades previas.
            // Banco b al este, fuera de los 12 m de percepción de las patrullas nuevas de Z1.
            new N1bSceneBank("N2", "N2_CampoMagnetico", 7, 1, "Caja_01", new Point(2, .5f, 10),
                new Point(9, .55f, 10), new Point(9, 0, 13), true, sentinels: 4),
            new N1bSceneBank("N3", "N3_AccesoNucleo", 11, 1, "Caja_W1_10", new Point(-3, .5f, 9),
                // N3 usa hitos de viento/NEXUS; los dos estabilizadores heredados están inactivos.
                new Point(9, .55f, 9), new Point(9, 0, 12), true, stabilizers: 0, sentinels: 3, sentinelFall: new Point(9, -4, 24),
                boxC: new Point(9, .55f, 26.75f), operatorC: new Point(9, 0, 28.2f), playerFall: new Point(9, 0, 24))
        };

        public static N1bSceneBank ForScene(string scene) => Array.Find(Banks, b => b.Scene == scene);
    }
}
