using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
internal static class EnsureGameplaySceneInActiveBuildProfile
{
    private const string GameplayScenePath = "Assets/Game/Scenes/IsometricPrototype.unity";

    static EnsureGameplaySceneInActiveBuildProfile()
    {
        EditorApplication.delayCall += EnsureSceneIsIncluded;
    }

    [MenuItem("My Project/Build Settings/Repair Gameplay Scene List")]
    private static void EnsureSceneIsIncluded()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += EnsureSceneIsIncluded;
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GameplayScenePath) == null)
        {
            Debug.LogError("[My Project] Gameplay scene was not found: " + GameplayScenePath);
            return;
        }

        var currentScenes = EditorBuildSettings.scenes;
        foreach (var scene in currentScenes)
        {
            if (scene != null && scene.path == GameplayScenePath && scene.enabled)
                return;
        }

        var updatedScenes = new List<EditorBuildSettingsScene>(currentScenes ?? new EditorBuildSettingsScene[0]);
        var existingIndex = updatedScenes.FindIndex(scene => scene != null && scene.path == GameplayScenePath);
        if (existingIndex >= 0)
        {
            updatedScenes[existingIndex] = new EditorBuildSettingsScene(GameplayScenePath, true);
        }
        else
        {
            updatedScenes.Add(new EditorBuildSettingsScene(GameplayScenePath, true));
        }

        // This API targets the active Build Profile's scene list when it overrides
        // global scenes, otherwise it updates the shared scene list.
        EditorBuildSettings.scenes = updatedScenes.ToArray();
        Debug.Log("[My Project] Added IsometricPrototype to the active build scene list.");
    }
}
