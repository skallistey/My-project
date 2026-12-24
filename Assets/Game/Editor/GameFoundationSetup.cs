#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

/// <summary>
/// Одноразовая настройка стартовой сцены и Build Settings.
/// Существующие сцены и их содержимое не изменяются.
/// </summary>
public static class GameFoundationSetup
{
    private const string MenuScenePath = "Assets/Game/Scenes/MainMenu.unity";
    private const string MenuSceneName = "MainMenu";
    private const string MenuSceneGuid = "f2a8c1d46e7b4a9f9c3d5e1a7b8c2d40";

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

        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        EditorSceneManager.SaveScene(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene(), MenuScenePath);
        AddMenuSceneToBuildSettings();

        EditorUtility.DisplayDialog(
            "Main Menu created",
            "MainMenu scene was created and placed first in Build Settings. Existing scenes were preserved.",
            "OK");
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
