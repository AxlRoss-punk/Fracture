using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Menú mínimo de prueba para F3-03 (IMGUI, sin assets): nombre de sala, Crear, Unirse, Salir
    /// y estado en vivo. El menú definitivo es F4-01 y reutilizará ISessionGateway.
    /// </summary>
    [RequireComponent(typeof(FusionSessionGateway))]
    public sealed class SessionDebugMenu : MonoBehaviour
    {
        [SerializeField] private string _roomName = "fracture-sala-1";
        private FusionSessionGateway _gateway;
        private string _lastEvent = "Sin sesión";
        private NetLatencyReport _latency;
        private bool _showPanel = true; // se oculta al jugar para no tapar el HUD; F1 lo muestra o lo oculta
        private bool _returningToMenu;
        private bool _launchPending;

        private void Awake()
        {
            _gateway = GetComponent<FusionSessionGateway>();
            if (FusionSessionGateway.Active != null && FusionSessionGateway.Active != _gateway)
            { enabled = false; return; }
            _latency = GetComponent<NetLatencyReport>();
            _gateway.SessionStateChanged += OnStateChanged;
        }

        private System.Collections.IEnumerator Start()
        {
            if (!enabled || (FusionSessionGateway.Active != null && FusionSessionGateway.Active != _gateway)) yield break;
            // La Sala de pruebas puede abrirse sin menú ni selector; comparte el mismo consumo único.
            SessionLaunch.QueueCommandLine(SessionLaunch.TakeCommandLineOnce());
            // Petición del menú principal (F4-01): crear o unirse a la sala elegida
            if (SessionLaunch.TryConsume(out SessionRole launchRole, out string launchRoom, out float joinDelay))
            {
                _roomName = launchRoom;
                _launchPending = true;
                if (joinDelay > 0f) yield return new WaitForSecondsRealtime(joinDelay);
                if (_returningToMenu) yield break;
                _launchPending = false;
                if (launchRole == SessionRole.Host) _gateway.RequestHost(new SessionRequest(launchRoom));
                else _gateway.RequestJoin(new SessionRequest(launchRoom));
            }
            // F3-08d: menú/selector ya consumieron QA. Nunca reinterpretar argumentos persistentes al reentrar.
        }

        public void ReturnToMenu() => BackToMenu();
        private async void BackToMenu()
        {
            if (_returningToMenu) return;
            _returningToMenu = true;
            SessionLaunch.Set(SessionRole.None, null);
            CampaignLaunch.Clear();
            await _gateway.RequestLeaveAsync(); // incluye Joining y Closing, incluso si otro flujo inició el cierre
            await Awaitable.NextFrameAsync(); // deja concluir Destroy del runner y ConnectionHandler antes del menú
            if (this == null) return;
            NetWorldReport.ReportCleanup();
            UnityEngine.SceneManagement.SceneManager.LoadScene("Menu_Principal");
            _gateway.DestroySessionRoot();
        }

        private void OnDestroy()
        {
            if (_gateway != null) _gateway.SessionStateChanged -= OnStateChanged;
        }

        private void OnStateChanged(SessionSnapshot s)
        {
            // D-014 (R-01 de la revisión de Codex): si el host se va o se pierde la conexión, volver al menú con aviso.
            if (s.State == SessionState.Inactive && s.LastReason != SessionEndReason.None && s.LastReason != SessionEndReason.Cancelled)
            {
                if (string.IsNullOrEmpty(SessionLaunch.Notice))
                    SessionLaunch.SetNotice(s.LastReason == SessionEndReason.HostLeft
                        ? "El host salió de la sala. Has vuelto al menú."
                        : s.LastReason == SessionEndReason.IncompatibleVersion ? "Versión o catálogo incompatible con la sala."
                        : "No se pudo mantener la conexión con la sala. Has vuelto al menú.");
                Debug.Log("[Sesión] volviendo al menú: " + SessionLaunch.Notice);
                BackToMenu();
                return;
            }
            if (s.State == SessionState.Playing) _showPanel = false;
            else if (s.State == SessionState.Inactive) _showPanel = true;
            _lastEvent = $"{s.State} · {s.Role} · «{s.SessionName}» · jugadores {s.PlayerCount}/{s.Capacity}"
                + (s.LastReason != SessionEndReason.None ? $" · motivo: {s.LastReason}" : string.Empty);
            Debug.Log("[Sesión] " + _lastEvent);
        }

        private void Update()
        {
            UnityEngine.InputSystem.Keyboard keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.f1Key.wasPressedThisFrame) _showPanel = !_showPanel;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) _showPanel = true;
            if (keyboard != null && keyboard.f10Key.wasPressedThisFrame) BackToMenu();
        }

        private void OnGUI()
        {
            if (!_showPanel) return;
            const float width = 420f;
            GUILayout.BeginArea(new Rect(20, 20, width, 320), GUI.skin.box);
            GUILayout.Label("FRACTURE · Sala cooperativa (prueba F3-03)");
            SessionSnapshot current = _gateway.Current;
            bool inactive = current.State == SessionState.Inactive && !_returningToMenu && !_launchPending;

            GUI.enabled = inactive;
            GUILayout.Label("Nombre de la sala");
            _roomName = GUILayout.TextField(_roomName, 40);
            bool valid = SessionRequest.TryNormalizeName(_roomName, out string normalized);
            GUILayout.BeginHorizontal();
            GUI.enabled = inactive && valid;
            if (GUILayout.Button("Crear sala (host)", GUILayout.Height(32))) _gateway.RequestHost(new SessionRequest(normalized));
            if (GUILayout.Button("Unirse", GUILayout.Height(32))) _gateway.RequestJoin(new SessionRequest(normalized));
            GUILayout.EndHorizontal();

            GUI.enabled = current.State != SessionState.Inactive && current.State != SessionState.Closing && !_returningToMenu;
            if (GUILayout.Button("Salir", GUILayout.Height(28))) _gateway.RequestLeave();
            GUI.enabled = true;

            GUI.enabled = !_returningToMenu;
            if (GUILayout.Button("Volver al menú", GUILayout.Height(26))) BackToMenu();
            GUI.enabled = true;
            GUILayout.Space(6);
            GUILayout.Label("Estado: " + current.State + " · rol " + current.Role);
            GUILayout.Label("Jugadores en la sala: " + current.PlayerCount + " / " + current.Capacity);
            GUILayout.Label("Último evento: " + _lastEvent);
            if (_latency != null) GUILayout.Label("Latencia: " + _latency.Summary);
            GUILayout.EndArea();
        }
    }
}
