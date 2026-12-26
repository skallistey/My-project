using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ensures IsometricWorld contains a persistent, editable SpawnPoint object.
/// </summary>
[InitializeOnLoad]
internal static class PlayerSpawnPointSceneInstaller
{
    private const string TargetScenePath = "Assets/Game/Scenes/IsometricWorld.unity";

    static PlayerSpawnPointSceneInstaller()
    {
        EditorSceneManager.sceneOpened += OnSceneOpened;
        EditorApplication.delayCall += InstallIfTargetSceneIsAlreadyOpen;
    }

    private static void InstallIfTargetSceneIsAlreadyOpen()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.IsValid() && scene.path == TargetScenePath)
            Install(scene);
    }

    private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        if (scene.IsValid() && scene.path == TargetScenePath)
            EditorApplication.delayCall += () => Install(scene);
    }

    private static void Install(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded || scene.path != TargetScenePath)
            return;

        GameObject spawnObject = GameObject.Find("SpawnPoint");
        bool changed = false;

        if (spawnObject == null)
        {
            spawnObject = new GameObject("SpawnPoint");
            Undo.RegisterCreatedObjectUndo(spawnObject, "Create Player SpawnPoint");
            changed = true;
        }

        PlayerSpawnPoint spawnPoint = spawnObject.GetComponent<PlayerSpawnPoint>();
        if (spawnPoint == null)
        {
            spawnPoint = Undo.AddComponent<PlayerSpawnPoint>(spawnObject);
            changed = true;
        }

        if (changed && spawnObject.transform.position == Vector3.zero)
            spawnPoint.PlaceAtInitialTileCenter();

        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
