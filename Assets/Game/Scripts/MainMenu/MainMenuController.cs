using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Главное меню создаёт интерфейс программно, поэтому визуальную тему можно менять
/// независимо от систем сохранения, настроек и игрового мира.
/// </summary>
public sealed class MainMenuController : MonoBehaviour
{
    private Font font;
    private Transform content;
    private Transform canvasRoot;
    private GameObject mainPanel;
    private GameObject settingsPanel;
    private GameObject savesPanel;
    private GameObject confirmPanel;
    private Text titleText;
    private Text statusText;
    private Action pendingAction;
    private bool returnToSaveList;
    private Text confirmText;
    private GameObject settingsGeneralContent;
    private GameObject settingsVideoContent;
    private GameObject settingsAudioContent;
    private Text settingsSectionTitle;
    private Text languageValueText;
    private GameObject languageDropdownPanel;
    private string activeSettingsSection = "general";
    private Dropdown videoResolutionDropdown;
    private Dropdown videoDisplayModeDropdown;
    private Slider videoBrightnessSlider;
    private Toggle videoVsyncToggle;
    private Dropdown videoQualityDropdown;
    private readonly List<Resolution> availableResolutions = new List<Resolution>();
    private bool videoPreviewApplied;
    private Text videoPreviewStatus;
    private GameObject unsavedVideoDialog;
    private int draftResolutionIndex;
    private int draftDisplayMode;
    private float draftBrightness;
    private bool draftVsync;
    private int draftQuality;
    private InputField autosaveIntervalInput;
    private InputField autosaveCountInput;

    private void EnsureAutosaveSettingsControls()
    {
        if (settingsGeneralContent == null) return;
        Transform root = settingsGeneralContent.transform;
        if (root.Find("Autosave Interval Row") != null) return;
        CreateAutosaveSettingRow(root, "Autosave Interval Row", "AUTOSAVE_INTERVAL", -365,
            GameSettings.AutosaveIntervalMinutes, value => GameSettings.AutosaveIntervalMinutes = value, out autosaveIntervalInput);
        CreateAutosaveSettingRow(root, "Autosave Count Row", "AUTOSAVE_COUNT", -455,
            GameSettings.AutosaveCount, value => GameSettings.AutosaveCount = value, out autosaveCountInput);
    }

    private void CreateAutosaveSettingRow(Transform parent, string objectName, string labelKey, float top,
        int initialValue, Action<int> apply, out InputField field)
    {
        GameObject row = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        row.transform.SetParent(parent, false);
        Image background = row.GetComponent<Image>();
        background.color = new Color(0.12f, 0.17f, 0.13f, 1f);
        RectTransform rect = row.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(1, 1);
        rect.pivot = new Vector2(0.5f, 1); rect.anchoredPosition = new Vector2(0, top);
        rect.sizeDelta = new Vector2(-18, 76);

        GameObject labelObject = new GameObject(labelKey, typeof(RectTransform), typeof(Text));
        labelObject.transform.SetParent(row.transform, false);
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = new Vector2(0.62f, 1);
        labelRect.offsetMin = new Vector2(16, 4); labelRect.offsetMax = Vector2.zero;
        Text label = labelObject.GetComponent<Text>();
        label.font = font; label.fontSize = 21; label.color = new Color(0.94f, 0.92f, 0.82f, 1f);
        label.alignment = TextAnchor.MiddleLeft; label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate; label.text = LocalizationManager.Get(labelKey);
        label.raycastTarget = false;

        GameObject inputObject = new GameObject("Value", typeof(RectTransform), typeof(Image), typeof(InputField));
        inputObject.transform.SetParent(row.transform, false);
        RectTransform inputRect = inputObject.GetComponent<RectTransform>();
        inputRect.anchorMin = new Vector2(0.68f, 0.5f); inputRect.anchorMax = new Vector2(1, 0.5f);
        inputRect.offsetMin = new Vector2(0, -25); inputRect.offsetMax = new Vector2(-14, 25);
        Image inputBackground = inputObject.GetComponent<Image>();
        inputBackground.color = new Color(0.91f, 0.86f, 0.70f, 1f);
        field = inputObject.GetComponent<InputField>();
        field.contentType = InputField.ContentType.IntegerNumber;
        field.characterLimit = 4; field.lineType = InputField.LineType.SingleLine;
        field.targetGraphic = inputBackground;
        GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(inputObject.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(8, 2); textRect.offsetMax = new Vector2(-8, -2);
        Text valueText = textObject.GetComponent<Text>();
        valueText.font = font; valueText.fontSize = 22; valueText.color = new Color(0.16f, 0.16f, 0.12f, 1f);
        valueText.alignment = TextAnchor.MiddleCenter; valueText.raycastTarget = false;
        field.textComponent = valueText;
        InputField targetField = field;
        targetField.SetTextWithoutNotify(initialValue.ToString());
        targetField.onEndEdit.AddListener(raw =>
        {
            if (int.TryParse(raw, out int parsed)) apply(Mathf.Clamp(parsed, 1, objectName.Contains("Count") ? 20 : 1440));
            targetField.SetTextWithoutNotify((objectName.Contains("Count") ? GameSettings.AutosaveCount : GameSettings.AutosaveIntervalMinutes).ToString());
        });
    }




    private static readonly Vector2Int[] SupportedResolutionSizes =
    {
        new Vector2Int(1024, 768),
        new Vector2Int(1280, 720),
        new Vector2Int(1280, 1024),
        new Vector2Int(1366, 768),
        new Vector2Int(1600, 900),
        new Vector2Int(1920, 1080)
    };

    private void AddSupportedResolutions()
    {
        availableResolutions.Clear();
        foreach (Vector2Int size in SupportedResolutionSizes)
        {
            Resolution resolution = new Resolution();
            resolution.width = size.x;
            resolution.height = size.y;
            availableResolutions.Add(resolution);
        }
    }

    private Canvas FindResolutionCanvas()
    {
        Transform container = transform.Find("Main Menu Canvas");
        if (container == null) return GetComponentInChildren<Canvas>(true);

        string exactName = "Layout_" + Screen.width + "x" + Screen.height;
        Transform exact = container.Find(exactName);
        if (exact == null) exact = container.Find("Layout_1920x1080");
        if (exact == null && container.childCount > 0) exact = container.GetChild(0);
        return exact != null ? exact.GetComponent<Canvas>() : null;
    }

    private void Start()
    {
        EnsureEventSystem();
        GameSettings.Apply();
        ActivateResolutionCanvas();
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;
        LocalizationManager.LoadLanguage(GameSettings.Language);
        LocalizationManager.LanguageChanged += RefreshLocalization;
        if (HasSceneAuthoredInterface())
            BindSceneAuthoredInterface();
        else
            BuildInterface();
        ShowMain();
    }


    private int lastScreenWidth;
    private int lastScreenHeight;

    private void Update()
    {
        if (Screen.width == lastScreenWidth && Screen.height == lastScreenHeight) return;
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;

        if (!HasSceneAuthoredInterface()) return;
        Transform previousCanvas = canvasRoot;
        string[] panelNames = { "Main Panel", "Settings Panel", "Saves Panel", "Confirm Panel", "Unsaved Video Settings Dialog" };
        bool[] panelStates = new bool[panelNames.Length];
        for (int i = 0; i < panelNames.Length; i++)
        {
            Transform panel = previousCanvas != null ? previousCanvas.Find(panelNames[i]) : null;
            panelStates[i] = panel != null && panel.gameObject.activeSelf;
        }

        ActivateResolutionCanvas();
        Canvas selected = FindResolutionCanvas();
        if (selected == null || (previousCanvas == selected.transform)) return;

        for (int i = 0; i < panelNames.Length; i++)
        {
            Transform panel = selected.transform.Find(panelNames[i]);
            if (panel != null) panel.gameObject.SetActive(panelStates[i]);
        }

        BindSceneAuthoredInterface();
        RefreshLocalization();
    }

    private void ActivateResolutionCanvas()
    {
        Transform container = transform.Find("Main Menu Canvas");
        if (container == null) return;
        Canvas selected = FindResolutionCanvas();
        if (selected == null) return;
        foreach (Transform child in container)
            child.gameObject.SetActive(child == selected.transform);
        selected.gameObject.SetActive(true);
    }

    private void OnDestroy()
    {
        LocalizationManager.LanguageChanged -= RefreshLocalization;
    }

    public void BuildSceneUiForEditor()
    {
        EnsureEventSystem();
        LocalizationManager.LoadLanguage(GameSettings.Language);
        if (!HasSceneAuthoredInterface())
            BuildInterface();
        EnsureSaveEntryTemplateForEditor();
    }

    public void EnsureSaveEntryTemplateForEditor()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Canvas canvas = FindResolutionCanvas();
        if (canvas == null) return;
        canvasRoot = canvas.transform;
        Transform scrollView = canvasRoot.Find("Saves Panel/Content/Save List Scroll View");
        if (scrollView == null) return;
        Transform existingTemplate = scrollView.Find("Save Entry Template");
        if (existingTemplate != null)
        {
            ConfigureSaveEntryTemplate(existingTemplate.gameObject);
            return;
        }

        GameObject template = new GameObject("Save Entry Template",
            typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        template.transform.SetParent(scrollView, false);
        template.GetComponent<Image>().color = new Color(0.10f, 0.14f, 0.11f, 1f);
        LayoutElement rowElement = template.GetComponent<LayoutElement>();
        rowElement.preferredHeight = 58;
        rowElement.flexibleHeight = 0;
        HorizontalLayoutGroup rowLayout = template.GetComponent<HorizontalLayoutGroup>();
        rowLayout.padding = new RectOffset(10, 10, 5, 5);
        rowLayout.spacing = 8;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;

        GameObject details = new GameObject("Save Details", typeof(RectTransform),
            typeof(VerticalLayoutGroup), typeof(LayoutElement));
        details.transform.SetParent(template.transform, false);
        LayoutElement detailsElement = details.GetComponent<LayoutElement>();
        detailsElement.flexibleWidth = 1;
        detailsElement.minWidth = 80;
        VerticalLayoutGroup detailsLayout = details.GetComponent<VerticalLayoutGroup>();
        detailsLayout.spacing = 2;
        detailsLayout.childControlWidth = true;
        detailsLayout.childControlHeight = true;
        detailsLayout.childForceExpandWidth = true;
        detailsLayout.childForceExpandHeight = false;

        Text name = AddText(details.transform, string.Empty, 16, TextAnchor.MiddleLeft, 26);
        name.gameObject.name = "Save Name";
        name.text = "Название сохранения";
        name.fontStyle = FontStyle.Bold;
        Text date = AddText(details.transform, string.Empty, 12, TextAnchor.MiddleLeft, 18);
        date.gameObject.name = "Save Date";
        date.text = "Дата и время сохранения";
        date.color = new Color(0.78f, 0.82f, 0.78f, 1f);

        Button load = AddButton(template.transform, "SAVE_LOAD", null, 42);
        LayoutElement loadElement = load.GetComponent<LayoutElement>();
        loadElement.preferredWidth = 104;
        loadElement.flexibleWidth = 0;
        Button delete = AddButton(template.transform, "SAVE_DELETE", null, 42);
        LayoutElement deleteElement = delete.GetComponent<LayoutElement>();
        deleteElement.preferredWidth = 104;
        deleteElement.flexibleWidth = 0;

        ConfigureSaveEntryTemplate(template);
        template.SetActive(false);
    }

    private void ConfigureSaveEntryTemplate(GameObject template)
    {
        // Keep the hidden source template normalized; layout groups control its children.
        RectTransform templateRect = template.GetComponent<RectTransform>();
        if (templateRect != null)
        {
            templateRect.localScale = Vector3.one;
            templateRect.anchorMin = new Vector2(0f, 1f);
            templateRect.anchorMax = new Vector2(1f, 1f);
            templateRect.pivot = new Vector2(0.5f, 1f);
            templateRect.anchoredPosition = Vector2.zero;
            templateRect.sizeDelta = new Vector2(0f, 80f);
        }

        foreach (Transform child in template.GetComponentsInChildren<Transform>(true))
            child.localScale = Vector3.one;

        // One horizontal save card: details on the left, actions on the right.
        Image background = template.GetComponent<Image>();
        if (background != null)
        {
            background.color = new Color(0.10f, 0.14f, 0.11f, 1f);
            background.raycastTarget = true;
        }

        LayoutElement rowElement = template.GetComponent<LayoutElement>();
        if (rowElement != null)
        {
            rowElement.minHeight = 80;
            rowElement.preferredHeight = 80;
            rowElement.flexibleHeight = 0;
        }

        HorizontalLayoutGroup rowLayout = template.GetComponent<HorizontalLayoutGroup>();
        if (rowLayout != null)
        {
            rowLayout.padding = new RectOffset(12, 12, 6, 6);
            rowLayout.spacing = 10;
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;
        }

        Transform details = template.transform.Find("Save Details");
        if (details != null)
        {
            LayoutElement detailsElement = details.GetComponent<LayoutElement>();
            if (detailsElement != null)
            {
                detailsElement.minWidth = 100;
                detailsElement.preferredWidth = 0;
                detailsElement.flexibleWidth = 1;
                detailsElement.flexibleHeight = 0;
            }

            VerticalLayoutGroup detailsLayout = details.GetComponent<VerticalLayoutGroup>();
            if (detailsLayout != null)
            {
                detailsLayout.padding = new RectOffset(0, 0, 0, 0);
                detailsLayout.spacing = 2;
                detailsLayout.childAlignment = TextAnchor.MiddleLeft;
                detailsLayout.childControlWidth = true;
                detailsLayout.childControlHeight = true;
                detailsLayout.childForceExpandWidth = true;
                detailsLayout.childForceExpandHeight = false;
            }
        }

        ConfigureSaveEntryText(template.transform.Find("Save Details/Save Name"), 16, FontStyle.Bold,
            new Color(0.94f, 0.96f, 0.92f, 1f), 26);
        ConfigureSaveEntryText(template.transform.Find("Save Details/Save Date"), 12, FontStyle.Normal,
            new Color(0.70f, 0.76f, 0.69f, 1f), 18);
        ConfigureSaveEntryButton(template.transform.Find("SAVE_LOAD"), 132,
            new Color(0.24f, 0.42f, 0.27f, 1f));
        ConfigureSaveEntryButton(template.transform.Find("SAVE_DELETE"), 112,
            new Color(0.43f, 0.24f, 0.22f, 1f));

        template.SetActive(false);
    }

    private static void ConfigureSaveEntryText(Transform textTransform, int fontSize,
        FontStyle fontStyle, Color color, float preferredHeight)
    {
        if (textTransform == null) return;
        Text text = textTransform.GetComponent<Text>();
        if (text == null) return;

        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.alignment = TextAnchor.MiddleLeft;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.resizeTextForBestFit = false;
        text.color = color;
        text.raycastTarget = false;

        LayoutElement element = textTransform.GetComponent<LayoutElement>();
        if (element != null)
        {
            element.minHeight = preferredHeight;
            element.preferredHeight = preferredHeight;
            element.flexibleHeight = 0;
        }
    }

    private static void ConfigureSaveEntryButton(Transform buttonTransform, float width, Color color)
    {
        if (buttonTransform == null) return;
        LayoutElement element = buttonTransform.GetComponent<LayoutElement>();
        if (element != null)
        {
            element.minWidth = width;
            element.preferredWidth = width;
            element.flexibleWidth = 0;
            element.minHeight = 44;
            element.preferredHeight = 44;
            element.flexibleHeight = 0;
        }

        Image image = buttonTransform.GetComponent<Image>();
        if (image != null) image.color = color;

        Button button = buttonTransform.GetComponent<Button>();
        if (button != null && image != null) button.targetGraphic = image;

        Text label = buttonTransform.GetComponentInChildren<Text>(true);
        if (label != null)
        {
            RectTransform labelRect = label.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(5, 0);
            labelRect.offsetMax = new Vector2(-5, 0);
            label.fontSize = 14;
            label.fontStyle = FontStyle.Bold;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = false;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.raycastTarget = false;
        }
    }

    private bool HasSceneAuthoredInterface()
    {
        Transform canvas = transform.Find("Main Menu Canvas");
        Canvas selected = FindResolutionCanvas();
        return canvas != null && selected != null && selected.transform.Find("Main Panel") != null;
    }

    private Transform FindUi(string path)
    {
        return canvasRoot != null ? canvasRoot.Find(path) : null;
    }

    private Button FindButton(string path)
    {
        Transform item = FindUi(path);
        return item != null ? item.GetComponent<Button>() : null;
    }

    private void BindButton(string path, Action action)
    {
        Button button = FindButton(path);
        if (button == null) return;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => action?.Invoke());
    }

    private void BindSceneAuthoredInterface()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Canvas canvas = FindResolutionCanvas();
        canvasRoot = canvas.transform;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = 1f;
        if (canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();

        mainPanel = FindUi("Main Panel").gameObject;
        settingsPanel = FindUi("Settings Panel").gameObject;
        savesPanel = FindUi("Saves Panel").gameObject;
        confirmPanel = FindUi("Confirm Panel").gameObject;
        unsavedVideoDialog = FindUi("Unsaved Video Settings Dialog").gameObject;
        titleText = FindUi("Main Panel/Content/GAME_TITLE").GetComponent<Text>();
        Transform mainContent = FindUi("Main Panel/Content");
        statusText = mainContent.GetChild(mainContent.childCount - 1).GetComponent<Text>();
        settingsGeneralContent = FindUi("Settings Panel/Settings Right Content/Settings General Content").gameObject;
        settingsVideoContent = FindUi("Settings Panel/Settings Right Content/Video Settings Content").gameObject;
        settingsAudioContent = FindUi("Settings Panel/Settings Right Content/Audio Settings Content").gameObject;
        settingsSectionTitle = FindUi("Settings Panel/Settings Right Content/SETTINGS_GENERAL").GetComponent<Text>();
        languageDropdownPanel = FindUi("Settings Panel/Settings Right Content/Settings General Content/Language Dropdown Options").gameObject;
        languageValueText = FindUi("Settings Panel/Settings Right Content/Settings General Content/Language Row/Language Dropdown/LANGUAGE_RU").GetComponent<Text>();
        EnsureAutosaveSettingsControls();
        confirmText = FindUi("Confirm Panel/Content/CONFIRM_NEW_GAME").GetComponent<Text>();
        savesContent = FindUi("Saves Panel/Content");
        savesListContent = FindUi("Saves Panel/Content/Save List Scroll View/Viewport/Save List Content");
        EnsureSaveEntryTemplateForEditor();

        BindButton("Main Panel/Content/MENU_NEW_GAME", StartNewGame);
        BindButton("Main Panel/Content/MENU_LOAD", ShowSaves);
        BindButton("Main Panel/Content/MENU_SETTINGS", ShowSettings);
        BindButton("Main Panel/Content/MENU_EXIT", ExitGame);
        BindButton("Settings Panel/Settings Sidebar/Content/SETTINGS_GENERAL", () => ShowSettingsSection("general"));
        BindButton("Settings Panel/Settings Sidebar/Content/SETTINGS_VIDEO", () => ShowSettingsSection("video"));
        BindButton("Settings Panel/Settings Sidebar/Content/SETTINGS_AUDIO", () => ShowSettingsSection("audio"));
        BindButton("Settings Panel/Settings Sidebar/Content/MENU_BACK", ShowSettingsBackConfirmation);
        BindButton("Settings Panel/Settings Right Content/Settings General Content/Language Row/Language Dropdown", ToggleLanguageDropdown);
        BindButton("Settings Panel/Settings Right Content/Settings General Content/Language Dropdown Options/Content/LANGUAGE_RU", () => SelectLanguage("ru"));
        BindButton("Settings Panel/Settings Right Content/Settings General Content/Language Dropdown Options/Content/LANGUAGE_UK", () => SelectLanguage("uk"));
        BindButton("Settings Panel/Settings Right Content/Settings General Content/Language Dropdown Options/Content/LANGUAGE_EN", () => SelectLanguage("en"));
        BindButton("Saves Panel/Content/MENU_BACK", ShowMain);
        BindButton("Confirm Panel/Content/COMMON_CONFIRM", ExecutePendingAction);
        BindButton("Confirm Panel/Content/MENU_BACK", CancelConfirmation);
        BindButton("Unsaved Video Settings Dialog/Content/VIDEO_DISCARD", DiscardVideoChangesAndLeave);
        BindButton("Unsaved Video Settings Dialog/Content/VIDEO_KEEP_EDITING", KeepEditingVideoSettings);
        BindButton("Settings Panel/Settings Right Content/Video Settings Content/Video Apply", ApplyVideoPreview);
        BindButton("Settings Panel/Settings Right Content/Video Settings Content/Video Confirm", ConfirmVideoPreview);

        videoResolutionDropdown = FindUi("Settings Panel/Settings Right Content/Video Settings Content/Setting Dropdown 0").GetComponent<Dropdown>();
        videoDisplayModeDropdown = FindUi("Settings Panel/Settings Right Content/Video Settings Content/Setting Dropdown 1").GetComponent<Dropdown>();
        videoBrightnessSlider = FindUi("Settings Panel/Settings Right Content/Video Settings Content/Setting Slider 2").GetComponent<Slider>();
        videoVsyncToggle = FindUi("Settings Panel/Settings Right Content/Video Settings Content/Setting Toggle 3").GetComponent<Toggle>();
        videoQualityDropdown = FindUi("Settings Panel/Settings Right Content/Video Settings Content/Setting Dropdown 4").GetComponent<Dropdown>();
        Transform videoRoot = settingsVideoContent.transform;
        foreach (Transform child in videoRoot)
        {
            if (child.name == string.Empty)
            {
                videoPreviewStatus = child.GetComponent<Text>();
                if (videoPreviewStatus != null) break;
            }
        }
        availableResolutions.Clear();
        AddSupportedResolutions();
        List<string> resolutionOptions = new List<string>();
        int currentResolution = 0;
        for (int i = 0; i < availableResolutions.Count; i++)
        {
            Resolution resolution = availableResolutions[i];
            resolutionOptions.Add(resolution.width + " x " + resolution.height);
            if (resolution.width == Screen.width && resolution.height == Screen.height) currentResolution = i;
        }
        videoResolutionDropdown.ClearOptions();
        videoResolutionDropdown.AddOptions(resolutionOptions);
        draftResolutionIndex = currentResolution;
        videoResolutionDropdown.SetValueWithoutNotify(currentResolution);
        videoResolutionDropdown.onValueChanged.RemoveAllListeners();
        videoResolutionDropdown.onValueChanged.AddListener(index => draftResolutionIndex = Mathf.Clamp(index, 0, availableResolutions.Count - 1));

        videoDisplayModeDropdown.ClearOptions();
        videoDisplayModeDropdown.AddOptions(new List<string> { LocalizationManager.Get("VIDEO_FULLSCREEN"), LocalizationManager.Get("VIDEO_WINDOWED"), LocalizationManager.Get("VIDEO_BORDERLESS") });
        draftDisplayMode = Mathf.Clamp(PlayerPrefs.GetInt("settings.displayMode", Screen.fullScreen ? 0 : 1), 0, 2);
        videoDisplayModeDropdown.SetValueWithoutNotify(draftDisplayMode);
        videoDisplayModeDropdown.onValueChanged.RemoveAllListeners();
        videoDisplayModeDropdown.onValueChanged.AddListener(mode => draftDisplayMode = mode);

        draftBrightness = PlayerPrefs.GetFloat("settings.brightness", 1f);
        videoBrightnessSlider.SetValueWithoutNotify(draftBrightness);
        videoBrightnessSlider.onValueChanged.RemoveAllListeners();
        videoBrightnessSlider.onValueChanged.AddListener(value => draftBrightness = value);
        draftVsync = PlayerPrefs.GetInt("settings.vsync", QualitySettings.vSyncCount > 0 ? 1 : 0) == 1;
        videoVsyncToggle.SetIsOnWithoutNotify(draftVsync);
        videoVsyncToggle.onValueChanged.RemoveAllListeners();
        videoVsyncToggle.onValueChanged.AddListener(value => draftVsync = value);
        videoQualityDropdown.ClearOptions();
        videoQualityDropdown.AddOptions(new List<string>(QualitySettings.names));
        draftQuality = Mathf.Clamp(PlayerPrefs.GetInt("settings.quality", QualitySettings.GetQualityLevel()), 0, Mathf.Max(0, QualitySettings.names.Length - 1));
        videoQualityDropdown.SetValueWithoutNotify(draftQuality);
        videoQualityDropdown.onValueChanged.RemoveAllListeners();
        videoQualityDropdown.onValueChanged.AddListener(value => draftQuality = value);

        BindAudioControl("Setting Slider 0", "settings.musicVolume", PlayerPrefs.GetFloat("settings.musicVolume", 1f), value => { PlayerPrefs.SetFloat("settings.musicVolume", value); PlayerPrefs.Save(); AudioCategorySettings.MusicVolume = value; AudioCategorySettings.ApplyAll(); });
        BindAudioToggle("Setting Toggle 1", "settings.musicEnabled", PlayerPrefs.GetInt("settings.musicEnabled", 1) == 1, value => { PlayerPrefs.SetInt("settings.musicEnabled", value ? 1 : 0); PlayerPrefs.Save(); AudioCategorySettings.MusicEnabled = value; AudioCategorySettings.ApplyAll(); });
        BindAudioControl("Setting Slider 2", "settings.effectsVolume", PlayerPrefs.GetFloat("settings.effectsVolume", 1f), value => { PlayerPrefs.SetFloat("settings.effectsVolume", value); PlayerPrefs.Save(); AudioCategorySettings.EffectsVolume = value; AudioCategorySettings.ApplyAll(); });
        BindAudioToggle("Setting Toggle 3", "settings.effectsEnabled", PlayerPrefs.GetInt("settings.effectsEnabled", 1) == 1, value => { PlayerPrefs.SetInt("settings.effectsEnabled", value ? 1 : 0); PlayerPrefs.Save(); AudioCategorySettings.EffectsEnabled = value; AudioCategorySettings.ApplyAll(); });
        Slider master = FindUi("Settings Panel/Settings Right Content/Audio Settings Content/Setting Slider 4").GetComponent<Slider>();
        master.SetValueWithoutNotify(GameSettings.MasterVolume);
        master.onValueChanged.RemoveAllListeners();
        master.onValueChanged.AddListener(value => GameSettings.MasterVolume = value);
        ShowSettingsSection("general");
    }

    private void BindAudioControl(string controlName, string preference, float value, Action<float> changed)
    {
        Slider slider = FindUi("Settings Panel/Settings Right Content/Audio Settings Content/" + controlName).GetComponent<Slider>();
        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.RemoveAllListeners();
        slider.onValueChanged.AddListener(value => changed(value));
    }

    private void BindAudioToggle(string controlName, string preference, bool value, Action<bool> changed)
    {
        Toggle toggle = FindUi("Settings Panel/Settings Right Content/Audio Settings Content/" + controlName).GetComponent<Toggle>();
        toggle.SetIsOnWithoutNotify(value);
        toggle.onValueChanged.RemoveAllListeners();
        toggle.onValueChanged.AddListener(value => changed(value));
        Text state = toggle.GetComponentInChildren<Text>(true);
        if (state != null)
        {
            state.gameObject.name = value ? "COMMON_ON" : "COMMON_OFF";
            state.text = LocalizationManager.Get(state.gameObject.name);
            toggle.onValueChanged.AddListener(on => { state.gameObject.name = on ? "COMMON_ON" : "COMMON_OFF"; state.text = LocalizationManager.Get(state.gameObject.name); });
        }
    }

    private void BuildInterface()
    {
        // The menu uses a Screen Space Overlay canvas, but the Game view still needs an active camera.
        // This camera only clears the display; it does not render or affect the gameplay scene.
        GameObject cameraObject = new GameObject("Main Menu Camera");
        Camera menuCamera = cameraObject.AddComponent<Camera>();
        menuCamera.clearFlags = CameraClearFlags.SolidColor;
        menuCamera.backgroundColor = new Color(0.10f, 0.16f, 0.12f, 1f);
        menuCamera.cullingMask = 0;
        menuCamera.depth = -100;
        menuCamera.orthographic = true;

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        // Prefer the Canvas authored into MainMenu.unity so it is visible and configurable in the Hierarchy.
        // Keep a runtime fallback for older scenes that do not contain the Canvas yet.
        Canvas canvas = GetComponentInChildren<Canvas>(true);
        if (canvas == null)
        {
            GameObject canvasObject = new GameObject("Main Menu Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.GetComponent<Canvas>();
        }
        canvasRoot = canvas.transform;
        canvas.gameObject.SetActive(true);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        if (canvas.GetComponent<GraphicRaycaster>() == null)
            canvas.gameObject.AddComponent<GraphicRaycaster>();
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = 1f;

        GameObject background = CreatePanel(canvas.transform, "Background", new Color(0.10f, 0.16f, 0.12f, 1f));
        Stretch(background.GetComponent<RectTransform>());

        mainPanel = CreatePanel(canvas.transform, "Main Panel", new Color(0.07f, 0.10f, 0.08f, 0.92f));
        SetCentered(mainPanel.GetComponent<RectTransform>(), new Vector2(440, 500));
        content = CreateVerticalContent(mainPanel.transform);

        titleText = AddText(content, "GAME_TITLE", 34, TextAnchor.MiddleCenter, 78);
        AddButton(content, "MENU_NEW_GAME", StartNewGame, 48);
        AddButton(content, "MENU_LOAD", ShowSaves, 48);
        AddButton(content, "MENU_SETTINGS", ShowSettings, 48);
        AddButton(content, "MENU_EXIT", ExitGame, 48);
        statusText = AddText(content, string.Empty, 16, TextAnchor.MiddleCenter, 32);

        // Settings use a fixed frame with a permanent left navigation and a separate right content area.
        settingsPanel = CreatePanel(canvas.transform, "Settings Panel", new Color(0.07f, 0.10f, 0.08f, 0.97f));
        SetCentered(settingsPanel.GetComponent<RectTransform>(), new Vector2(1000, 650));

        GameObject settingsSidebar = CreatePanel(settingsPanel.transform, "Settings Sidebar", new Color(0.045f, 0.07f, 0.055f, 1f));
        SetRect(settingsSidebar.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0), new Vector2(260, 0));

        GameObject settingsRight = new GameObject("Settings Right Content", typeof(RectTransform));
        settingsRight.transform.SetParent(settingsPanel.transform, false);
        SetRect(settingsRight.GetComponent<RectTransform>(), new Vector2(0, 0), Vector2.one, new Vector2(285, 25), new Vector2(-25, -25));

        Transform sidebarContent = CreateVerticalContent(settingsSidebar.transform);
        AddText(sidebarContent, "MENU_SETTINGS", 30, TextAnchor.MiddleCenter, 72);
        AddButton(sidebarContent, "SETTINGS_GENERAL", () => ShowSettingsSection("general"), 58);
        AddButton(sidebarContent, "SETTINGS_VIDEO", () => ShowSettingsSection("video"), 58);
        AddButton(sidebarContent, "SETTINGS_AUDIO", () => ShowSettingsSection("audio"), 58);
        AddButton(sidebarContent, "MENU_BACK", ShowSettingsBackConfirmation, 58);

        settingsSectionTitle = AddText(settingsRight.transform, "SETTINGS_GENERAL", 34, TextAnchor.MiddleLeft, 70);
        SetRect(settingsSectionTitle.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -70), Vector2.zero);
        settingsGeneralContent = new GameObject("Settings General Content", typeof(RectTransform));
        settingsGeneralContent.transform.SetParent(settingsRight.transform, false);
        SetRect(settingsGeneralContent.GetComponent<RectTransform>(), new Vector2(0, 0), Vector2.one, Vector2.zero, new Vector2(0, -100));

        Transform generalContent = settingsGeneralContent.transform;
        GameObject languageRow = CreatePanel(generalContent, "Language Row", new Color(0.12f, 0.17f, 0.13f, 1f));
        SetRect(languageRow.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -180), new Vector2(0, -100));
        Text languageLabel = AddText(languageRow.transform, "SETTINGS_LANGUAGE", 24, TextAnchor.MiddleLeft, 50);
        SetRect(languageLabel.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0.48f, 1), new Vector2(18, 0), Vector2.zero);
        Button languageButton = CreateButton(languageRow.transform, "Language Dropdown", ToggleLanguageDropdown, 52);
        SetRect(languageButton.GetComponent<RectTransform>(), new Vector2(0.52f, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -26), new Vector2(-18, 26));
        languageValueText = AddText(languageButton.transform, "LANGUAGE_RU", 22, TextAnchor.MiddleCenter, 52);
        Stretch(languageValueText.GetComponent<RectTransform>());

        languageDropdownPanel = CreatePanel(generalContent, "Language Dropdown Options", new Color(0.10f, 0.15f, 0.11f, 0f));
        Image languageDropdownBackground = languageDropdownPanel.GetComponent<Image>();
        languageDropdownBackground.raycastTarget = false;
        SetRect(languageDropdownPanel.GetComponent<RectTransform>(), new Vector2(0.52f, 1), new Vector2(1, 1), new Vector2(0, -318), new Vector2(-18, -190));
        Transform languageOptions = CreateVerticalContent(languageDropdownPanel.transform);
        VerticalLayoutGroup languageLayout = languageOptions.GetComponent<VerticalLayoutGroup>();
        languageLayout.spacing = 5;
        languageLayout.childAlignment = TextAnchor.UpperCenter;
        AddLanguageOption(languageOptions, "LANGUAGE_RU", "ru");
        AddLanguageOption(languageOptions, "LANGUAGE_UK", "uk");
        AddLanguageOption(languageOptions, "LANGUAGE_EN", "en");
        languageDropdownPanel.SetActive(false);
        EnsureAutosaveSettingsControls();

        settingsVideoContent = CreateSettingsSection(settingsRight.transform, "Video Settings Content");
        BuildVideoSettings(settingsVideoContent.transform);
        settingsAudioContent = CreateSettingsSection(settingsRight.transform, "Audio Settings Content");
        BuildAudioSettings(settingsAudioContent.transform);
        ShowSettingsSection("general");

        savesPanel = CreatePanel(canvas.transform, "Saves Panel", new Color(0.07f, 0.10f, 0.08f, 0.96f));
        SetCentered(savesPanel.GetComponent<RectTransform>(), new Vector2(700, 620));
        savesContent = CreateVerticalContent(savesPanel.transform);
        VerticalLayoutGroup savesLayout = savesContent.GetComponent<VerticalLayoutGroup>();
        savesLayout.spacing = 8;
        AddText(savesContent, "MENU_LOAD", 26, TextAnchor.MiddleCenter, 42);
        CreateSaveListScrollView(savesContent);
        AddButton(savesContent, "MENU_BACK", ShowMain, 36);

        confirmPanel = CreatePanel(canvas.transform, "Confirm Panel", new Color(0.07f, 0.10f, 0.08f, 0.98f));
        SetCentered(confirmPanel.GetComponent<RectTransform>(), new Vector2(460, 230));
        Transform confirmContent = CreateVerticalContent(confirmPanel.transform);
        VerticalLayoutGroup confirmLayout = confirmContent.GetComponent<VerticalLayoutGroup>();
        confirmLayout.spacing = 8;
        confirmText = AddText(confirmContent, "CONFIRM_NEW_GAME", 19, TextAnchor.MiddleCenter, 58);
        AddButton(confirmContent, "COMMON_CONFIRM", ExecutePendingAction, 38);
        AddButton(confirmContent, "MENU_BACK", CancelConfirmation, 38);

        unsavedVideoDialog = CreatePanel(canvas.transform, "Unsaved Video Settings Dialog", new Color(0.07f, 0.10f, 0.08f, 0.99f));
        SetCentered(unsavedVideoDialog.GetComponent<RectTransform>(), new Vector2(540, 250));
        Transform unsavedContent = CreateVerticalContent(unsavedVideoDialog.transform);
        AddText(unsavedContent, "VIDEO_UNSAVED_MESSAGE", 21, TextAnchor.MiddleCenter, 76);
        AddButton(unsavedContent, "VIDEO_DISCARD", DiscardVideoChangesAndLeave, 44);
        AddButton(unsavedContent, "VIDEO_KEEP_EDITING", KeepEditingVideoSettings, 44);
        unsavedVideoDialog.SetActive(false);
        mainPanel.SetActive(true);
        settingsPanel.SetActive(false);
        savesPanel.SetActive(false);
        confirmPanel.SetActive(false);
    }


    private Button CreateButton(Transform parent, string objectName, Action action, float height)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = new Color(0.24f, 0.34f, 0.25f, 1f);
        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => action?.Invoke());
        go.GetComponent<LayoutElement>().preferredHeight = height;
        return button;
    }

    private GameObject CreateSettingsSection(Transform parent, string objectName)
    {
        GameObject section = new GameObject(objectName, typeof(RectTransform));
        section.transform.SetParent(parent, false);
        SetRect(section.GetComponent<RectTransform>(), new Vector2(0, 0), Vector2.one, Vector2.zero, new Vector2(0, -20));
        section.SetActive(false);
        return section;
    }

    private void BuildVideoSettings(Transform parent)
    {
        CreateOptionLabel(parent, "VIDEO_RESOLUTION", 0);
        videoResolutionDropdown = CreateDropdown(parent, 0, true);
        availableResolutions.Clear();
        AddSupportedResolutions();
        List<string> resolutionOptions = new List<string>();
        int currentResolution = 0;
        for (int i = 0; i < availableResolutions.Count; i++)
        {
            Resolution item = availableResolutions[i];
            resolutionOptions.Add(item.width + " x " + item.height);
            if (item.width == Screen.width && item.height == Screen.height) currentResolution = i;
        }
        videoResolutionDropdown.AddOptions(resolutionOptions);
        draftResolutionIndex = currentResolution;
        videoResolutionDropdown.SetValueWithoutNotify(currentResolution);
        videoResolutionDropdown.onValueChanged.AddListener(index => draftResolutionIndex = Mathf.Clamp(index, 0, availableResolutions.Count - 1));

        CreateOptionLabel(parent, "VIDEO_DISPLAY_MODE", 1);
        videoDisplayModeDropdown = CreateDropdown(parent, 1);
        videoDisplayModeDropdown.AddOptions(new List<string> {
            LocalizationManager.Get("VIDEO_FULLSCREEN"),
            LocalizationManager.Get("VIDEO_WINDOWED"),
            LocalizationManager.Get("VIDEO_BORDERLESS")
        });
        draftDisplayMode = PlayerPrefs.GetInt("settings.displayMode", Screen.fullScreen ? 0 : 1);
        videoDisplayModeDropdown.SetValueWithoutNotify(Mathf.Clamp(draftDisplayMode, 0, 2));
        videoDisplayModeDropdown.onValueChanged.AddListener(mode => draftDisplayMode = mode);

        CreateOptionLabel(parent, "VIDEO_BRIGHTNESS", 2);
        draftBrightness = PlayerPrefs.GetFloat("settings.brightness", 1f);
        videoBrightnessSlider = CreateSlider(parent, 2, draftBrightness);
        videoBrightnessSlider.onValueChanged.AddListener(value => draftBrightness = value);

        CreateOptionLabel(parent, "VIDEO_VSYNC", 3);
        draftVsync = PlayerPrefs.GetInt("settings.vsync", QualitySettings.vSyncCount > 0 ? 1 : 0) == 1;
        videoVsyncToggle = CreateToggle(parent, 3, draftVsync);
        videoVsyncToggle.onValueChanged.AddListener(value => draftVsync = value);

        CreateOptionLabel(parent, "VIDEO_QUALITY", 4);
        videoQualityDropdown = CreateDropdown(parent, 4);
        videoQualityDropdown.AddOptions(new List<string>(QualitySettings.names));
        draftQuality = Mathf.Clamp(PlayerPrefs.GetInt("settings.quality", QualitySettings.GetQualityLevel()), 0, Mathf.Max(0, QualitySettings.names.Length - 1));
        videoQualityDropdown.SetValueWithoutNotify(draftQuality);
        videoQualityDropdown.onValueChanged.AddListener(value => draftQuality = value);

        videoPreviewStatus = AddText(parent, string.Empty, 16, TextAnchor.MiddleCenter, 28);
        SetRect(videoPreviewStatus.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -478), new Vector2(0, -450));
        Button applyButton = CreateButton(parent, "Video Apply", ApplyVideoPreview, 44);
        SetRect(applyButton.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(0, -530), new Vector2(-6, -486));
        Text applyLabel = AddText(applyButton.transform, "VIDEO_APPLY", 17, TextAnchor.MiddleCenter, 44);
        Stretch(applyLabel.GetComponent<RectTransform>());

        Button confirmButton = CreateButton(parent, "Video Confirm", ConfirmVideoPreview, 44);
        SetRect(confirmButton.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(1, 1), new Vector2(6, -530), new Vector2(0, -486));
        Text confirmLabel = AddText(confirmButton.transform, "VIDEO_CONFIRM", 17, TextAnchor.MiddleCenter, 44);
        Stretch(confirmLabel.GetComponent<RectTransform>());
        videoPreviewApplied = false;
    }

    private void ApplyVideoPreview()
    {
        ApplyDraftVideoSettings();
        videoPreviewApplied = true;
        if (videoPreviewStatus != null)
            videoPreviewStatus.text = LocalizationManager.Get("VIDEO_PREVIEW_APPLIED");
    }

    private void ConfirmVideoPreview()
    {
        // Confirm also applies the latest draft, so the player can save without pressing Apply first.
        ApplyDraftVideoSettings();
        Resolution resolution = availableResolutions[Mathf.Clamp(draftResolutionIndex, 0, availableResolutions.Count - 1)];
        PlayerPrefs.SetInt("settings.resolutionWidth", resolution.width);
        PlayerPrefs.SetInt("settings.resolutionHeight", resolution.height);
        PlayerPrefs.SetInt("settings.displayMode", draftDisplayMode);
        PlayerPrefs.SetFloat("settings.brightness", draftBrightness);
        PlayerPrefs.SetInt("settings.vsync", draftVsync ? 1 : 0);
        PlayerPrefs.SetInt("settings.quality", draftQuality);
        PlayerPrefs.Save();
        videoPreviewApplied = false;
        if (videoPreviewStatus != null)
            videoPreviewStatus.text = LocalizationManager.Get("VIDEO_SETTINGS_SAVED");
    }

    private void ApplyDraftVideoSettings()
    {
        ApplyVideoSettings(draftResolutionIndex, draftDisplayMode, draftBrightness, draftVsync, draftQuality);
    }

    private bool HasUnsavedVideoChanges()
    {
        Resolution resolution = availableResolutions[Mathf.Clamp(draftResolutionIndex, 0, availableResolutions.Count - 1)];
        return resolution.width != PlayerPrefs.GetInt("settings.resolutionWidth", Screen.currentResolution.width)
            || resolution.height != PlayerPrefs.GetInt("settings.resolutionHeight", Screen.currentResolution.height)
            || draftDisplayMode != PlayerPrefs.GetInt("settings.displayMode", Screen.fullScreen ? 0 : 1)
            || !Mathf.Approximately(draftBrightness, PlayerPrefs.GetFloat("settings.brightness", 1f))
            || draftVsync != (PlayerPrefs.GetInt("settings.vsync", QualitySettings.vSyncCount > 0 ? 1 : 0) == 1)
            || draftQuality != PlayerPrefs.GetInt("settings.quality", QualitySettings.GetQualityLevel());
    }

    private void ShowSettingsBackConfirmation()
    {
        if (!HasUnsavedVideoChanges())
        {
            if (videoPreviewApplied) RestoreSavedVideoSettings();
            ShowMain();
            return;
        }
        SetVisible(settingsPanel, false);
        SetVisible(mainPanel, false);
        SetVisible(savesPanel, false);
        SetVisible(confirmPanel, false);
        SetVisible(unsavedVideoDialog, true);
    }

    private void DiscardVideoChangesAndLeave()
    {
        RestoreSavedVideoSettings();
        SetVisible(unsavedVideoDialog, false);
        ShowMain();
    }

    private void RestoreSavedVideoSettings()
    {
        int savedWidth = PlayerPrefs.GetInt("settings.resolutionWidth", Screen.currentResolution.width);
        int savedHeight = PlayerPrefs.GetInt("settings.resolutionHeight", Screen.currentResolution.height);
        int savedResolution = FindResolutionIndex(savedWidth, savedHeight);
        int savedMode = PlayerPrefs.GetInt("settings.displayMode", Screen.fullScreen ? 0 : 1);
        float savedBrightness = PlayerPrefs.GetFloat("settings.brightness", 1f);
        bool savedVsync = PlayerPrefs.GetInt("settings.vsync", QualitySettings.vSyncCount > 0 ? 1 : 0) == 1;
        int savedQuality = PlayerPrefs.GetInt("settings.quality", QualitySettings.GetQualityLevel());

        ApplyVideoSettings(savedResolution, savedMode, savedBrightness, savedVsync, savedQuality);
        videoPreviewApplied = false;
        LoadDraftVideoSettingsFromSavedValues(savedResolution, savedMode, savedBrightness, savedVsync, savedQuality);
    }

    private void KeepEditingVideoSettings()
    {
        SetVisible(unsavedVideoDialog, false);
        SetVisible(settingsPanel, true);
        ShowSettingsSection("video");
    }

    private void LoadDraftVideoSettingsFromSavedValues(int resolution, int mode, float brightness, bool vsync, int quality)
    {
        draftResolutionIndex = resolution;
        draftDisplayMode = Mathf.Clamp(mode, 0, 2);
        draftBrightness = brightness;
        draftVsync = vsync;
        draftQuality = Mathf.Clamp(quality, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
        videoResolutionDropdown.SetValueWithoutNotify(draftResolutionIndex);
        videoDisplayModeDropdown.SetValueWithoutNotify(draftDisplayMode);
        videoBrightnessSlider.SetValueWithoutNotify(draftBrightness);
        videoVsyncToggle.SetIsOnWithoutNotify(draftVsync);
        videoQualityDropdown.SetValueWithoutNotify(draftQuality);
    }

    private void ApplyVideoSettings(int resolutionIndex, int displayMode, float brightness, bool vsync, int quality)
    {
        Resolution resolution = availableResolutions[Mathf.Clamp(resolutionIndex, 0, availableResolutions.Count - 1)];
        FullScreenMode mode = displayMode == 1 ? FullScreenMode.Windowed :
            displayMode == 2 ? FullScreenMode.FullScreenWindow : FullScreenMode.ExclusiveFullScreen;
        Screen.fullScreenMode = mode;
        Screen.SetResolution(resolution.width, resolution.height, mode);
        QualitySettings.vSyncCount = vsync ? 1 : 0;
        if (QualitySettings.names.Length > 0)
            QualitySettings.SetQualityLevel(Mathf.Clamp(quality, 0, QualitySettings.names.Length - 1));
        ScreenBrightnessOverlay.SetBrightness(brightness);
    }

    private int FindResolutionIndex(int width, int height)
    {
        for (int i = 0; i < availableResolutions.Count; i++)
            if (availableResolutions[i].width == width && availableResolutions[i].height == height) return i;
        return Mathf.Clamp(draftResolutionIndex, 0, availableResolutions.Count - 1);
    }

    private void LoadDraftVideoSettingsFromCurrent()
    {
        int width = PlayerPrefs.GetInt("settings.resolutionWidth", Screen.width);
        int height = PlayerPrefs.GetInt("settings.resolutionHeight", Screen.height);
        int resolution = FindResolutionIndex(width, height);
        int mode = PlayerPrefs.GetInt("settings.displayMode", Screen.fullScreen ? 0 : 1);
        float brightness = PlayerPrefs.GetFloat("settings.brightness", 1f);
        bool vsync = PlayerPrefs.GetInt("settings.vsync", QualitySettings.vSyncCount > 0 ? 1 : 0) == 1;
        int quality = PlayerPrefs.GetInt("settings.quality", QualitySettings.GetQualityLevel());
        LoadDraftVideoSettingsFromSavedValues(resolution, mode, brightness, vsync, quality);
    }

    private void BuildAudioSettings(Transform parent)
    {
        CreateOptionLabel(parent, "AUDIO_MUSIC", 0);
        Slider music = CreateSlider(parent, 0, PlayerPrefs.GetFloat("settings.musicVolume", 1f));
        music.onValueChanged.AddListener(value => { PlayerPrefs.SetFloat("settings.musicVolume", value); PlayerPrefs.Save(); AudioCategorySettings.MusicVolume = value; AudioCategorySettings.ApplyAll(); });

        CreateOptionLabel(parent, "AUDIO_MUSIC_ENABLED", 1);
        Toggle musicEnabled = CreateToggle(parent, 1, PlayerPrefs.GetInt("settings.musicEnabled", 1) == 1);
        musicEnabled.onValueChanged.AddListener(value => { PlayerPrefs.SetInt("settings.musicEnabled", value ? 1 : 0); PlayerPrefs.Save(); AudioCategorySettings.MusicEnabled = value; AudioCategorySettings.ApplyAll(); });

        CreateOptionLabel(parent, "AUDIO_EFFECTS", 2);
        Slider effects = CreateSlider(parent, 2, PlayerPrefs.GetFloat("settings.effectsVolume", 1f));
        effects.onValueChanged.AddListener(value => { PlayerPrefs.SetFloat("settings.effectsVolume", value); PlayerPrefs.Save(); AudioCategorySettings.EffectsVolume = value; AudioCategorySettings.ApplyAll(); });

        CreateOptionLabel(parent, "AUDIO_EFFECTS_ENABLED", 3);
        Toggle effectsEnabled = CreateToggle(parent, 3, PlayerPrefs.GetInt("settings.effectsEnabled", 1) == 1);
        effectsEnabled.onValueChanged.AddListener(value => { PlayerPrefs.SetInt("settings.effectsEnabled", value ? 1 : 0); PlayerPrefs.Save(); AudioCategorySettings.EffectsEnabled = value; AudioCategorySettings.ApplyAll(); });

        CreateOptionLabel(parent, "AUDIO_MASTER", 4);
        Slider master = CreateSlider(parent, 4, GameSettings.MasterVolume);
        master.onValueChanged.AddListener(value => GameSettings.MasterVolume = value);
    }

    private void CreateOptionLabel(Transform parent, string key, int row)
    {
        Text label = AddText(parent, key, 20, TextAnchor.MiddleLeft, 48);
        RectTransform rect = label.GetComponent<RectTransform>();
        SetRect(rect, new Vector2(0, 1), new Vector2(0.48f, 1), new Vector2(8, -90 - row * 82), new Vector2(0, -42 - row * 82));
    }

    private void AddLanguageOption(Transform parent, string key, string language)
    {
        Button option = AddButton(parent, key, () => SelectLanguage(language), 34);
        Text label = option.GetComponentInChildren<Text>(true);
        if (label != null)
        {
            label.fontSize = 20;
            label.fontStyle = FontStyle.Normal;
        }
        LayoutElement layout = option.GetComponent<LayoutElement>();
        layout.preferredHeight = 34;
        layout.minHeight = 34;
    }

    private Dropdown CreateDropdown(Transform parent, int row, bool enhancedScroll = false)
    {
        GameObject go = new GameObject("Setting Dropdown " + row, typeof(RectTransform), typeof(Image), typeof(Dropdown));
        go.transform.SetParent(parent, false);
        SetRect(go.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(1, 1), new Vector2(0, -90 - row * 82), new Vector2(-8, -42 - row * 82));
        Image image = go.GetComponent<Image>();
        image.color = new Color(0.20f, 0.28f, 0.21f, 1f);
        Dropdown dropdown = go.GetComponent<Dropdown>();
        dropdown.targetGraphic = image;
        Text caption = AddText(go.transform, "Dropdown Caption", 18, TextAnchor.MiddleCenter, 44);
        Stretch(caption.GetComponent<RectTransform>());
        dropdown.captionText = caption;

        GameObject template = new GameObject("Template", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        template.transform.SetParent(go.transform, false);
        RectTransform templateRect = template.GetComponent<RectTransform>();
        if (enhancedScroll)
        {
            // Unity Dropdown positions its cloned template from the field's top edge.
            // Keep the standard top-stretched anchors so the popup opens directly below the field.
            templateRect.anchorMin = new Vector2(0, 1);
            templateRect.anchorMax = new Vector2(1, 1);
            templateRect.pivot = new Vector2(0, 1);
            templateRect.anchoredPosition = Vector2.zero;
            templateRect.sizeDelta = new Vector2(0, 270);
        }
        else
        {
            SetRect(templateRect, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 150));
        }
        template.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.09f, 1f);
        GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        viewport.transform.SetParent(template.transform, false);
        if (enhancedScroll)
            SetRect(viewport.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(-18, 0));
        else
            Stretch(viewport.GetComponent<RectTransform>());
        viewport.GetComponent<Image>().color = Color.white;
        viewport.GetComponent<Mask>().showMaskGraphic = false;
        GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);
        RectTransform contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0, 1); contentRect.anchorMax = new Vector2(1, 1);
        contentRect.pivot = new Vector2(0.5f, 1); contentRect.sizeDelta = Vector2.zero;
        VerticalLayoutGroup itemLayout = content.GetComponent<VerticalLayoutGroup>();
        itemLayout.childControlHeight = true; itemLayout.childControlWidth = true;
        itemLayout.childForceExpandHeight = false; itemLayout.childForceExpandWidth = true;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        GameObject item = new GameObject("Item", typeof(RectTransform), typeof(Toggle), typeof(Image), typeof(LayoutElement));
        item.transform.SetParent(content.transform, false);
        float itemHeight = enhancedScroll ? 44f : 36f;
        item.GetComponent<LayoutElement>().preferredHeight = itemHeight;
        RectTransform itemRect = item.GetComponent<RectTransform>();
        itemRect.anchorMin = new Vector2(0, 1); itemRect.anchorMax = new Vector2(1, 1);
        itemRect.pivot = new Vector2(0.5f, 1); itemRect.sizeDelta = new Vector2(0, itemHeight);
        item.GetComponent<Image>().color = new Color(0.18f, 0.25f, 0.19f, 1f);
        Text itemText = AddText(item.transform, "Item Label", enhancedScroll ? 21 : 17, TextAnchor.MiddleLeft, itemHeight);
        if (enhancedScroll)
            itemText.GetComponent<RectTransform>().offsetMin = new Vector2(12, 0);
        Stretch(itemText.GetComponent<RectTransform>());
        Toggle itemToggle = item.GetComponent<Toggle>();
        itemToggle.targetGraphic = item.GetComponent<Image>();
        itemToggle.graphic = null;
        ScrollRect scroll = template.GetComponent<ScrollRect>();
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.content = contentRect;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = enhancedScroll ? 55f : 25f;
        if (enhancedScroll)
        {
            GameObject scrollbarObject = new GameObject("Resolution Scrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            scrollbarObject.transform.SetParent(template.transform, false);
            RectTransform scrollbarRect = scrollbarObject.GetComponent<RectTransform>();
            SetRect(scrollbarRect, new Vector2(1, 0), Vector2.one, new Vector2(-16, 2), new Vector2(-2, -2));
            Image scrollbarBackground = scrollbarObject.GetComponent<Image>();
            scrollbarBackground.color = new Color(0.05f, 0.08f, 0.06f, 1f);

            GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(scrollbarObject.transform, false);
            Stretch(handle.GetComponent<RectTransform>());
            Image handleImage = handle.GetComponent<Image>();
            handleImage.color = new Color(0.55f, 0.72f, 0.49f, 1f);

            Scrollbar scrollbar = scrollbarObject.GetComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = handle.GetComponent<RectTransform>();
            scrollbar.targetGraphic = handleImage;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }
        dropdown.template = templateRect;
        dropdown.itemText = itemText;
        dropdown.itemImage = item.GetComponent<Image>();
        template.SetActive(false);
        return dropdown;
    }

    private Slider CreateSlider(Transform parent, int row, float value)
    {
        GameObject go = new GameObject("Setting Slider " + row, typeof(RectTransform), typeof(Slider));
        go.transform.SetParent(parent, false);
        SetRect(go.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(1, 1), new Vector2(0, -90 - row * 82), new Vector2(-8, -42 - row * 82));

        GameObject background = new GameObject("Track", typeof(RectTransform), typeof(Image));
        background.transform.SetParent(go.transform, false);
        RectTransform trackRect = background.GetComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(0, 0.35f); trackRect.anchorMax = new Vector2(1, 0.65f);
        trackRect.offsetMin = new Vector2(4, 0); trackRect.offsetMax = new Vector2(-4, 0);
        Image trackImage = background.GetComponent<Image>();
        trackImage.color = new Color(0.08f, 0.12f, 0.09f, 1f);

        GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(background.transform, false);
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero; fillRect.offsetMax = Vector2.zero;
        Image fillImage = fill.GetComponent<Image>();
        fillImage.color = new Color(0.48f, 0.68f, 0.42f, 1f);

        GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handle.transform.SetParent(go.transform, false);
        RectTransform handleRect = handle.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(18, 28);
        Image handleImage = handle.GetComponent<Image>();
        handleImage.color = new Color(0.85f, 0.92f, 0.82f, 1f);

        Slider slider = go.GetComponent<Slider>();
        slider.minValue = 0;
        slider.maxValue = 1;
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImage;
        slider.direction = Slider.Direction.LeftToRight;
        slider.value = value;
        return slider;
    }

    private Toggle CreateToggle(Transform parent, int row, bool value)
    {
        GameObject go = new GameObject("Setting Toggle " + row, typeof(RectTransform), typeof(Toggle), typeof(Image));
        go.transform.SetParent(parent, false);
        SetRect(go.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(1, 1), new Vector2(0, -90 - row * 82), new Vector2(-8, -42 - row * 82));
        Image background = go.GetComponent<Image>();
        background.color = new Color(0.20f, 0.28f, 0.21f, 1f);
        Toggle toggle = go.GetComponent<Toggle>();
        toggle.targetGraphic = background;
        Text state = AddText(go.transform, "Toggle State", 18, TextAnchor.MiddleCenter, 44);
        Stretch(state.GetComponent<RectTransform>());
        toggle.graphic = null;
        toggle.isOn = value;
        toggle.onValueChanged.AddListener(on =>
        {
            state.gameObject.name = on ? "COMMON_ON" : "COMMON_OFF";
            state.text = LocalizationManager.Get(state.gameObject.name);
        });
        state.gameObject.name = value ? "COMMON_ON" : "COMMON_OFF";
        state.text = LocalizationManager.Get(state.gameObject.name);
        return toggle;
    }

    private GameObject CreateSettingsPlaceholder(Transform parent, string titleKey, string descriptionKey)
    {
        GameObject section = new GameObject(titleKey + " Content", typeof(RectTransform));
        section.transform.SetParent(parent, false);
        SetRect(section.GetComponent<RectTransform>(), new Vector2(0, 0), Vector2.one, Vector2.zero, new Vector2(0, -100));
        Text description = AddText(section.transform, descriptionKey, 22, TextAnchor.UpperLeft, 120);
        SetRect(description.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(0, -12), new Vector2(0, -12));
        section.SetActive(false);
        return section;
    }

    private void ShowSettingsSection(string section)
    {
        activeSettingsSection = section;
        if (settingsSectionTitle != null)
        {
            string key = section == "video" ? "SETTINGS_VIDEO" : section == "audio" ? "SETTINGS_AUDIO" : "SETTINGS_GENERAL";
            settingsSectionTitle.text = LocalizationManager.Get(key);
        }
        if (settingsGeneralContent != null) settingsGeneralContent.SetActive(section == "general");
        if (settingsVideoContent != null) settingsVideoContent.SetActive(section == "video");
        if (settingsAudioContent != null) settingsAudioContent.SetActive(section == "audio");
        if (languageDropdownPanel != null) languageDropdownPanel.SetActive(false);
        RefreshLanguageValue();
    }

    private void ToggleLanguageDropdown()
    {
        if (languageDropdownPanel != null)
            languageDropdownPanel.SetActive(!languageDropdownPanel.activeSelf);
    }

    private void SelectLanguage(string language)
    {
        LocalizationManager.SetLanguage(language);
        if (languageDropdownPanel != null) languageDropdownPanel.SetActive(false);
        RefreshLanguageValue();
    }

    private void RefreshLanguageValue()
    {
        if (languageValueText == null) return;
        string key = GameSettings.Language == "uk" ? "LANGUAGE_UK" : GameSettings.Language == "en" ? "LANGUAGE_EN" : "LANGUAGE_RU";
        languageValueText.text = LocalizationManager.Get(key) + "  ▼";
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private Transform savesContent;
    private Transform savesListContent;

    private Transform CreateVerticalContent(Transform parent)
    {
        GameObject container = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup));
        container.transform.SetParent(parent, false);
        RectTransform rect = container.GetComponent<RectTransform>();
        // Fixed pixel insets keep controls safely inside their panel at the 1080p reference size.
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(24, 20);
        rect.offsetMax = new Vector2(-24, -20);
        VerticalLayoutGroup layout = container.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.spacing = 10;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        return container.transform;
    }

    private GameObject CreatePanel(Transform parent, string objectName, Color color)
    {
        GameObject panel = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        panel.GetComponent<Image>().color = color;
        return panel;
    }

    private Text AddText(Transform parent, string key, int size, TextAnchor alignment, float height)
    {
        GameObject go = new GameObject(key, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        Text text = go.GetComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = Color.white;
        text.text = LocalizationManager.Get(key);
        go.GetComponent<LayoutElement>().preferredHeight = height;
        return text;
    }

    private Button AddButton(Transform parent, string key, Action action, float height)
    {
        GameObject go = new GameObject(key, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = new Color(0.24f, 0.34f, 0.25f, 1f);
        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => action?.Invoke());
        go.GetComponent<LayoutElement>().preferredHeight = height;

        Text label = AddText(go.transform, key, 17, TextAnchor.MiddleCenter, height);
        RectTransform labelRect = label.GetComponent<RectTransform>();
        Stretch(labelRect);
        return button;
    }

    private void ShowMain()
    {
        SetVisible(mainPanel, true);
        SetVisible(settingsPanel, false);
        SetVisible(savesPanel, false);
        SetVisible(confirmPanel, false);
        SetVisible(unsavedVideoDialog, false);
        if (statusText != null) statusText.text = string.Empty;
        RefreshLocalization();
    }

    private void ShowSettings()
    {
        SetVisible(mainPanel, false);
        SetVisible(settingsPanel, true);
        SetVisible(savesPanel, false);
        SetVisible(confirmPanel, false);
        RefreshLocalization();
    }

    private void ShowSaves()
    {
        SetVisible(mainPanel, false);
        SetVisible(settingsPanel, false);
        SetVisible(savesPanel, true);
        SetVisible(confirmPanel, false);
        RebuildSaveList();
    }

    private void StartNewGame()
    {
        if (SaveManager.GetSaveSlots().Count > 0)
        {
            ShowConfirmation("CONFIRM_NEW_GAME", ConfirmNewGame, false);
            return;
        }
        ConfirmNewGame();
    }

    private void ConfirmNewGame()
    {
        string id = SaveManager.CreateNewSave();
        SaveManager.LoadSave(id);
    }

    private void ShowConfirmation(string localizationKey, Action action, bool backToSaves)
    {
        pendingAction = action;
        returnToSaveList = backToSaves;
        confirmText.text = LocalizationManager.Get(localizationKey);
        Transform confirmAction = confirmPanel.transform.Find("Content/COMMON_CONFIRM");
        Text confirmActionLabel = confirmAction != null ? confirmAction.GetComponentInChildren<Text>(true) : null;
        if (confirmActionLabel != null)
            confirmActionLabel.text = LocalizationManager.Get(
                localizationKey == "CONFIRM_DELETE_SAVE" ? "SAVE_DELETE" : "COMMON_CONFIRM");
        SetVisible(mainPanel, false);
        SetVisible(settingsPanel, false);
        SetVisible(savesPanel, false);
        SetVisible(confirmPanel, true);
    }

    private void ExecutePendingAction()
    {
        Action action = pendingAction;
        pendingAction = null;
        action?.Invoke();
    }

    private void CancelConfirmation()
    {
        pendingAction = null;
        if (returnToSaveList) ShowSaves();
        else ShowMain();
    }

    private void CreateSaveListScrollView(Transform parent)
    {
        GameObject scrollObject = new GameObject("Save List Scroll View", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        scrollObject.transform.SetParent(parent, false);
        scrollObject.GetComponent<Image>().color = new Color(0.045f, 0.07f, 0.055f, 0.9f);
        scrollObject.GetComponent<LayoutElement>().preferredHeight = 455;

        GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        viewport.transform.SetParent(scrollObject.transform, false);
        SetRect(viewport.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(-18, 0));
        viewport.GetComponent<Image>().color = Color.white;
        viewport.GetComponent<Mask>().showMaskGraphic = false;

        GameObject listContent = new GameObject("Save List Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        listContent.transform.SetParent(viewport.transform, false);
        RectTransform contentRect = listContent.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0, 1);
        contentRect.anchorMax = new Vector2(1, 1);
        contentRect.pivot = new Vector2(0.5f, 1);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = Vector2.zero;

        VerticalLayoutGroup listLayout = listContent.GetComponent<VerticalLayoutGroup>();
        listLayout.padding = new RectOffset(8, 8, 6, 6);
        listLayout.spacing = 5;
        listLayout.childControlWidth = true;
        listLayout.childControlHeight = true;
        listLayout.childForceExpandWidth = true;
        listLayout.childForceExpandHeight = false;
        listContent.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject scrollbarObject = new GameObject("Save List Scrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        scrollbarObject.transform.SetParent(scrollObject.transform, false);
        SetRect(scrollbarObject.GetComponent<RectTransform>(), new Vector2(1, 0), Vector2.one, new Vector2(-14, 4), new Vector2(-2, -4));
        Image scrollbarBackground = scrollbarObject.GetComponent<Image>();
        scrollbarBackground.color = new Color(0.05f, 0.08f, 0.06f, 1f);
        GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handle.transform.SetParent(scrollbarObject.transform, false);
        Stretch(handle.GetComponent<RectTransform>());
        Image handleImage = handle.GetComponent<Image>();
        handleImage.color = new Color(0.55f, 0.72f, 0.49f, 1f);

        Scrollbar scrollbar = scrollbarObject.GetComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = handle.GetComponent<RectTransform>();
        scrollbar.targetGraphic = handleImage;

        ScrollRect scroll = scrollObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.content = contentRect;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 65;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        savesListContent = listContent.transform;
    }

    private void RebuildSaveList()
    {
        if (savesListContent == null) return;
        for (int i = savesListContent.childCount - 1; i >= 0; i--)
            Destroy(savesListContent.GetChild(i).gameObject);

        Transform template = canvasRoot.Find("Saves Panel/Content/Save List Scroll View/Save Entry Template");
        if (template == null)
        {
            EnsureSaveEntryTemplateForEditor();
            template = canvasRoot.Find("Saves Panel/Content/Save List Scroll View/Save Entry Template");
        }
        if (template == null) return;

        List<SaveInfo> slots = SaveManager.GetSaveSlots();
        foreach (SaveInfo info in slots)
        {
            GameObject row = Instantiate(template.gameObject, savesListContent, false);
            row.name = "Save Entry " + info.saveId;
            row.SetActive(true);

            Text name = row.transform.Find("Save Details/Save Name").GetComponent<Text>();
            Text date = row.transform.Find("Save Details/Save Date").GetComponent<Text>();
            name.text = GetLocalizedSaveName(info.displayName);
            date.text = FormatDate(info.lastPlayedUtc);

            Button load = row.transform.Find("SAVE_LOAD").GetComponent<Button>();
            load.onClick.RemoveAllListeners();
            load.onClick.AddListener(() => SaveManager.LoadSave(info.saveId));

            Button delete = row.transform.Find("SAVE_DELETE").GetComponent<Button>();
            delete.onClick.RemoveAllListeners();
            delete.onClick.AddListener(() =>
            {
                ShowConfirmation("CONFIRM_DELETE_SAVE", () =>
                {
                    SaveManager.DeleteSave(info.saveId);
                    ShowSaves();
                }, true);
            });
        }
    }

    private static string GetLocalizedSaveName(string displayName)
    {
        if (!string.IsNullOrEmpty(displayName) && displayName.StartsWith("Save ", StringComparison.Ordinal) &&
            int.TryParse(displayName.Substring(5), out int number))
            return LocalizationManager.Get("SAVE_SLOT_NAME").Replace("{0}", number.ToString());
        return displayName;
    }

    private static string FormatDate(string utc)
    {
        if (DateTime.TryParse(utc, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime date))
            return date.ToLocalTime().ToString("g");
        return utc;
    }

    private void ExitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void RefreshLocalization()
    {
        if (titleText != null) titleText.text = LocalizationManager.Get("GAME_TITLE");
        RefreshTexts(canvasRoot != null ? canvasRoot : transform);
        if (settingsPanel != null && settingsPanel.activeSelf) ShowSettingsSection(activeSettingsSection);
        if (savesPanel != null && savesPanel.activeSelf)
            RebuildSaveList();
    }

    private void RefreshTexts(Transform root)
    {
        foreach (Text text in root.GetComponentsInChildren<Text>(true))
        {
            string key = text.gameObject.name;
            if (key.EndsWith(" Label", StringComparison.Ordinal))
                key = key.Substring(0, key.Length - 6);
            if (key.StartsWith("AUTOSAVE_"))
                text.text = LocalizationManager.Get(key);
            if (key.StartsWith("MENU_") || key.StartsWith("SETTINGS_") ||
                key.StartsWith("LANGUAGE_") || key.StartsWith("COMMON_") ||
                key.StartsWith("CONFIRM_") || key.StartsWith("SAVE_") ||
                key.StartsWith("VIDEO_") || key.StartsWith("AUDIO_"))
                text.text = LocalizationManager.Get(key);
        }
    }

    private static void SetVisible(GameObject target, bool visible)
    {
        if (target != null) target.SetActive(visible);
    }

    private static void SetCentered(RectTransform rect, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }
}
