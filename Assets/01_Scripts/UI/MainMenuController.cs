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
        private Button _hostButton, _joinButton;

        private static readonly Color Background = new Color(0.04f, 0.05f, 0.1f, 1f);
        private static readonly Color Panel = new Color(0.08f, 0.1f, 0.2f, 0.95f);
        private static readonly Color Accent = new Color(0.2f, 0.55f, 1f, 1f);
        private static readonly Color Violet = new Color(0.55f, 0.3f, 0.9f, 1f);

        private void Awake()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1f;
            EnsureEventSystem();
            BuildUi();
            // QA sin clic: -fracture-host <sala> | -fracture-join <sala> saltan directamente a la sala cooperativa
            // Una sola vez por proceso y compartido con el selector de composición: al volver al menú no se repite.
            string[] args = SessionLaunch.TakeCommandLineOnce();
            // QA (F5, D-039 p. 10): -fracture-scene <escena> elige N1 o el laboratorio del MVP en la misma build.
            int sceneArg = System.Array.IndexOf(args, "-fracture-scene");
            if (sceneArg >= 0 && sceneArg + 1 < args.Length && Application.CanStreamedLevelBeLoaded(args[sceneArg + 1]))
                _individualScene = _cooperativeScene = args[sceneArg + 1];
            if (System.Array.IndexOf(args, "-fracture-individual") >= 0)
            {
                SceneManager.LoadScene(_individualScene); // QA (F4-05): entra directo a la misión individual
                return;
            }
            if (SessionLaunch.QueueCommandLine(args))
                SceneManager.LoadScene(_cooperativeScene);
        }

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

            _mainPanel = NewPanel(canvasGo.transform, "PanelPrincipal", new Vector2(520, 520));
            NewText(_mainPanel.transform, "Titulo", "FRACTURE", 64, FontStyles.Bold, Accent, new Vector2(0, 190), new Vector2(480, 90));
            NewText(_mainPanel.transform, "Subtitulo", "Reality Warfare", 28, FontStyles.Normal, Violet, new Vector2(0, 135), new Vector2(480, 40));
            NewButton(_mainPanel.transform, "Individual", "Individual", new Vector2(0, 40), OnIndividual);
            NewButton(_mainPanel.transform, "Cooperativo", "Cooperativo (2 jugadores)", new Vector2(0, -40), OnCooperative);
            NewButton(_mainPanel.transform, "Salir", "Salir", new Vector2(0, -120), OnExit);
            NewText(_mainPanel.transform, "Pie", "Dispara al mundo, no al enemigo", 20, FontStyles.Italic, new Color(0.7f, 0.75f, 0.9f), new Vector2(0, -205), new Vector2(480, 30));

            _coopPanel = NewPanel(canvasGo.transform, "PanelCooperativo", new Vector2(620, 520));
            NewText(_coopPanel.transform, "TituloCoop", "Cooperativo", 48, FontStyles.Bold, Accent, new Vector2(0, 205), new Vector2(560, 70));
            NewText(_coopPanel.transform, "EtiquetaSala", "Nombre de la sala (los dos jugadores usan el mismo)", 22, FontStyles.Normal, Color.white, new Vector2(0, 125), new Vector2(560, 30));
            _roomField = NewInput(_coopPanel.transform, "NombreSala", _defaultRoom, new Vector2(0, 75));
            _roomField.onValueChanged.AddListener(_ => RefreshCoop());
            _hostButton = NewButton(_coopPanel.transform, "Crear", "Crear sala (host)", new Vector2(0, -5), () => OnLaunch(SessionRole.Host));
            _joinButton = NewButton(_coopPanel.transform, "Unirse", "Unirse a la sala", new Vector2(0, -85), () => OnLaunch(SessionRole.Client));
            NewButton(_coopPanel.transform, "Volver", "Volver", new Vector2(0, -165), OnBack);
            _coopMessage = NewText(_coopPanel.transform, "Mensaje", string.Empty, 20, FontStyles.Normal, new Color(1f, 0.7f, 0.3f), new Vector2(0, -225), new Vector2(560, 30));

            _coopPanel.SetActive(false);
            string notice = SessionLaunch.ConsumeNotice();
            if (!string.IsNullOrEmpty(notice))
                NewText(_mainPanel.transform, "Aviso", notice, 22, FontStyles.Bold, new Color(1f, 0.7f, 0.3f), new Vector2(0, -250), new Vector2(500, 60));
            RefreshCoop();
        }

        private void RefreshCoop()
        {
            bool valid = SessionRequest.TryNormalizeName(_roomField != null ? _roomField.text : string.Empty, out _);
            if (_hostButton != null) _hostButton.interactable = valid;
            if (_joinButton != null) _joinButton.interactable = valid;
            if (_coopMessage != null) _coopMessage.text = valid ? string.Empty : "Escribe un nombre de sala válido.";
        }

        private void OnIndividual()
        {
            SessionLaunch.Set(SessionRole.None, null);
            ProvisionalSounds.Play(SoundCue.Click);
            SceneManager.LoadScene(_individualScene);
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

        private void OnLaunch(SessionRole role)
        {
            if (!SessionRequest.TryNormalizeName(_roomField.text, out string room)) { ProvisionalSounds.Play(SoundCue.Invalid); RefreshCoop(); return; }
            ProvisionalSounds.Play(SoundCue.Click);
            SessionLaunch.Set(role, room);
            _hostButton.interactable = false;
            _joinButton.interactable = false;
            _coopMessage.text = role == SessionRole.Host ? "Cargando… la sala tarda en crearse." : "Cargando… uniéndose a la sala.";
            SceneManager.LoadScene(_cooperativeScene);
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

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static GameObject NewPanel(Transform parent, string name, Vector2 size)
        {
            Image image = NewImage(parent, name, Panel);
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
            Image image = NewImage(parent, name, new Color(0.12f, 0.2f, 0.45f, 1f));
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.sizeDelta = new Vector2(420, 62);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.12f, 0.2f, 0.45f, 1f);
            colors.highlightedColor = new Color(0.2f, 0.4f, 0.8f, 1f);
            colors.pressedColor = new Color(0.1f, 0.3f, 0.6f, 1f);
            colors.disabledColor = new Color(0.12f, 0.15f, 0.25f, 0.6f);
            button.colors = colors;
            button.onClick.AddListener(onClick);
            NewText(image.transform, "Texto", label, 28, FontStyles.Bold, Color.white, Vector2.zero, new Vector2(400, 50));
            return button;
        }

        private static TMP_InputField NewInput(Transform parent, string name, string initial, Vector2 position)
        {
            Image image = NewImage(parent, name, new Color(0.02f, 0.03f, 0.08f, 1f));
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
