using System;

namespace Fracture.Contracts
{
    public enum CampaignQaAction { New, Continue, Join }

    /// <summary>Arranque QA de campaña, independiente del buzón de sesión. La clave vive entre escenas.</summary>
    public sealed class CampaignQaCommandLine
    {
        public const string CampaignFlag = "-fracture-qa-campaign";
        public const string ProgressFlag = "-fracture-qa-progress-key";
        public const string ControlFlag = "-fracture-qa-control";
        public const string QuitAtFlag = "-fracture-qa-quit-at";
        public const string DeferFlag = "-fracture-qa-defer";
        public const string SoloFlag = "-fracture-qa-solo";
        public const string WindowFlag = "-fracture-qa-window-ms";
        public const string WindowAtFlag = "-fracture-qa-window-at";
        public const string Q3Flag = "-fracture-qa-q3";
        public const string KeyPrefix = "fracture.qa.campaign.";
        public static CampaignQaCommandLine Current { get; } = new CampaignQaCommandLine(Environment.GetCommandLineArgs());
        public bool Requested { get; }
        public bool IsValid => Requested && Error == null;
        public string Error { get; private set; }
        public CampaignQaAction Action { get; private set; }
        public string Room { get; private set; }
        public string ProgressKey { get; private set; }
        public string ControlPath { get; private set; }
        public string QuitAt { get; private set; }
        public bool Solo { get; private set; }
        public int WindowMilliseconds { get; private set; }
        public string WindowAt { get; private set; } = "Loading";
        public string Q3Role { get; private set; }
        public string Q3Trial { get; private set; }
        public int Q3Margin { get; private set; }
        private bool _taken;
        private bool _deferred;

        public CampaignQaCommandLine(string[] args)
        {
            if (args == null) return;
            Requested = Array.Exists(args, a => a == CampaignFlag || a == ProgressFlag || a == ControlFlag || a == QuitAtFlag
                || a == DeferFlag || a == SoloFlag || a == WindowFlag || a == WindowAtFlag || a == Q3Flag);
            if (!Requested) return;
            bool campaign = false, progress = false, control = false, quit = false, window = false, windowAt = false;
            for (int i = 0; i < args.Length; ++i)
            {
                string flag = args[i];
                if (flag == "-fracture-host" || flag == "-fracture-join" || flag == "-fracture-individual" || flag == "-fracture-scene")
                { Error = "Campaña QA no admite rutas de arranque anteriores."; return; }
                if (flag == DeferFlag || flag == SoloFlag)
                {
                    if ((flag == DeferFlag && _deferred) || (flag == SoloFlag && Solo))
                    { Error = "Argumento QA duplicado: " + flag; return; }
                    if (flag == DeferFlag) _deferred = true; else Solo = true;
                    continue;
                }
                if (flag != CampaignFlag && flag != ProgressFlag && flag != ControlFlag && flag != QuitAtFlag
                    && flag != WindowFlag && flag != WindowAtFlag && flag != Q3Flag) continue;
                if (flag == Q3Flag)
                {
                    if (Q3Role != null || ++i >= args.Length) { Error = "Q3 duplicado o sin valor."; return; }
                    var fields = args[i].Split(':');
                    if (fields.Length != 3 || (fields[0] != "Host" && fields[0] != "Client")
                        || (fields[1] != "short" && fields[1] != "early" && fields[1] != "edge" && fields[1] != "late")
                        || !int.TryParse(fields[2], out int margin) || margin < 2 || margin > 24)
                    { Error = "Q3 requiere Host|Client:short|early|edge|late:2..24."; return; }
                    Q3Role = fields[0]; Q3Trial = fields[1]; Q3Margin = margin;
                    continue;
                }
                if ((flag == CampaignFlag && campaign) || (flag == ProgressFlag && progress)
                    || (flag == ControlFlag && control) || (flag == QuitAtFlag && quit) || (flag == WindowFlag && window)
                    || (flag == WindowAtFlag && windowAt))
                { Error = "Argumento QA duplicado: " + flag; return; }
                if (++i >= args.Length || Missing(args[i])) { Error = "Falta valor: " + flag; return; }
                if (flag == ControlFlag) { control = true; ControlPath = args[i]; continue; }
                if (flag == WindowAtFlag)
                {
                    windowAt = true; WindowAt = args[i];
                    if (WindowAt != "Loading" && WindowAt != "VictoryCountdown")
                    { Error = "QA window-at requiere VictoryCountdown o Loading."; return; }
                    continue;
                }
                if (flag == WindowFlag)
                {
                    window = true;
                    if (!int.TryParse(args[i], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture,
                        out int milliseconds) || milliseconds < 0 || milliseconds > 30000)
                    { Error = "QA window-ms requiere 0..30000."; return; }
                    WindowMilliseconds = milliseconds;
                    continue;
                }
                if (flag == QuitAtFlag)
                {
                    quit = true; QuitAt = args[i];
                    if (QuitAt != "VictoryCountdown" && QuitAt != "Loading")
                    { Error = "QA quit-at requiere VictoryCountdown o Loading."; return; }
                    continue;
                }
                if (flag == ProgressFlag) { progress = true; ProgressKey = args[i]; continue; }
                campaign = true;
                switch (args[i])
                {
                    case "new": Action = CampaignQaAction.New; break;
                    case "continue": Action = CampaignQaAction.Continue; break;
                    case "join": Action = CampaignQaAction.Join; break;
                    default: Error = "Campaña QA requiere new, continue o join."; return;
                }
                if (++i >= args.Length || Missing(args[i]) || !SessionRequest.TryNormalizeName(args[i], out string room))
                { Error = "Campaña QA requiere una sala válida."; return; }
                Room = room;
            }
            if (!campaign || !progress) { Error = "Campaña QA requiere modo, sala y -fracture-qa-progress-key."; return; }
            if (Q3Role != null && (!control || Solo || window || windowAt || quit))
            { Error = "Q3 requiere control y no admite solo/window/quit-at."; return; }
            if ((_deferred || Solo || window || windowAt) && !control) { Error = "QA defer/solo/window requiere control explícito."; return; }
            if (windowAt && !window) { Error = "QA window-at requiere window-ms explícito."; return; }
            if (!ProgressKey.StartsWith(KeyPrefix, StringComparison.Ordinal) || ProgressKey.Length <= KeyPrefix.Length
                || ProgressKey.Length > 160 || Array.Exists(ProgressKey.ToCharArray(), c =>
                    !(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9') && c != '.' && c != '_' && c != '-'))
                Error = "La clave QA debe usar fracture.qa.campaign.<caso>, con letras ASCII, dígitos, punto, guion o subrayado (máximo 160).";
        }

        private static bool Missing(string value) => string.IsNullOrWhiteSpace(value) || value.StartsWith("-", StringComparison.Ordinal);

        /// <summary>Clear del contexto de llegada no rearma este consumo ni borra la clave QA.</summary>
        public bool TryTake(out CampaignQaAction action, out string room)
        {
            action = Action; room = Room;
            if (_taken || _deferred) return false;
            _taken = true;
            return IsValid;
        }

        public string ResolveProgressKey(string configuredKey)
        {
            if (Requested && !IsValid) throw new InvalidOperationException(Error);
            return IsValid ? ProgressKey : configuredKey;
        }

        /// <summary>Solo el controlador QA explícito puede rearmar el siguiente arranque del menú.</summary>
        public bool RearmForQa(CampaignQaAction action)
        {
            if (!IsValid || string.IsNullOrWhiteSpace(ControlPath)) return false;
            Action = action;
            _taken = false;
            _deferred = false;
            return true;
        }
    }
}
