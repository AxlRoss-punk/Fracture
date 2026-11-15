using System;
using System.Globalization;

namespace Fracture.QA
{
    /// <summary>Opciones QA explícitas. Un error no debe lanzar parcialmente otro guion.</summary>
    public sealed class MagnetismQaOptions
    {
        public string Script { get; private set; }
        public bool Prepare { get; private set; }
        public double? QuitAfter { get; private set; }
        public double? NewSessionAfter { get; private set; }
        public static bool TryParse(string[] args, out MagnetismQaOptions options, out string error)
        {
            options = null; error = null;
            if (args == null) return false;
            var result = new MagnetismQaOptions();
            bool found = false;
            for (int i = 0; i < args.Length; ++i)
            {
                string arg = args[i];
                if (arg == "-fracture-automag")
                {
                    if (found || ++i >= args.Length || !MagnetismQaSequence.IsScript(args[i]))
                    { error = "Guion automag ausente, repetido o desconocido."; return false; }
                    found = true; result.Script = args[i];
                }
                else if (arg == "-fracture-automag-prepare") result.Prepare = true;
                else if (arg == "-fracture-automag-quit" || arg == "-fracture-automag-new-session")
                {
                    if (++i >= args.Length || !double.TryParse(args[i], NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds)
                        || double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds <= 0 || seconds > 3600
                        || result.QuitAfter.HasValue || result.NewSessionAfter.HasValue)
                    { error = "Usa un único cierre QA, con segundos finitos entre 0 (exclusivo) y 3600."; return false; }
                    if (arg == "-fracture-automag-quit") result.QuitAfter = seconds;
                    else result.NewSessionAfter = seconds;
                }
            }
            if (!found)
            {
                if (result.Prepare || result.QuitAfter.HasValue || result.NewSessionAfter.HasValue)
                    error = "Las opciones automag requieren -fracture-automag <guion>.";
                return false;
            }
            bool host = result.Script.StartsWith("banco-host", StringComparison.Ordinal);
            if ((host && result.QuitAfter.HasValue) || (!host && result.NewSessionAfter.HasValue)
                || (result.Script == "banco-host-pendientes" && !result.Prepare))
            { error = "quit requiere guion cliente; new-session guion host; pendientes requiere prepare."; return false; }
            options = result; return true;
        }
    }
}
