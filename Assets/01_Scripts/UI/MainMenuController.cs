using Fracture.Contracts;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Fracture.UI
{
    /// <summary>
    /// Menú principal simple (F4-01): Individual, Cooperativo (crear o unirse a una sala) y Salir. Construye su
    /// interfaz en código (uGUI + TextMeshPro, sin assets externos). Individual carga la misión; Cooperativo deja
    /// una petición de sesión (SessionLaunch) y carga la escena cooperativa, que crea o se une a la sala.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private string _individualScene = "Mision_Laboratorio";
        [SerializeField] private string _cooperativeScene = "Mision_Laboratorio";
        [SerializeField] private string _defaultRoom = "fracture-sala-1";

        private GameObject _mainPanel, _coopPanel;
        private TMP_InputField _roomField;
        private TMP_Text _coopMessage;
        private Button _hostButton, _joinButton, _hostContinueButton;
        private Button _individualButton, _continueButton, _cooperativeButton, _discardButton;
        private bool _discardArmed;
        private TMP_Text _campaignMessage;
        private CampaignMenuPresentation _campaignMenu;
        private string _sessionNotice;
        private string _campaignDiagnostic;
        public void RejectCampaign(string diagnostic) => _campaignDiagnostic = diagnostic;

        /// <summary>La composición aporta el dominio sin añadir dependencias de UI a Missions.</summary>
        public void ConfigureCampaign(ICampaignCatalog catalog, LevelId saved, bool hasProgress,
            string notice = "", ICampaignSceneLoader loader = null)
        {
            if (_campaignMenu != null) { _campaignMenu.Changed -= RefreshCampaign; _campaignMenu.Close(); }
            _campaignMenu = new CampaignMenuPresentation(catalog, loader ?? new CampaignSceneLoader(), saved, hasProgress, notice);
            _campaignMenu.Changed += RefreshCampaign;
        }

        public bool TryStartNewCampaign() => _campaignMenu != null && _campaignMenu.TryStartNew();
        public void ConfigureManualCampaign(ICampaignCatalog catalog, CampaignSaveLoadResult loaded,
            CampaignSaveStore store, ICampaignSceneLoader loader = null, CampaignSaveDocument importCandidate = null)
        {
            if (_campaignMenu != null) { _campaignMenu.Changed -= RefreshCampaign; _campaignMenu.Close(); }
            _campaignMenu = new CampaignMenuPresentation(catalog, loader ?? new CampaignSceneLoader(), loaded, store, importCandidate);
            _campaignMenu.Changed += RefreshCampaign;
        }
        public bool TryContinueCampaign() => _campaignMenu != null && _campaignMenu.TryContinue();
        public bool TryHostCampaign(string room, bool resume) => _campaignMenu != null && _campaignMenu.TryHost(room, resume);
        public bool TryJoinCampaign(string room) => _campaignMenu != null && _campaignMenu.TryJoin(room);

        // D-067 A2: paleta del HUD D-065 (fondo oscuro, líneas finas teal, acento rojo; sin azul ni violeta).
        private static readonly Color Background = new Color32(0x0B, 0x0D, 0x10, 0xFF);
        private static readonly Color Line = new Color32(0x2E, 0xC4, 0xB6, 0xFF);
        private static readonly Color TextColor = new Color32(0xE6, 0xE4, 0xDE, 0xFF);
        private static readonly Color Dim = new Color32(0x8A, 0x90, 0x96, 0xFF);
        private static readonly Color Warn = new Color32(0xE6, 0xB4, 0x5A, 0xFF);
        private static readonly Color Panel = new Color32(0x14, 0x17, 0x1B, 0xEE);
        private static readonly Color Accent = new Color32(0xE6, 0x39, 0x46, 0xFF);
        private static readonly Color ButtonFill = new Color32(0x1A, 0x1D, 0x22, 0xFF);

        private void Awake()
        {
            if (!string.IsNullOrEmpty(_campaignDiagnostic))
            {
                EnsureEventSystem(); BuildUi();
                _individualButton.interactable = _cooperativeButton.interactable = false;
                NewText(_mainPanel.transform, "ErrorCampana", _campaignDiagnostic, 20, FontStyles.Normal,
                    Color.white, new Vector2(0, -260), new Vector2(480, 90)); return;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1f;
            CampaignLaunch.Clear();
            // QA sin clic: -fracture-host <sala> | -fracture-join <sala> saltan directamente a la sala cooperativa
            // Una sola vez por proceso y compartido con el selector de composición: al volver al menú no se repite.
            string[] args = SessionLaunch.TakeCommandLineOnce();
            var qa = CampaignQaCommandLine.Current;
            if (qa.Requested)
            {
                EnsureEventSystem();
                BuildUi();
                SessionLaunch.Set(SessionRole.None, null);
                if (qa.Error != null) { Debug.LogError("[QA-Campaign] " + qa.Error); return; }
                if (!qa.TryTake(out var action, out string room)) return;
                bool launched = qa.Offline ? (action == CampaignQaAction.Continue ? TryContinueCampaign() : TryStartNewCampaign())
                    : action == CampaignQaAction.Join ? TryJoinCampaign(room)
                    : TryHostCampaign(room, action == CampaignQaAction.Continue);
                if (!launched) Debug.LogError("[QA-Campaign] No se pudo lanzar la campaña: " + (_campaignMenu?.Message ?? "sin catálogo"));
                return;
            }
            // QA (F5, D-039 p. 10): -fracture-scene <escena> elige N1 o el laboratorio del MVP en la misma build.
            int sceneArg = System.Array.IndexOf(args, "-fracture-scene");
            if (sceneArg >= 0 && sceneArg + 1 < args.Length && Application.CanStreamedLevelBeLoaded(args[sceneArg + 1]))
            {
                _individualScene = _cooperativeScene = args[sceneArg + 1];
                // El selector QA conserva sus botones/escenas y nunca crea un contexto que escriba progreso.
                if (_campaignMenu != null) { _campaignMenu.Changed -= RefreshCampaign; _campaignMenu.Close(); _campaignMenu = null; }
            }
            EnsureEventSystem();
            BuildUi();
            if (System.Array.IndexOf(args, "-fracture-individual") >= 0)
            {
                SceneManager.LoadScene(_individualScene); // QA (F4-05): entra directo a la misión individual
                return;
            }
            if (SessionLaunch.QueueCommandLine(args))
            {
                SceneManager.LoadScene(_cooperativeScene);
                return;
            }
            // D-069d: portada de 5 s solo en el arranque normal (ni QA ni salto directo), una vez por proceso.
            if (sceneArg < 0) SplashScreen.ShowOnce(transform);
        }
        private void Update()
        { CampaignSaveQueue.PumpAll(); _campaignMenu?.RefreshManualSave(); }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.transform.SetAsLastSibling();
        }

        private void BuildUi()
        {
            var canvasGo = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;

            var background = NewImage(canvasGo.transform, "Fondo", Background);
            Stretch(background.rectTransform);

            bool campaign = _campaignMenu != null;
            _mainPanel = NewPanel(canvasGo.transform, "PanelPrincipal", new Vector2(campaign ? 560 : 520, campaign ? 650 : 520));
            NewText(_mainPanel.transform, "Titulo", "FRACTURE", 64, FontStyles.Bold, TextColor, new Vector2(0, campaign ? 260 : 190), new Vector2(480, 90));
            var rule = NewImage(_mainPanel.transform, "LineaTitulo", Line); rule.raycastTarget = false;
            rule.rectTransform.sizeDelta = new Vector2(360, 2); rule.rectTransform.anchoredPosition = new Vector2(0, campaign ? 228 : 158);
            NewText(_mainPanel.transform, "Subtitulo", "REALITY WARFARE", 24, FontStyles.Normal, Accent, new Vector2(0, campaign ? 205 : 135), new Vector2(480, 40));
            _individualButton = NewButton(_mainPanel.transform, "Individual", campaign ? (_campaignMenu.ManualSaves ? "Nueva partida" : "Nueva campaña") : "Individual", new Vector2(0, campaign ? 120 : 40), OnIndividual);
            if (campaign)
            {
                _continueButton = NewButton(_mainPanel.transform, "Continuar", _campaignMenu.ContinueLabel, new Vector2(0, 45), OnContinue);
                // Ocupa el hueco de Continuar solo cuando el guardado es inválido (Continuar no es posible entonces).
                _discardButton = NewButton(_mainPanel.transform, "Descartar", "Descartar guardado", new Vector2(0, 45), OnDiscard);
            }
            _cooperativeButton = NewButton(_mainPanel.transform, "Cooperativo", "Cooperativo (2 jugadores)", new Vector2(0, campaign ? -30 : -40), OnCooperative);
            NewButton(_mainPanel.transform, "Salir", "Salir", new Vector2(0, campaign ? -105 : -120), OnExit);
            if (campaign)
                _campaignMessage = NewText(_mainPanel.transform, "Progreso", string.Empty, 20, FontStyles.Normal, Warn, new Vector2(0, -190), new Vector2(520, 90));
            NewText(_mainPanel.transform, "Pie", "Dispara al mundo, no al enemigo", 20, FontStyles.Italic, Dim, new Vector2(0, campaign ? -275 : -205), new Vector2(480, 30));

            _coopPanel = NewPanel(canvasGo.transform, "PanelCooperativo", new Vector2(620, campaign ? 650 : 520));
            NewText(_coopPanel.transform, "TituloCoop", "Cooperativo", 48, FontStyles.Bold, TextColor, new Vector2(0, 205), new Vector2(560, 70));
            NewText(_coopPanel.transform, "EtiquetaSala", "Nombre de la sala (los dos jugadores usan el mismo)", 22, FontStyles.Normal, Color.white, new Vector2(0, 125), new Vector2(560, 30));
            _roomField = NewInput(_coopPanel.transform, "NombreSala", _defaultRoom, new Vector2(0, 75));
            _roomField.onValueChanged.AddListener(_ => RefreshCoop());
            _hostButton = NewButton(_coopPanel.transform, "Crear", campaign ? "Crear sala — Nueva campaña" : "Crear sala (host)", new Vector2(0, -5), () => OnLaunch(SessionRole.Host));
            if (campaign)
                _hostContinueButton = NewButton(_coopPanel.transform, "CrearContinuar", _campaignMenu.HostContinueLabel,
                    new Vector2(0, -80), () => OnLaunch(SessionRole.Host, true));
            _joinButton = NewButton(_coopPanel.transform, "Unirse", "Unirse a la sala", new Vector2(0, campaign ? -155 : -85), () => OnLaunch(SessionRole.Client));
            NewButton(_coopPanel.transform, "Volver", "Volver", new Vector2(0, campaign ? -230 : -165), OnBack);
            _coopMessage = NewText(_coopPanel.transform, "Mensaje", string.Empty, 20, FontStyles.Normal, Warn, new Vector2(0, campaign ? -285 : -225), new Vector2(560, 50));

            _coopPanel.SetActive(false);
            string notice = SessionLaunch.ConsumeNotice();
            if (!string.IsNullOrEmpty(notice) && campaign)
                _sessionNotice = notice;
            else if (!string.IsNullOrEmpty(notice))
                NewText(_mainPanel.transform, "Aviso", notice, 22, FontStyles.Bold, Warn, new Vector2(0, -250), new Vector2(500, 60));
            RefreshCoop();
            RefreshCampaign();
        }

        private void RefreshCampaign()
        {
            if (_campaignMenu == null) return;
            if (_individualButton) _individualButton.interactable = _campaignMenu.CanStartNew;
            if (_continueButton) _continueButton.interactable = _campaignMenu.CanContinue;
            bool discard = _campaignMenu.CanDiscardInvalid;
            if (!discard) _discardArmed = false;
            if (_discardButton)
            {
                _discardButton.gameObject.SetActive(discard);
                _discardButton.GetComponentInChildren<TMP_Text>().text = _discardArmed
                    ? "Confirmar descarte" : "Descartar guardado";
            }
            if (_continueButton) _continueButton.gameObject.SetActive(!discard);
            if (_cooperativeButton) _cooperativeButton.interactable = !_campaignMenu.IsLoading;
            RefreshCoop();
            if (_campaignMessage)
            {
                string message = _campaignMenu.Message;
                if (!string.IsNullOrEmpty(_sessionNotice))
                    message = _sessionNotice + (string.IsNullOrEmpty(message) ? string.Empty : "\n" + message);
                string explanation = _campaignMenu.ContinueExplanation;
                _campaignMessage.text = string.IsNullOrEmpty(message) ? explanation : message
                    + (string.IsNullOrEmpty(explanation) ? string.Empty : "\n" + explanation);
            }
        }

        private void RefreshCoop()
        {
            bool valid = SessionRequest.TryNormalizeName(_roomField != null ? _roomField.text : string.Empty, out _);
            if (_hostButton != null) _hostButton.interactable = valid && (_campaignMenu == null || _campaignMenu.CanStartNew);
            if (_hostContinueButton != null) _hostContinueButton.interactable = valid && _campaignMenu.CanContinue;
            if (_joinButton != null) _joinButton.interactable = valid && (_campaignMenu == null || _campaignMenu.CanJoin);
            if (_coopMessage != null) _coopMessage.text = !valid ? "Escribe un nombre de sala válido."
                : _campaignMenu != null ? (_campaignMenu.IsLoading ? _campaignMenu.Message : _campaignMenu.ContinueExplanation) : string.Empty;
        }

        private void OnIndividual()
        {
            if (_campaignMenu != null)
            {
                if (TryStartNewCampaign()) ProvisionalSounds.Play(SoundCue.Click);
                return;
            }
            CampaignLaunch.Clear();
            SessionLaunch.Set(SessionRole.None, null);
            ProvisionalSounds.Play(SoundCue.Click);
            SceneManager.LoadScene(_individualScene);
        }

        private void OnContinue()
        { if (TryContinueCampaign()) ProvisionalSounds.Play(SoundCue.Click); }

        /// <summary>Dos pulsaciones: la primera arma la confirmación; la segunda aparta los registros (sin borrarlos).</summary>
        private void OnDiscard()
        {
            if (_campaignMenu == null || !_campaignMenu.CanDiscardInvalid) return;
            ProvisionalSounds.Play(SoundCue.Click);
            if (!_discardArmed) { _discardArmed = true; RefreshCampaign(); return; }
            _discardArmed = false; _campaignMenu.TryDiscardInvalid(); RefreshCampaign();
        }

        private void OnCooperative()
        {
            ProvisionalSounds.Play(SoundCue.Click);
            _mainPanel.SetActive(false);
            _coopPanel.SetActive(true);
            RefreshCoop();
        }

        private void OnBack()
        {
            ProvisionalSounds.Play(SoundCue.Click);
            _coopPanel.SetActive(false);
            _mainPanel.SetActive(true);
        }

        private void OnLaunch(SessionRole role, bool resume = false)
        {
            if (!SessionRequest.TryNormalizeName(_roomField.text, out string room)) { ProvisionalSounds.Play(SoundCue.Invalid); RefreshCoop(); return; }
            if (_campaignMenu != null)
            {
                bool launched = role == SessionRole.Host ? TryHostCampaign(room, resume) : TryJoinCampaign(room);
                if (launched) ProvisionalSounds.Play(SoundCue.Click);
                return;
            }
            ProvisionalSounds.Play(SoundCue.Click);
            CampaignLaunch.Clear();
            SessionLaunch.Set(role, room);
            _hostButton.interactable = false;
            _joinButton.interactable = false;
            _coopMessage.text = role == SessionRole.Host ? "Cargando… la sala tarda en crearse." : "Cargando… uniéndose a la sala.";
            SceneManager.LoadScene(_cooperativeScene);
        }

        private void OnDestroy()
        {
            if (_campaignMenu == null) return;
            _campaignMenu.Changed -= RefreshCampaign;
            _campaignMenu.Close();
        }

        private static void OnExit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // --- Utilidades de interfaz (sin assets) ---
        private static Image NewImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        /// <summary>D-067 A2: borde fino teal como las líneas del HUD.</summary>
        private static void Frame(Image image)
        {
            var outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(Line.r, Line.g, Line.b, .85f); outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static GameObject NewPanel(Transform parent, string name, Vector2 size)
        {
            Image image = NewImage(parent, name, Panel);
            Frame(image);
            image.rectTransform.sizeDelta = size;
            return image.gameObject;
        }

        private static TMP_Text NewText(Transform parent, string name, string text, float size, FontStyles style, Color color, Vector2 position, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            var rect = tmp.rectTransform;
            rect.anchoredPosition = position;
            rect.sizeDelta = box;
            return tmp;
        }

        private static Button NewButton(Transform parent, string name, string label, Vector2 position, UnityEngine.Events.UnityAction onClick)
        {
            Image image = NewImage(parent, name, Color.white);
            Frame(image);
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.sizeDelta = new Vector2(420, 62);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = ButtonFill;
            colors.highlightedColor = new Color32(0x1F, 0x4A, 0x46, 0xFF);
            colors.pressedColor = new Color32(0x5A, 0x1C, 0x21, 0xFF);
            colors.disabledColor = new Color32(0x14, 0x16, 0x19, 0x99);
            button.colors = colors;
            button.onClick.AddListener(onClick);
            NewText(image.transform, "Texto", label, label.Length > 28 ? 22 : 28, FontStyles.Bold, Color.white, Vector2.zero, new Vector2(400, 50));
            return button;
        }

        private static TMP_InputField NewInput(Transform parent, string name, string initial, Vector2 position)
        {
            Image image = NewImage(parent, name, new Color32(0x0B, 0x0D, 0x10, 0xFF));
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.sizeDelta = new Vector2(420, 52);
            var viewport = new GameObject("Area", typeof(RectTransform), typeof(RectMask2D));
            viewport.transform.SetParent(image.transform, false);
            Stretch((RectTransform)viewport.transform);
            ((RectTransform)viewport.transform).offsetMin = new Vector2(12, 4);
            ((RectTransform)viewport.transform).offsetMax = new Vector2(-12, -4);
            TMP_Text text = NewText(viewport.transform, "Texto", string.Empty, 26, FontStyles.Normal, Color.white, Vector2.zero, Vector2.zero);
            Stretch(text.rectTransform);
            text.alignment = TextAlignmentOptions.Left;
            var field = image.gameObject.AddComponent<TMP_InputField>();
            field.textViewport = (RectTransform)viewport.transform;
            field.textComponent = text;
            field.characterLimit = 40;
            field.text = initial;
            return field;
        }
    }
}
