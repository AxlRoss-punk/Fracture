using System;
using System.IO;

namespace Fracture.QA
{
    /// <summary>Opt-in único del arnés W6–W9/N2R1. No consume el arranque de sesión.</summary>
    public sealed class WindQaOptions
    {
        public const string DirectoryFlag = "-fracture-windqa";
        public const string RoleFlag = "-fracture-windqa-role";
        public string Directory { get; private set; }
        public string Role { get; private set; }
        public static bool IsFlag(string arg) => arg == DirectoryFlag || arg == RoleFlag;
        public static bool TryParse(string[] args, out WindQaOptions options, out string error)
        {
            options = null; error = null;
            if (args == null || !Array.Exists(args, a => a != null && a.StartsWith(DirectoryFlag, StringComparison.Ordinal))) return false;
            var result = new WindQaOptions();
            for (int i = 0; i < args.Length; ++i)
            {
                string key = args[i];
                if (key == "-fracture-qa-run" || key == "-fracture-automag" || key == "-fracture-n1b"
                    || key == "-fracture-qa-campaign" || key == "-fracture-autofire" || key == "-fracture-autofire-gravity"
                    || key == "-fracture-autowalk" || key == "-fracture-autointeract" || key == "-fracture-autoretry"
                    || key == "-fracture-yaw" || key == "-fracture-pitch")
                { error = "WindQA requiere entrada exclusiva (sin otro arnés)."; return false; }
                if (key == null || !key.StartsWith(DirectoryFlag, StringComparison.Ordinal)) continue;
                if (!IsFlag(key) || ++i >= args.Length || string.IsNullOrWhiteSpace(args[i]) || args[i].StartsWith("-", StringComparison.Ordinal))
                { error = "Opción WindQA desconocida o sin valor."; return false; }
                if (key == DirectoryFlag)
                {
                    if (result.Directory != null) { error = "Directorio WindQA duplicado."; return false; }
                    result.Directory = args[i];
                }
                else
                {
                    if (result.Role != null) { error = "Rol WindQA duplicado."; return false; }
                    result.Role = args[i];
                }
            }
            if (result.Directory == null || (result.Role != "Host" && result.Role != "Cliente"))
            { error = "WindQA requiere directorio y Host|Cliente."; return false; }
            try { result.Directory = Path.GetFullPath(result.Directory); }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is PathTooLongException)
            { error = "Directorio WindQA inválido."; return false; }
            options = result; return true;
        }
    }
}
