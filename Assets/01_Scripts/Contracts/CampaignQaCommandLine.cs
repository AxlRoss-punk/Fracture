using System;

namespace Fracture.Contracts
{
    public enum CampaignQaAction { New, Continue, Join }

    /// <summary>Arranque QA de campaña, independiente del buzón de sesión. La clave vive entre escenas.</summary>
    public sealed class CampaignQaCommandLine
    {
        public const string CampaignFlag = "-fracture-qa-campaign";
        public const string ProgressFlag = "-fracture-qa-progress-key";
        public const string KeyPrefix = "fracture.qa.campaign.";
        public static CampaignQaCommandLine Current { get; } = new CampaignQaCommandLine(Environment.GetCommandLineArgs());
        public bool Requested { get; }
        public bool IsValid => Requested && Error == null;
        public string Error { get; private set; }
        public CampaignQaAction Action { get; private set; }
        public string Room { get; private set; }
        public string ProgressKey { get; private set; }
        private bool _taken;

        public CampaignQaCommandLine(string[] args)
        {
            if (args == null) return;
            Requested = Array.IndexOf(args, CampaignFlag) >= 0 || Array.IndexOf(args, ProgressFlag) >= 0;
            if (!Requested) return;
            bool campaign = false, progress = false;
            for (int i = 0; i < args.Length; ++i)
            {
                string flag = args[i];
                if (flag == "-fracture-host" || flag == "-fracture-join" || flag == "-fracture-individual" || flag == "-fracture-scene")
                { Error = "Campaña QA no admite rutas de arranque anteriores."; return; }
                if (flag != CampaignFlag && flag != ProgressFlag) continue;
                if ((flag == CampaignFlag && campaign) || (flag == ProgressFlag && progress))
                { Error = "Argumento QA duplicado: " + flag; return; }
                if (++i >= args.Length || Missing(args[i])) { Error = "Falta valor: " + flag; return; }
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
            if (_taken) return false;
            _taken = true;
            return IsValid;
        }

        public string ResolveProgressKey(string configuredKey)
        {
            if (Requested && !IsValid) throw new InvalidOperationException(Error);
            return IsValid ? ProgressKey : configuredKey;
        }
    }
}
