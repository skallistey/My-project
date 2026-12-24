#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Создаёт рабочую MainMenu из архивной сцены: шесть независимых Canvas-макетов.
/// Каждый макет использует Constant Pixel Size и редактируется отдельно в Hierarchy.
/// </summary>
[InitializeOnLoad]
public static class MainMenuResolutionSetup
{
    static MainMenuResolutionSetup()
    {
        EditorApplication.delayCall += CreateMainMenuIfMissing;
    }

    private static void CreateMainMenuIfMissing()
    {
        if (System.IO.File.Exists(ArchivePath) && !System.IO.File.Exists(MainMenuPath))
            CreateSixResolutionLayouts();
    }
    private const string ArchivePath = "Assets/Game/Scenes/Archive/MainMenu_Archive.unity";
    private const string MainMenuPath = "Assets/Game/Scenes/MainMenu.unity";

    private static readonly Vector2Int[] Resolutions =
    {
        new Vector2Int(1024, 768),
        new Vector2Int(1280, 720),
        new Vector2Int(1280, 1024),
        new Vector2Int(1366, 768),
        new Vector2Int(1600, 900),
        new Vector2Int(1920, 1080)
    };

    [MenuItem("My Project/Main Menu/Create 6 Resolution Layouts")]
    public static void CreateSixResolutionLayouts()
    {
        if (!System.IO.File.Exists(ArchivePath))
        {
            EditorUtility.DisplayDialog("Main Menu",
                "Архивная сцена не найдена: " + ArchivePath, "OK");
            return;
        }

        Scene archiveScene = SceneManager.GetSceneByPath(ArchivePath);
        bool openedArchiveHere = !archiveScene.IsValid() || !archiveScene.isLoaded;
        Scene previousActive = SceneManager.GetActiveScene();
        if (openedArchiveHere)
            archiveScene = EditorSceneManager.OpenScene(ArchivePath, OpenSceneMode.Additive);

        Scene newScene = default(Scene);
        try
        {
            Transform sourceCanvas = null;
            GameObject sourceEventSystem = null;
            foreach (GameObject root in archiveScene.GetRootGameObjects())
            {
                if (root.name == "EventSystem") sourceEventSystem = root;
                if (root.name == "MainMenu")
                    sourceCanvas = root.transform.Find("Main Menu Canvas");
            }

            if (sourceCanvas == null)
                throw new InvalidOperationException("В архивной сцене не найден MainMenu/Main Menu Canvas.");

            newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            GameObject menuRoot = new GameObject("MainMenu");
            SceneManager.MoveGameObjectToScene(menuRoot, newScene);
            menuRoot.AddComponent<MainMenuController>();

            GameObject canvasContainer = new GameObject("Main Menu Canvas", typeof(RectTransform));
            canvasContainer.transform.SetParent(menuRoot.transform, false);

            foreach (Vector2Int resolution in Resolutions)
            {
                GameObject layout = UnityEngine.Object.Instantiate(sourceCanvas.gameObject);
                layout.name = "Layout_" + resolution.x + "x" + resolution.y;
                layout.transform.SetParent(null, true);
                SceneManager.MoveGameObjectToScene(layout, newScene);
                layout.transform.SetParent(canvasContainer.transform, false);
                layout.SetActive(resolution.x == 1920 && resolution.y == 1080);

                Canvas canvas = layout.GetComponent<Canvas>();
                if (canvas == null) canvas = layout.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;

                CanvasScaler scaler = layout.GetComponent<CanvasScaler>();
                if (scaler == null) scaler = layout.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                scaler.scaleFactor = 1f;
                scaler.referencePixelsPerUnit = 100f;
                if (layout.GetComponent<GraphicRaycaster>() == null)
                    layout.AddComponent<GraphicRaycaster>();
            }

            if (sourceEventSystem != null)
            {
                GameObject eventSystem = UnityEngine.Object.Instantiate(sourceEventSystem);
                SceneManager.MoveGameObjectToScene(eventSystem, newScene);
            }
            else
            {
                GameObject eventSystem = new GameObject("EventSystem",
                    typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
                eventSystem.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
                SceneManager.MoveGameObjectToScene(eventSystem, newScene);
            }

            EditorSceneManager.SaveScene(newScene, MainMenuPath);
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
                if (scenes[i].path == MainMenuPath)
                    scenes[i] = new EditorBuildSettingsScene(MainMenuPath, true);
            EditorBuildSettings.scenes = scenes;

            AssetDatabase.SaveAssets();
            EditorSceneManager.SetActiveScene(newScene);
            Selection.activeGameObject = canvasContainer;
            EditorUtility.DisplayDialog("Main Menu готово",
                "Создана новая MainMenu с шестью независимыми Canvas-макетами. " +
                "Активен макет 1920×1080. Выбирай Layout_* в Hierarchy и редактируй его отдельно.",
                "OK");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorUtility.DisplayDialog("Ошибка создания Main Menu",
                "Новая сцена не завершена. Подробности смотри в Console.\n" + exception.Message, "OK");
        }
        finally
        {
            if (openedArchiveHere && archiveScene.IsValid() && archiveScene.isLoaded &&
                SceneManager.sceneCount > 1)
                EditorSceneManager.CloseScene(archiveScene, true);
            if (newScene.IsValid() && newScene.isLoaded)
                EditorSceneManager.SetActiveScene(newScene);
            else if (previousActive.IsValid() && previousActive.isLoaded)
                EditorSceneManager.SetActiveScene(previousActive);
        }
    }
}
#endif
