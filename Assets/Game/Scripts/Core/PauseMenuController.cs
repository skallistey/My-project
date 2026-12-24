using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Runtime pause menu for the gameplay scene. The menu is created at runtime,
/// so it does not modify the authored gameplay Canvas or the main-menu UI.
/// </summary>
public sealed class PauseMenuController : MonoBehaviour
{
    private const string GameplaySceneName = "IsometricWorld";
    private const string LegacyGameplaySceneName = "IsometricPrototype";
    private static PauseMenuController instance;

    private GameObject canvasObject;
    private GameObject menuPanel;
    private GameObject savePanel;
    private GameObject exitWarningPanel;
    private float autosaveElapsed;
    private InputField saveNameInput;
    private Text saveStatus;
    private Text titleText;
    private Button continueButton;
    private Button saveButton;
    private Button exitButton;
    private Button confirmSaveButton;
    private Button cancelSaveButton;
    private bool isPaused;

    public static bool IsPaused => instance != null && instance.isPaused;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == GameplaySceneName || scene.name == LegacyGameplaySceneName)
        {
            if (instance == null)
            {
                GameObject host = new GameObject("Pause Menu Controller");
                instance = host.AddComponent<PauseMenuController>();
                DontDestroyOnLoad(host);
            }
            instance.EnsureInterface();
            instance.autosaveElapsed = 0f;
        }
        else if (instance != null)
        {
            LocalizationManager.LanguageChanged -= instance.RefreshLocalization;
            instance.ClosePause();
            if (instance.canvasObject != null)
                Destroy(instance.canvasObject);
            instance.canvasObject = null;
            instance.menuPanel = null;
            instance.savePanel = null;
        }
    }

    private void Update()
    {
        if (!isPaused)
        {
            autosaveElapsed += Time.unscaledDeltaTime;
            float interval = GameSettings.AutosaveIntervalMinutes * 60f;
            if (autosaveElapsed >= interval)
            {
                autosaveElapsed = 0f;
                SaveManager.CreateAutoSave();
            }
        }
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            TogglePause();
#endif
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        Time.timeScale = 1f;
    }

    private void EnsureInterface()
    {
        if (canvasObject != null)
            return;

        EnsureEventSystem();
        BuildInterface();
        LocalizationManager.LanguageChanged += RefreshLocalization;
        RefreshLocalization();
    }

    private void EnsureEventSystem()
    {
        if (EventSystem.current != null)
            return;

        GameObject eventSystem = new GameObject("EventSystem",
            typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
    }

    private void BuildInterface()
    {
        canvasObject = new GameObject("Pause Menu Canvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        Image veil = CreateImage(canvasObject.transform, "Soft Dim Overlay",
            new Color(0.035f, 0.055f, 0.045f, 0.68f));
        Stretch(veil.rectTransform);

        // A translucent, low-contrast layer gives the paused world a softly frosted look.
        Image haze = CreateImage(canvasObject.transform, "Frosted Haze",
            new Color(0.72f, 0.78f, 0.70f, 0.10f));
        Stretch(haze.rectTransform);

        Image frame = CreateImage(canvasObject.transform, "Wooden Frame",
            new Color(0.30f, 0.17f, 0.085f, 1f));
        SetCentered(frame.rectTransform, new Vector2(620, 590));

        Image panel = CreateImage(frame.transform, "Dark Wood Panel",
            new Color(0.12f, 0.17f, 0.125f, 0.98f));
        StretchWithInsets(panel.rectTransform, 12);

        Image topTrim = CreateImage(panel.transform, "Top Wooden Trim",
            new Color(0.66f, 0.43f, 0.20f, 1f));
        SetAnchored(topTrim.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0, -18), new Vector2(520, 8));

        titleText = CreateText(panel.transform, "Pause Title", string.Empty, 42,
            FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(0.08f, 0.79f),
            new Vector2(0.92f, 0.96f), Vector2.zero, Vector2.zero);

        menuPanel = new GameObject("Pause Actions", typeof(RectTransform));
        menuPanel.transform.SetParent(panel.transform, false);
        Stretch(menuPanel.GetComponent<RectTransform>());
        continueButton = CreateWoodButton(menuPanel.transform, "Continue Button",
            new Vector2(0.18f, 0.61f), new Vector2(0.82f, 0.75f));
        saveButton = CreateWoodButton(menuPanel.transform, "Save Button",
            new Vector2(0.18f, 0.40f), new Vector2(0.82f, 0.54f));
        exitButton = CreateWoodButton(menuPanel.transform, "Exit Button",
            new Vector2(0.18f, 0.19f), new Vector2(0.82f, 0.33f));

        continueButton.onClick.AddListener(ClosePause);
        saveButton.onClick.AddListener(ShowSavePanel);
        exitButton.onClick.AddListener(ExitToMainMenu);

        savePanel = new GameObject("Manual Save Panel", typeof(RectTransform));
        savePanel.transform.SetParent(panel.transform, false);
        Stretch(savePanel.GetComponent<RectTransform>());

        CreateText(savePanel.transform, "Save Heading", string.Empty, 30,
            FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(0.08f, 0.68f),
            new Vector2(0.92f, 0.84f), Vector2.zero, Vector2.zero);

        Image inputBackground = CreateImage(savePanel.transform, "Save Name Field",
            new Color(0.91f, 0.86f, 0.70f, 1f));
        SetAnchored(inputBackground.rectTransform, new Vector2(0.12f, 0.48f),
            new Vector2(0.88f, 0.62f), Vector2.zero, Vector2.zero);
        saveNameInput = inputBackground.gameObject.AddComponent<InputField>();
        saveNameInput.characterLimit = SaveManager.MaxSaveNameLength;
        saveNameInput.lineType = InputField.LineType.SingleLine;
        saveNameInput.contentType = InputField.ContentType.Standard;
        saveNameInput.targetGraphic = inputBackground;

        Text inputText = CreateText(inputBackground.transform, "Input Text", string.Empty, 24,
            FontStyle.Normal, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
            new Vector2(14, 4), new Vector2(-14, -4));
        inputText.color = new Color(0.16f, 0.16f, 0.12f, 1f);
        Text placeholder = CreateText(inputBackground.transform, "Placeholder", string.Empty, 21,
            FontStyle.Italic, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
            new Vector2(14, 4), new Vector2(-14, -4));
        placeholder.color = new Color(0.38f, 0.38f, 0.31f, 0.75f);
        saveNameInput.textComponent = inputText;
        saveNameInput.placeholder = placeholder;

        saveStatus = CreateText(savePanel.transform, "Save Status", string.Empty, 18,
            FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(0.08f, 0.34f),
            new Vector2(0.92f, 0.44f), Vector2.zero, Vector2.zero);

        confirmSaveButton = CreateWoodButton(savePanel.transform, "Confirm Save Button",
            new Vector2(0.12f, 0.14f), new Vector2(0.48f, 0.27f));
        cancelSaveButton = CreateWoodButton(savePanel.transform, "Cancel Save Button",
            new Vector2(0.52f, 0.14f), new Vector2(0.88f, 0.27f));
        confirmSaveButton.onClick.AddListener(ConfirmManualSave);
        cancelSaveButton.onClick.AddListener(ShowPausePanel);

        exitWarningPanel = new GameObject("Unsaved Exit Warning", typeof(RectTransform));
        exitWarningPanel.transform.SetParent(panel.transform, false);
        Stretch(exitWarningPanel.GetComponent<RectTransform>());
        CreateText(exitWarningPanel.transform, "Exit Warning Message", string.Empty, 25,
            FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(0.10f, 0.56f),
            new Vector2(0.90f, 0.82f), Vector2.zero, Vector2.zero);
        Button warningSaveButton = CreateWoodButton(exitWarningPanel.transform, "Warning Save Button",
            new Vector2(0.10f, 0.28f), new Vector2(0.48f, 0.43f));
        Button warningExitButton = CreateWoodButton(exitWarningPanel.transform, "Warning Exit Button",
            new Vector2(0.52f, 0.28f), new Vector2(0.90f, 0.43f));
        warningSaveButton.onClick.AddListener(ShowSavePanel);
        warningExitButton.onClick.AddListener(ForceExitToMainMenu);

        savePanel.SetActive(false);
        exitWarningPanel.SetActive(false);
        canvasObject.SetActive(false);
    }

    private void TogglePause()
    {
        if (isPaused)
            ClosePause();
        else
            OpenPause();
    }

    private void OpenPause()
    {
        if (canvasObject == null)
            EnsureInterface();
        if (canvasObject == null)
            return;

        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;
        isPaused = true;
        ShowPausePanel();
        canvasObject.SetActive(true);
    }

    private void ClosePause()
    {
        if (!isPaused)
        {
            if (canvasObject != null)
                canvasObject.SetActive(false);
            return;
        }

        isPaused = false;
        Time.timeScale = 1f;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
        if (canvasObject != null)
            canvasObject.SetActive(false);
    }

    private void ShowPausePanel()
    {
        if (menuPanel != null) menuPanel.SetActive(true);
        if (savePanel != null) savePanel.SetActive(false);
        if (exitWarningPanel != null) exitWarningPanel.SetActive(false);
        if (saveStatus != null) saveStatus.text = string.Empty;
        if (saveNameInput != null) saveNameInput.text = string.Empty;
        RefreshLocalization();
    }

    private void ShowSavePanel()
    {
        if (exitWarningPanel != null) exitWarningPanel.SetActive(false);
        menuPanel.SetActive(false);
        savePanel.SetActive(true);
        saveStatus.text = string.Empty;
        saveNameInput.text = string.Empty;
        RefreshLocalization();
        saveNameInput.ActivateInputField();
    }

    private void ConfirmManualSave()
    {
        string name = saveNameInput != null ? saveNameInput.text.Trim() : string.Empty;
        if (string.IsNullOrEmpty(name))
        {
            saveStatus.text = LocalizationManager.Get("PAUSE_SAVE_EMPTY");
            return;
        }

        if (name.Length > SaveManager.MaxSaveNameLength)
            name = name.Substring(0, SaveManager.MaxSaveNameLength);

        try
        {
            string saveId = SaveManager.CreateNewSave(name);
            saveStatus.text = string.IsNullOrEmpty(saveId)
                ? LocalizationManager.Get("PAUSE_SAVE_FAILED")
                : LocalizationManager.Get("PAUSE_SAVE_SUCCESS");
            if (!string.IsNullOrEmpty(saveId))
            {
                autosaveElapsed = 0f;
                ShowPausePanel();
            }
        }
        catch (System.Exception exception)
        {
            Debug.LogError("Manual save failed: " + exception);
            saveStatus.text = LocalizationManager.Get("PAUSE_SAVE_FAILED");
        }
    }

    private void ExitToMainMenu()
    {
        if (SaveManager.SecondsSinceLastSave > 30d)
        {
            menuPanel.SetActive(false);
            savePanel.SetActive(false);
            exitWarningPanel.SetActive(true);
            Text message = exitWarningPanel.transform.Find("Exit Warning Message").GetComponent<Text>();
            if (message != null) message.text = LocalizationManager.Get("PAUSE_UNSAVED_EXIT_MESSAGE");
            SetButtonLabel(exitWarningPanel.transform.Find("Warning Save Button").GetComponent<Button>(), "PAUSE_UNSAVED_EXIT_SAVE");
            SetButtonLabel(exitWarningPanel.transform.Find("Warning Exit Button").GetComponent<Button>(), "PAUSE_UNSAVED_EXIT_FORCE");
            return;
        }
        ForceExitToMainMenu();
    }

    private void ForceExitToMainMenu()
    {
        ClosePause();
        SceneLoader.LoadMainMenu();
    }

    private void RefreshLocalization()
    {
        if (titleText != null) titleText.text = LocalizationManager.Get("PAUSE_TITLE");
        SetButtonLabel(continueButton, "PAUSE_CONTINUE");
        SetButtonLabel(saveButton, "PAUSE_SAVE");
        SetButtonLabel(exitButton, "PAUSE_EXIT");
        SetButtonLabel(confirmSaveButton, "PAUSE_SAVE_CONFIRM");
        SetButtonLabel(cancelSaveButton, "PAUSE_SAVE_CANCEL");
        if (exitWarningPanel != null)
        {
            Text warning = exitWarningPanel.transform.Find("Exit Warning Message").GetComponent<Text>();
            if (warning != null) warning.text = LocalizationManager.Get("PAUSE_UNSAVED_EXIT_MESSAGE");
            SetButtonLabel(exitWarningPanel.transform.Find("Warning Save Button").GetComponent<Button>(), "PAUSE_UNSAVED_EXIT_SAVE");
            SetButtonLabel(exitWarningPanel.transform.Find("Warning Exit Button").GetComponent<Button>(), "PAUSE_UNSAVED_EXIT_FORCE");
        }

        if (savePanel != null)
        {
            Text heading = savePanel.transform.Find("Save Heading").GetComponent<Text>();
            if (heading != null) heading.text = LocalizationManager.Get("PAUSE_SAVE_TITLE");
            Text placeholder = savePanel.transform.Find("Save Name Field/Placeholder").GetComponent<Text>();
            if (placeholder != null) placeholder.text = LocalizationManager.Get("PAUSE_SAVE_HINT");
        }
    }

    private static void SetButtonLabel(Button button, string key)
    {
        if (button == null) return;
        Text label = button.GetComponentInChildren<Text>(true);
        if (label != null) label.text = LocalizationManager.Get(key);
    }

    private static Button CreateWoodButton(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
    {
        Image image = CreateImage(parent, name, new Color(0.48f, 0.29f, 0.14f, 1f));
        SetAnchored(image.rectTransform, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.92f, 0.86f, 0.68f, 1f);
        colors.highlightedColor = new Color(1f, 0.96f, 0.82f, 1f);
        colors.pressedColor = new Color(0.72f, 0.60f, 0.40f, 1f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;

        Image face = CreateImage(image.transform, "Wood Button Face",
            new Color(0.48f, 0.29f, 0.14f, 1f));
        face.raycastTarget = false;
        StretchWithInsets(face.rectTransform, 5);
        Text label = CreateText(face.transform, "Label", string.Empty, 27,
            FontStyle.Bold, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
            new Vector2(8, 2), new Vector2(-8, -2));
        label.color = new Color(1f, 0.94f, 0.78f, 1f);
        label.raycastTarget = false;
        return button;
    }

    private static Image CreateImage(Transform parent, string name, Color color)
    {
        GameObject item = new GameObject(name, typeof(RectTransform), typeof(Image));
        item.transform.SetParent(parent, false);
        Image image = item.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static Text CreateText(Transform parent, string name, string value, int size,
        FontStyle style, TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject item = new GameObject(name, typeof(RectTransform), typeof(Text));
        item.transform.SetParent(parent, false);
        RectTransform rect = item.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        Text text = item.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = alignment;
        text.color = new Color(0.96f, 0.92f, 0.80f, 1f);
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.resizeTextForBestFit = false;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }

    private static void SetCentered(RectTransform rect, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
    }

    private static void SetAnchored(RectTransform rect, Vector2 min, Vector2 max,
        Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void StretchWithInsets(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }
}
