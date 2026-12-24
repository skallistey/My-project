#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Rebuilds the visual presentation of the authored MainMenu layouts without replacing
/// the Canvas hierarchy or changing any gameplay/menu callbacks.
/// </summary>
[InitializeOnLoad]
public static class FarmMenuFullRedesign
{
    private const string ScenePath = "Assets/Game/Scenes/MainMenu.unity";
    private const string AppliedKey = "MyProject.MainMenu.FullFarmRedesign.v1";
    private static readonly Color WoodDark = new Color(0.22f, 0.105f, 0.045f, 0.98f);
    private static readonly Color WoodMid = new Color(0.48f, 0.255f, 0.105f, 1f);
    private static readonly Color WoodLight = new Color(0.72f, 0.43f, 0.19f, 1f);
    private static readonly Color Parchment = new Color(0.96f, 0.87f, 0.66f, 0.98f);
    private static readonly Color Ink = new Color(0.20f, 0.12f, 0.065f, 1f);
    private static Font headingFont;
    private static Font bodyFont;

    static FarmMenuFullRedesign()
    {
        EditorApplication.delayCall += ApplyOnce;
    }

    [MenuItem("My Project/Main Menu/Apply Full Farm Menu Redesign")]
    public static void ApplyFullRedesign()
    {
        EditorPrefs.DeleteKey(AppliedKey);
        ApplyOnce();
    }

    private static void ApplyOnce()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorPrefs.GetBool(AppliedKey, false))
            return;

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.IsValid() || !scene.isLoaded;
        if (openedHere)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        try
        {
            headingFont = Font.CreateDynamicFontFromOSFont("Comic Sans MS", 40);
            bodyFont = Font.CreateDynamicFontFromOSFont("Trebuchet MS", 24);
            Sprite rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            int layouts = 0;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!t.name.StartsWith("Layout_")) continue;
                    Canvas canvas = t.GetComponent<Canvas>();
                    if (canvas == null) continue;
                    RedesignLayout(t, canvas, rounded);
                    layouts++;
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorPrefs.SetBool(AppliedKey, true);
            Debug.Log("Full cartoon farm menu redesign applied to " + layouts +
                " resolution layouts. Existing menu actions and save/settings logic were preserved.");
        }
        finally
        {
            if (openedHere && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void RedesignLayout(Transform root, Canvas canvas, Sprite rounded)
    {
        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        float width = Screen.width;
        float height = Screen.height;
        string[] resolution = root.name.Substring("Layout_".Length).Split('x');
        if (resolution.Length == 2)
        {
            float parsedWidth;
            float parsedHeight;
            if (float.TryParse(resolution[0], out parsedWidth) && float.TryParse(resolution[1], out parsedHeight))
            {
                width = parsedWidth;
                height = parsedHeight;
            }
        }
        else if (canvasRect != null && canvasRect.rect.width > 0f && canvasRect.rect.height > 0f)
        {
            width = canvasRect.rect.width;
            height = canvasRect.rect.height;
        }
        float scale = Mathf.Clamp(width / 1920f, 0.72f, 1f);

        Image background = FindDirect(root, "Background")?.GetComponent<Image>();
        if (background != null)
        {
            background.preserveAspect = false;
            background.raycastTarget = false;
        }

        Transform main = FindDirect(root, "Main Panel");
        Transform settings = FindDirect(root, "Settings Panel");
        Transform saves = FindDirect(root, "Saves Panel");
        Transform confirm = FindDirect(root, "Confirm Panel");
        Transform unsaved = FindDirect(root, "Unsaved Video Settings Dialog");

        if (main != null)
        {
            SetRect(main as RectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-width * 0.245f, 0), new Vector2(Mathf.Min(540f, width * 0.46f), Mathf.Min(700f, height * 0.88f)));
            StylePanel(main, rounded, WoodDark);
            Transform content = FindDirect(main, "Content");
            if (content != null)
            {
                SetStretch(content as RectTransform, 30, 30, 30, 30);
                VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
                if (layout != null)
                {
                    layout.padding = new RectOffset(26, 26, 28, 24);
                    layout.spacing = 13f * scale;
                    layout.childAlignment = TextAnchor.MiddleCenter;
                    layout.childControlWidth = true;
                    layout.childControlHeight = false;
                    layout.childForceExpandWidth = true;
                    layout.childForceExpandHeight = false;
                }

                Transform title = FindDirect(content, "GAME_TITLE");
                if (title != null)
                {
                    LayoutElement le = GetOrAdd<LayoutElement>(title.gameObject);
                    le.minHeight = 108f * scale;
                    le.preferredHeight = 118f * scale;
                    le.flexibleHeight = 0;
                    Text label = title.GetComponent<Text>();
                    if (label != null)
                    {
                        label.font = headingFont;
                        label.fontSize = Mathf.RoundToInt(44 * scale);
                        label.fontStyle = FontStyle.Bold;
                        label.color = new Color(1f, 0.86f, 0.48f, 1f);
                        label.alignment = TextAnchor.MiddleCenter;
                        label.horizontalOverflow = HorizontalWrapMode.Wrap;
                        label.verticalOverflow = VerticalWrapMode.Overflow;
                        AddShadow(label, new Color(0.08f, 0.035f, 0.01f, 0.95f), new Vector2(2, -4));
                    }
                }

                string[] mainButtons = { "MENU_NEW_GAME", "MENU_LOAD", "MENU_SETTINGS", "MENU_EXIT" };
                foreach (string buttonName in mainButtons)
                {
                    Transform button = FindDirect(content, buttonName);
                    if (button == null) continue;
                    LayoutElement le = GetOrAdd<LayoutElement>(button.gameObject);
                    le.minHeight = 66f * scale;
                    le.preferredHeight = 78f * scale;
                    le.flexibleHeight = 0;
                    RectTransform rect = button as RectTransform;
                    if (rect != null) rect.localScale = Vector3.one;
                }
            }
        }

        if (settings != null)
        {
            SetRect(settings as RectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(Mathf.Min(1500f, width * 0.90f), Mathf.Min(900f, height * 0.88f)));
            StylePanel(settings, rounded, Parchment);

            Transform sidebar = FindDirect(settings, "Settings Sidebar");
            if (sidebar != null)
            {
                RectTransform sidebarRect = sidebar as RectTransform;
                if (sidebarRect != null)
                {
                    sidebarRect.anchorMin = new Vector2(0f, 0f);
                    sidebarRect.anchorMax = new Vector2(0f, 1f);
                    sidebarRect.pivot = new Vector2(0f, 0.5f);
                    sidebarRect.anchoredPosition = new Vector2(22f, 0f);
                    sidebarRect.sizeDelta = new Vector2(Mathf.Min(280f, width * 0.22f), -44f);
                    sidebarRect.localScale = Vector3.one;
                }
                StylePanel(sidebar, rounded, new Color(0.78f, 0.58f, 0.34f, 1f));
            }

            Transform right = FindDirect(settings, "Settings Right Content");
            if (right != null)
                SetStretch(right as RectTransform, Mathf.Min(320f, width * 0.24f), 28f, 27f, 27f);
        }

        if (saves != null)
        {
            SetRect(saves as RectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(Mathf.Min(1120f, width * 0.86f), Mathf.Min(820f, height * 0.88f)));
            StylePanel(saves, rounded, Parchment);
            Transform content = FindDirect(saves, "Content");
            if (content != null)
            {
                SetStretch(content as RectTransform, 28, 28, 28, 28);
                Transform header = FindDirect(content, "MENU_LOAD");
                if (header != null)
                    SetRect(header as RectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                        new Vector2(0, -54), new Vector2(760f * scale, 74));
                Transform scroll = FindDirect(content, "Save List Scroll View");
                if (scroll != null)
                {
                    SetRect(scroll as RectTransform, new Vector2(0.08f, 0.17f), new Vector2(0.5f, 0.5f),
                        Vector2.zero, Vector2.zero);
                    RectTransform sr = scroll as RectTransform;
                    if (sr != null)
                    {
                        sr.anchorMin = new Vector2(0.06f, 0.17f);
                        sr.anchorMax = new Vector2(0.94f, 0.78f);
                        sr.offsetMin = Vector2.zero;
                        sr.offsetMax = Vector2.zero;
                    }
                }
                Transform back = FindDirect(content, "MENU_BACK");
                if (back != null)
                    SetRect(back as RectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                        new Vector2(0, 18), new Vector2(320, 68));
            }
        }

        if (confirm != null)
        {
            SetRect(confirm as RectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(560f * scale, 300f * scale));
            StylePanel(confirm, rounded, Parchment);
        }
        if (unsaved != null)
        {
            SetRect(unsaved as RectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(680f * scale, 340f * scale));
            StylePanel(unsaved, rounded, Parchment);
        }

        foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
        {
            Button button = item.GetComponent<Button>();
            Image image = item.GetComponent<Image>();
            if (button != null && image != null)
                StyleWoodButton(item, button, image, rounded, scale);

            Text text = item.GetComponent<Text>();
            if (text != null)
                StyleText(item, text, scale);

            if (item.name == "Save Entry Template")
                StyleSaveTemplate(item, rounded, scale);
        }
    }

    private static void StylePanel(Transform panel, Sprite rounded, Color color)
    {
        Image image = panel.GetComponent<Image>();
        if (image == null) return;
        if (rounded != null) image.sprite = rounded;
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = true;
        AddShadow(image, new Color(0.10f, 0.045f, 0.015f, 0.78f), new Vector2(0, -10));
    }

    private static void StyleWoodButton(Transform item, Button button, Image image, Sprite rounded, float scale)
    {
        if (rounded != null) image.sprite = rounded;
        image.type = Image.Type.Sliced;
        image.color = Color.white;
        Color baseColor = ButtonWoodColor(item.name);
        ColorBlock colors = button.colors;
        colors.normalColor = baseColor;
        colors.highlightedColor = Color.Lerp(baseColor, new Color(1f, 0.88f, 0.59f), 0.30f);
        colors.pressedColor = Color.Lerp(baseColor, WoodDark, 0.35f);
        colors.selectedColor = Color.Lerp(baseColor, Color.white, 0.16f);
        colors.disabledColor = new Color(0.38f, 0.31f, 0.23f, 0.6f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        button.targetGraphic = image;
        AddShadow(image, new Color(0.08f, 0.035f, 0.01f, 0.85f), new Vector2(0, -6 * scale));
        AddWoodDetails(item, rounded);
    }

    private static Color ButtonWoodColor(string name)
    {
        if (name.Contains("EXIT") || name.Contains("DELETE") || name.Contains("DISCARD"))
            return new Color(0.66f, 0.29f, 0.16f, 1f);
        if (name.Contains("LOAD") || name.Contains("CONFIRM") || name.Contains("APPLY") || name.Contains("NEW_GAME"))
            return new Color(0.35f, 0.55f, 0.25f, 1f);
        if (name.Contains("BACK") || name.Contains("KEEP"))
            return new Color(0.65f, 0.40f, 0.17f, 1f);
        return WoodMid;
    }

    private static void AddWoodDetails(Transform button, Sprite rounded)
    {
        if (button.Find("FarmWoodDetail_Top") != null) return;
        RectTransform parent = button as RectTransform;
        if (parent == null) return;

        CreateDetail(parent, "FarmWoodDetail_Top", rounded, new Color(0.20f, 0.09f, 0.035f, 0.38f),
            new Vector2(0.08f, 0.76f), new Vector2(0.92f, 0.84f));
        CreateDetail(parent, "FarmWoodDetail_Bottom", rounded, new Color(0.16f, 0.07f, 0.025f, 0.32f),
            new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.22f));
        CreateDetail(parent, "FarmWoodDetail_NailL", rounded, new Color(0.91f, 0.72f, 0.42f, 0.95f),
            new Vector2(0.035f, 0.40f), new Vector2(0.055f, 0.60f));
        CreateDetail(parent, "FarmWoodDetail_NailR", rounded, new Color(0.91f, 0.72f, 0.42f, 0.95f),
            new Vector2(0.945f, 0.40f), new Vector2(0.965f, 0.60f));
    }

    private static void CreateDetail(RectTransform parent, string name, Sprite sprite, Color color,
        Vector2 min, Vector2 max)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        go.transform.SetAsFirstSibling();
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
    }

    private static void StyleText(Transform item, Text text, float scale)
    {
        bool inButton = item.parent != null && item.parent.GetComponent<Button>() != null;
        bool heading = item.name == "GAME_TITLE" || item.name.StartsWith("SETTINGS_") ||
            item.name == "CONFIRM_NEW_GAME" || item.name == "VIDEO_UNSAVED_MESSAGE";
        text.font = heading ? headingFont : bodyFont;
        text.fontStyle = heading || inButton ? FontStyle.Bold : FontStyle.Normal;
        text.color = inButton ? new Color(1f, 0.94f, 0.76f, 1f) : Ink;
        if (item.name == "GAME_TITLE") text.fontSize = Mathf.RoundToInt(46 * scale);
        else if (inButton) text.fontSize = Mathf.RoundToInt(25 * scale);
        else if (heading) text.fontSize = Mathf.RoundToInt(27 * scale);
        else if (item.name == "Save Name") text.fontSize = Mathf.RoundToInt(21 * scale);
        else if (item.name == "Save Date") text.fontSize = Mathf.RoundToInt(15 * scale);
        else text.fontSize = Mathf.RoundToInt(20 * scale);
        text.alignment = inButton ? TextAnchor.MiddleCenter :
            (heading ? TextAnchor.MiddleCenter : text.alignment);
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.resizeTextForBestFit = false;
        text.raycastTarget = false;
        if (item.name == "GAME_TITLE" || inButton)
            AddShadow(text, new Color(0.12f, 0.055f, 0.015f, 0.72f), new Vector2(1, -2));
    }

    private static void StyleSaveTemplate(Transform template, Sprite rounded, float scale)
    {
        Image image = template.GetComponent<Image>();
        if (image != null)
        {
            if (rounded != null) image.sprite = rounded;
            image.type = Image.Type.Sliced;
            image.color = new Color(0.36f, 0.23f, 0.12f, 1f);
        }
        LayoutElement element = GetOrAdd<LayoutElement>(template.gameObject);
        element.minHeight = 88f * scale;
        element.preferredHeight = 88f * scale;
        element.flexibleHeight = 0;
    }

    private static void SetRect(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        if (rect == null) return;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }

    private static void SetStretch(RectTransform rect, float left, float right, float top, float bottom)
    {
        if (rect == null) return;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
        rect.localScale = Vector3.one;
    }

    private static Transform FindDirect(Transform parent, string childName)
    {
        return parent != null ? parent.Find(childName) : null;
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T component = go.GetComponent<T>();
        return component != null ? component : Undo.AddComponent<T>(go);
    }

    private static void AddShadow(Graphic graphic, Color color, Vector2 distance)
    {
        Shadow shadow = graphic.GetComponent<Shadow>();
        if (shadow == null) shadow = Undo.AddComponent<Shadow>(graphic.gameObject);
        shadow.effectColor = color;
        shadow.effectDistance = distance;
        shadow.useGraphicAlpha = true;
    }
}
#endif
