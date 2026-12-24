#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Applies the editable farm-themed skin to every resolution layout in MainMenu.
/// The background illustration is CC0 artwork downloaded from ClipSafari.
/// </summary>
[InitializeOnLoad]
public static class FarmMenuThemeSetup
{
    private const string ScenePath = "Assets/Game/Scenes/MainMenu.unity";
    private const string BackgroundPath = "Assets/Game/Art/MainMenu/farm-scene.png";
    private const string BackgroundUrl = "https://images.clipsafari.com/e5bd8kfobm8482ly6c57c5w2usgf?filename=farm-scene.png";
    private const string AppliedKey = "MyProject.MainMenu.FarmTheme.v1";
    private static UnityWebRequest request;
    private static bool waitingForDownload;

    static FarmMenuThemeSetup()
    {
        EditorApplication.delayCall += Begin;
    }

    [MenuItem("My Project/Main Menu/Apply Farm Theme")]
    public static void ApplyFarmTheme()
    {
        EditorPrefs.DeleteKey(AppliedKey);
        Begin();
    }

    private static void Begin()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorPrefs.GetBool(AppliedKey, false))
            return;

        if (File.Exists(BackgroundPath))
        {
            ImportAndApply();
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(BackgroundPath));
        request = UnityWebRequest.Get(BackgroundUrl);
        request.timeout = 35;
        request.SendWebRequest();
        waitingForDownload = true;
        EditorApplication.update += PollDownload;
    }

    private static void PollDownload()
    {
        if (!waitingForDownload || request == null || !request.isDone)
            return;

        EditorApplication.update -= PollDownload;
        waitingForDownload = false;

        if (request.result != UnityWebRequest.Result.Success || request.downloadHandler.data == null ||
            request.downloadHandler.data.Length < 1024)
        {
            Debug.LogError("Farm menu background download failed: " + request.error +
                ". The CC0 source is " + BackgroundUrl);
            request.Dispose();
            request = null;
            ApplyThemeOnly(null);
            return;
        }

        File.WriteAllBytes(BackgroundPath, request.downloadHandler.data);
        request.Dispose();
        request = null;
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        TextureImporter importer = AssetImporter.GetAtPath(BackgroundPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }

        ImportAndApply();
    }

    private static void ImportAndApply()
    {
        AssetDatabase.ImportAsset(BackgroundPath, ImportAssetOptions.ForceSynchronousImport);
        Sprite farmSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
        if (farmSprite == null)
            Debug.LogError("Farm menu background was downloaded but Unity could not import it as a Sprite.");
        ApplyThemeOnly(farmSprite);
    }

    private static void ApplyThemeOnly(Sprite farmSprite)
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.IsValid() || !scene.isLoaded;
        if (openedHere)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        try
        {
            ApplyToScene(scene, farmSprite);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorPrefs.SetBool(AppliedKey, true);
            Debug.Log(farmSprite != null
                ? "Farm theme and CC0 background applied to all six MainMenu layouts."
                : "Farm menu styling applied. Background image could not be downloaded; a sky-blue fallback is in place.");
        }
        finally
        {
            if (openedHere && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void ApplyToScene(Scene scene, Sprite farmSprite)
    {
        Sprite rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            {
                if (item.name.StartsWith("Layout_"))
                    item.localScale = Vector3.one;

                Image image = item.GetComponent<Image>();
                if (item.name == "Background" && image != null)
                {
                    image.sprite = farmSprite;
                    image.type = Image.Type.Simple;
                    image.preserveAspect = false;
                    image.color = farmSprite != null
                        ? Color.white
                        : new Color(0.55f, 0.81f, 0.93f, 1f);
                    image.raycastTarget = false;
                    item.SetAsFirstSibling();
                    continue;
                }

                if (item.name == "Main Panel" || item.name == "Settings Panel" ||
                    item.name == "Saves Panel" || item.name == "Confirm Panel" ||
                    item.name == "Unsaved Video Settings Dialog")
                {
                    if (image != null)
                    {
                        if (rounded != null) image.sprite = rounded;
                        image.type = Image.Type.Sliced;
                        image.color = item.name == "Main Panel"
                            ? new Color(0.30f, 0.18f, 0.10f, 0.96f)
                            : new Color(0.97f, 0.89f, 0.70f, 0.97f);
                        AddShadow(image, new Color(0.10f, 0.07f, 0.03f, 0.75f), new Vector2(0, -7));
                    }
                }

                Button button = item.GetComponent<Button>();
                if (button != null && image != null)
                {
                    if (rounded != null) image.sprite = rounded;
                    image.type = Image.Type.Sliced;
                    image.color = Color.white;
                    Color baseColor = ButtonColor(item.name);
                    ColorBlock colors = button.colors;
                    colors.normalColor = baseColor;
                    colors.highlightedColor = Color.Lerp(baseColor, Color.white, 0.20f);
                    colors.pressedColor = Color.Lerp(baseColor, Color.black, 0.18f);
                    colors.selectedColor = Color.Lerp(baseColor, Color.white, 0.12f);
                    colors.disabledColor = new Color(0.48f, 0.43f, 0.34f, 0.55f);
                    colors.colorMultiplier = 1f;
                    button.colors = colors;
                    button.targetGraphic = image;
                    AddShadow(image, new Color(0.12f, 0.08f, 0.03f, 0.75f), new Vector2(0, -5));
                }

                Text text = item.GetComponent<Text>();
                if (text != null)
                {
                    if (item.name == "GAME_TITLE")
                    {
                        text.color = new Color(1f, 0.86f, 0.48f, 1f);
                        text.fontSize = 46;
                        text.fontStyle = FontStyle.Bold;
                        AddShadow(text, new Color(0.18f, 0.10f, 0.03f, 0.9f), new Vector2(2, -3));
                    }
                    else if (IsMainMenuButtonLabel(item))
                    {
                        text.color = new Color(1f, 0.97f, 0.82f, 1f);
                        text.fontStyle = FontStyle.Bold;
                        AddShadow(text, new Color(0.15f, 0.10f, 0.04f, 0.65f), new Vector2(1, -2));
                    }
                    else
                    {
                        text.color = new Color(0.25f, 0.17f, 0.09f, 1f);
                    }
                }
            }
        }
    }

    private static bool IsMainMenuButtonLabel(Transform item)
    {
        Transform p = item.parent;
        return p != null && (p.name == "MENU_NEW_GAME" || p.name == "MENU_LOAD" ||
            p.name == "MENU_SETTINGS" || p.name == "MENU_EXIT" || p.name == "MENU_BACK");
    }

    private static Color ButtonColor(string name)
    {
        if (name == "MENU_NEW_GAME" || name == "MENU_SETTINGS" || name == "SAVE_LOAD" ||
            name == "VIDEO_APPLY" || name == "VIDEO_CONFIRM" || name == "VIDEO_KEEP_EDITING")
            return new Color(0.29f, 0.55f, 0.23f, 1f);
        if (name == "MENU_LOAD" || name == "VIDEO_DISCARD")
            return new Color(0.80f, 0.54f, 0.16f, 1f);
        if (name == "MENU_EXIT" || name == "SAVE_DELETE")
            return new Color(0.68f, 0.25f, 0.17f, 1f);
        return new Color(0.48f, 0.31f, 0.16f, 1f);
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
