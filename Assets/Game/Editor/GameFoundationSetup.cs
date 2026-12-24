#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Одноразовая настройка стартовой сцены и Build Settings.
/// Существующие сцены и их содержимое не изменяются.
/// </summary>
public static class GameFoundationSetup
{
    private const string MenuScenePath = "Assets/Game/Scenes/MainMenu.unity";
    private const string MenuSceneName = "MainMenu";
    [MenuItem("Game Foundation/Create Main Menu Scene")]
    public static void CreateMainMenuScene()
    {
        if (System.IO.File.Exists(MenuScenePath))
        {
            bool overwrite = EditorUtility.DisplayDialog(
                "Main Menu",
                "MainMenu.unity already exists. Recreate this scene?",
                "Recreate",
                "Cancel");
            if (!overwrite) return;
        }

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject menu = new GameObject("MainMenu");
        menu.AddComponent<MainMenuController>();

        // Create a real scene Canvas so the menu UI root is visible in the Hierarchy
        // and can be configured in the Unity Editor. MainMenuController builds its panels beneath it.
        GameObject canvasObject = new GameObject(
            "Main Menu Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(menu.transform, false);
        Canvas menuCanvas = canvasObject.GetComponent<Canvas>();
        menuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler menuScaler = canvasObject.GetComponent<CanvasScaler>();
        menuScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        menuScaler.referenceResolution = new Vector2(1920, 1080);
        menuScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        menuScaler.matchWidthOrHeight = 0.5f;

        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        EditorSceneManager.SaveScene(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene(), MenuScenePath);
        AddMenuSceneToBuildSettings();

        EditorUtility.DisplayDialog(
            "Main Menu created",
            "MainMenu scene was created and placed first in Build Settings. Existing scenes were preserved.",
            "OK");
    }

    [MenuItem("Game Foundation/Build Main Menu UI in Canvas")]
    public static void BuildMainMenuUiInCanvas()
    {
        if (!System.IO.File.Exists(MenuScenePath))
        {
            EditorUtility.DisplayDialog("Main Menu", "MainMenu.unity was not found. Create the Main Menu scene first.", "OK");
            return;
        }

        var menuScene = SceneManager.GetSceneByPath(MenuScenePath);
        bool openedHere = !menuScene.IsValid() || !menuScene.isLoaded;
        var previousActiveScene = SceneManager.GetActiveScene();
        if (openedHere)
            menuScene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Additive);

        try
        {
            GameObject menuRoot = null;
            foreach (GameObject root in menuScene.GetRootGameObjects())
            {
                if (root.name == "MainMenu")
                {
                    menuRoot = root;
                    break;
                }
            }

            if (menuRoot == null)
            {
                EditorUtility.DisplayDialog("Main Menu", "MainMenu root was not found. The scene was not changed.", "OK");
                return;
            }

            MainMenuController controller = menuRoot.GetComponent<MainMenuController>();
            if (controller == null)
                controller = menuRoot.AddComponent<MainMenuController>();

            if (menuRoot.GetComponentInChildren<Canvas>(true) == null)
            {
                GameObject canvasObject = new GameObject(
                    "Main Menu Canvas",
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasScaler),
                    typeof(GraphicRaycaster));
                canvasObject.transform.SetParent(menuRoot.transform, false);
            }

            controller.BuildSceneUiForEditor();
            EditorSceneManager.MarkSceneDirty(menuScene);
            EditorSceneManager.SaveScene(menuScene);
            EditorUtility.DisplayDialog(
                "Main Menu UI built",
                "The menu panels and controls are now saved as objects under MainMenu / Main Menu Canvas. You can edit their RectTransform, layout, colors and text in the Hierarchy and Inspector.",
                "OK");
        }
        finally
        {
            if (openedHere && menuScene.IsValid() && menuScene.isLoaded && SceneManager.sceneCount > 1)
            {
                EditorSceneManager.CloseScene(menuScene, true);
                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    SceneManager.SetActiveScene(previousActiveScene);
            }
        }
    }

    [MenuItem("Game Foundation/Add Canvas to Existing Main Menu")]
    public static void AddCanvasToExistingMainMenu()
    {
        if (!System.IO.File.Exists(MenuScenePath))
        {
            EditorUtility.DisplayDialog("Main Menu", "MainMenu.unity was not found. Create the Main Menu scene first.", "OK");
            return;
        }

        // If MainMenu is already open, edit that loaded scene directly.
        // Otherwise open it additively and close it only when another scene remains loaded.
        var menuScene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(MenuScenePath);
        bool openedHere = !menuScene.IsValid() || !menuScene.isLoaded;
        var previousActiveScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();

        if (openedHere)
            menuScene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Additive);

        try
        {
            GameObject menuRoot = null;
            foreach (GameObject root in menuScene.GetRootGameObjects())
            {
                if (root.name == "MainMenu")
                {
                    menuRoot = root;
                    break;
                }
            }

            if (menuRoot == null)
            {
                EditorUtility.DisplayDialog("Main Menu", "The MainMenu root object was not found. The scene was left unchanged.", "OK");
                return;
            }

            Canvas existingCanvas = menuRoot.GetComponentInChildren<Canvas>(true);
            if (existingCanvas == null)
            {
                GameObject canvasObject = new GameObject(
                    "Main Menu Canvas",
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasScaler),
                    typeof(GraphicRaycaster));
                canvasObject.transform.SetParent(menuRoot.transform, false);
                Canvas menuCanvas = canvasObject.GetComponent<Canvas>();
                menuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                CanvasScaler menuScaler = canvasObject.GetComponent<CanvasScaler>();
                menuScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                menuScaler.referenceResolution = new Vector2(1920, 1080);
                menuScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                menuScaler.matchWidthOrHeight = 0.5f;
            }

            EditorSceneManager.MarkSceneDirty(menuScene);
            EditorSceneManager.SaveScene(menuScene);
            EditorUtility.DisplayDialog("Main Menu", "Canvas is present in MainMenu.unity. It is visible in the scene Hierarchy.", "OK");
        }
        finally
        {
            if (openedHere && menuScene.IsValid() && menuScene.isLoaded)
            {
                // Unity does not allow closing the only loaded scene.
                if (UnityEngine.SceneManagement.SceneManager.sceneCount > 1)
                {
                    EditorSceneManager.CloseScene(menuScene, true);
                    if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                        UnityEngine.SceneManagement.SceneManager.SetActiveScene(previousActiveScene);
                }
            }
        }
    }

    [MenuItem("Game Foundation/Update Build Settings")]
    public static void AddMenuSceneToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes
            .Where(scene => scene.path != MenuScenePath)
            .ToList();

        scenes.Insert(0, new EditorBuildSettingsScene(MenuScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
#endif
