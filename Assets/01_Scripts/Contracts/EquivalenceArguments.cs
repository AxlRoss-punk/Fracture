using System;
using System.IO;
using Fracture.Contracts;

namespace Fracture.QA
{
    /// <summary>No consume SessionLaunch ni activa QA por argumentos de sesión.</summary>
    public sealed class EquivalenceArguments
    {
        public string Scenario { get; private set; }
        public string PeerScenario { get; private set; } = "Quieto";
        public string Output { get; private set; }
        public string Run { get; private set; } = "n1";
        public bool Teleport { get; private set; }
        public bool AdhesionRequested { get; private set; }
        public MagneticPolarity AdhesionSign { get; private set; }
        public const string AdhesionFlag = "-fracture-qa-adhere";
        public const string N2Flag = "-fracture-qa-n2";
        public string N2Case { get; private set; }
        public bool N2Requested => N2Case != null;
        public static bool IsN2Case(string value) => value == "E1" || value == "E2" || value == "E3"
            || value == "E4" || value == "E5" || value == "E6" || value == "E7" || value == "E8"
            || value == "F1" || value == "F2" || value == "F3" || value == "F4" || value == "F5" || value == "S" || value == "G";

        /// <summary>Opciones del controlador de campaña QA (F5-08a-Qauto); las valida CampaignQaCommandLine.</summary>
        private static bool IsCampaignQaFlag(string a) => a == CampaignQaCommandLine.CampaignFlag
            || a == CampaignQaCommandLine.ProgressFlag || a == CampaignQaCommandLine.ControlFlag
            || a == CampaignQaCommandLine.QuitAtFlag || a == CampaignQaCommandLine.WindowFlag
            || a == CampaignQaCommandLine.WindowAtFlag || a == CampaignQaCommandLine.Q3Flag
            || a == CampaignQaCommandLine.DeferFlag || a == CampaignQaCommandLine.SoloFlag
            || a == CampaignQaCommandLine.ProfileFlag || a == CampaignQaCommandLine.OfflineFlag || a == CampaignQaCommandLine.SeedFlag
            || Array.IndexOf(D058ClosureFlags, a) >= 0;

        /// <summary>Opciones exactas del observador de cierre D058 (las valida D058QaClosureRuntime); cualquier otra variante sigue siendo desconocida.</summary>
        public static readonly string[] D058ClosureFlags =
        {
            "-fracture-qa-d058-scenario", "-fracture-qa-d058-control", "-fracture-qa-d058-operator",
            "-fracture-qa-d058-auto", "-fracture-qa-d058-cut",
        };

        public static bool TryParse(string[] args, out EquivalenceArguments config, out string error)
        {
            config = null; error = null;
            int profileArg = args == null ? -1 : Array.IndexOf(args, CampaignQaCommandLine.ProfileFlag);
            if (profileArg >= 0 && profileArg + 1 < args.Length && args[profileArg + 1] == "D058"
                && Array.IndexOf(args, "-fracture-qa-run") >= 0)
            { error = "T1 legacy no acredita D058; falta el prólogo de jefe versionado."; return false; }
            if (args != null && Array.IndexOf(args, N2Flag) >= 0)
                return TryParseN2(args, out config, out error);
            if (args != null && Array.IndexOf(args, AdhesionFlag) >= 0)
                return TryParseAdhesion(args, out config, out error);
            // Lista explícita de opciones del arnés independiente: se validan juntas y no activan N1.
            if (args != null && Array.Exists(args, WindQaOptions.IsFlag))
            {
                WindQaOptions.TryParse(args, out _, out error);
                return false;
            }
            if (args == null || Array.IndexOf(args, "-fracture-qa-run") < 0)
            {
                if (args != null && Array.Exists(args, a => a != null && a.StartsWith("-fracture-qa-", StringComparison.Ordinal)
                    && !IsCampaignQaFlag(a)))
                    error = "QA requiere -fracture-qa-run y -fracture-qa-out.";
                return false;
            }
            var result = new EquivalenceArguments();
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < args.Length; ++i)
            {
                string key = args[i];
                // El menú consume estas opciones; no pertenecen al plan de entrada N1.
                if (key == CampaignQaCommandLine.CampaignFlag) { i += 2; continue; }
                if (key == CampaignQaCommandLine.ProgressFlag || key == CampaignQaCommandLine.ControlFlag
                    || key == CampaignQaCommandLine.QuitAtFlag || key == CampaignQaCommandLine.WindowFlag
                    || key == CampaignQaCommandLine.WindowAtFlag || key == CampaignQaCommandLine.Q3Flag
                    || key == CampaignQaCommandLine.ProfileFlag || key == CampaignQaCommandLine.SeedFlag) { ++i; continue; }
                if (key == CampaignQaCommandLine.DeferFlag || key == CampaignQaCommandLine.SoloFlag || key == CampaignQaCommandLine.OfflineFlag) continue;
                if (key == null || !key.StartsWith("-fracture-qa-", StringComparison.Ordinal)) continue;
                if (!seen.Add(key)) { error = "Argumento QA duplicado: " + key; return false; }
                if (key == "-fracture-qa-teleport") { result.Teleport = true; continue; }
                if (key != "-fracture-qa-run" && key != "-fracture-qa-out" && key != "-fracture-qa-id"
                    && key != "-fracture-qa-peer-run") { error = "Argumento QA desconocido: " + key; return false; }
                if (++i >= args.Length || string.IsNullOrWhiteSpace(args[i]) || args[i].StartsWith("-", StringComparison.Ordinal))
                { error = "Falta valor: " + key; return false; }
                if (key == "-fracture-qa-run") result.Scenario = args[i];
                else if (key == "-fracture-qa-peer-run") result.PeerScenario = args[i];
                else if (key == "-fracture-qa-out") result.Output = args[i];
                else result.Run = args[i];
            }
            if (!EquivalenceSequence.IsScenario(result.Scenario) || !EquivalenceSequence.IsScenario(result.PeerScenario))
            { error = "Guion QA desconocido."; return false; }
            if (string.IsNullOrWhiteSpace(result.Output)) { error = "Falta -fracture-qa-out."; return false; }
            if (result.Run.Length == 0 || result.Run.Length > 80 || Array.Exists(result.Run.ToCharArray(), c => !char.IsLetterOrDigit(c) && c != '-' && c != '_'))
            { error = "QA id admite letras, dígitos, guion y subrayado (1..80)."; return false; }
            try { result.Output = Path.GetFullPath(result.Output); }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is PathTooLongException)
            { error = "Carpeta QA inválida."; return false; }
            config = result;
            return true;
        }

        private static bool TryParseN2(string[] args, out EquivalenceArguments config, out string error)
        {
            config = null; error = null;
            var result = new EquivalenceArguments();
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < args.Length; ++i)
            {
                string key = args[i];
                if (key == N2Flag || key == "-fracture-qa-out")
                {
                    if (!seen.Add(key) || ++i >= args.Length || string.IsNullOrWhiteSpace(args[i])
                        || args[i].StartsWith("-", StringComparison.Ordinal))
                    { error = "N2 QA: opción duplicada o sin valor: " + key; return false; }
                    if (key == N2Flag) result.N2Case = args[i]; else result.Output = args[i];
                }
                else if (key != null && (key.StartsWith("-fracture-qa-", StringComparison.Ordinal)
                    || key.StartsWith("-fracture-windqa", StringComparison.Ordinal)
                    || key.StartsWith("-fracture-auto", StringComparison.Ordinal) || key == "-fracture-n1b"
                    || key == "-fracture-nosentinel" || key == "-fracture-yaw" || key == "-fracture-pitch"))
                { error = "N2 QA requiere entrada exclusiva: " + key; return false; }
            }
            if (!IsN2Case(result.N2Case) || string.IsNullOrWhiteSpace(result.Output))
            { error = "N2 QA requiere caso E1..E8/F1..F5/S y -fracture-qa-out."; return false; }
            try { result.Output = Path.GetFullPath(result.Output); }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is PathTooLongException)
            { error = "Carpeta QA inválida."; return false; }
            // La evidencia de N2 nunca acaba en Temp, ni siquiera al invocar el Player directamente.
            if (Array.Exists(result.Output.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                p => string.Equals(p, "Temp", StringComparison.OrdinalIgnoreCase)))
            { error = "N2 QA: la salida no puede estar en Temp."; return false; }
            config = result; return true;
        }

        private static bool TryParseAdhesion(string[] args, out EquivalenceArguments config, out string error)
        {
            config = null; error = null;
            var result = new EquivalenceArguments { AdhesionRequested = true };
            bool seen = false;
            for (int i = 0; i < args.Length; ++i)
            {
                string key = args[i];
                if (key == AdhesionFlag)
                {
                    if (seen || ++i >= args.Length) { error = "Adhesión QA duplicada o sin signo."; return false; }
                    seen = true;
                    if (args[i] == "+") result.AdhesionSign = MagneticPolarity.Positive;
                    else if (args[i] == "-") result.AdhesionSign = MagneticPolarity.Negative;
                    else if (args[i] != "observe") { error = "Adhesión QA requiere +, - u observe."; return false; }
                }
                else if (key != null && (key.StartsWith("-fracture-qa-", StringComparison.Ordinal)
                    || key.StartsWith("-fracture-windqa", StringComparison.Ordinal)
                    || key == "-fracture-automag" || key == "-fracture-n1b" || key == "-fracture-nosentinel"
                    || key.StartsWith("-fracture-auto", StringComparison.Ordinal) || key == "-fracture-yaw" || key == "-fracture-pitch"))
                { error = "Adhesión QA requiere entrada exclusiva: " + key; return false; }
            }
            config = result;
            return true;
        }
    }
}
