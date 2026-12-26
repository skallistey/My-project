using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Единая точка переходов. Игровые сцены загружаются асинхронно под экраном
/// загрузки; экран закрывается только после подготовки навигационной сетки.
/// </summary>
public static class SceneLoader
{
    private static SceneLoadingController driver;
    private static string pendingLocationSpawnId;

    public static void Load(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            throw new System.ArgumentException("Scene name cannot be empty.", nameof(sceneName));

        if (sceneName == "MainMenu")
        {
            SceneManager.LoadScene(sceneName);
            return;
        }

        if (driver != null)
            return;

        GameObject host = new GameObject("Scene Loading Controller");
        Object.DontDestroyOnLoad(host);
        driver = host.AddComponent<SceneLoadingController>();
        driver.Begin(sceneName);
    }

    public static void LoadLocation(string sceneName, string spawnId)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            throw new System.ArgumentException("Scene name cannot be empty.", nameof(sceneName));
        if (string.IsNullOrWhiteSpace(spawnId))
            throw new System.ArgumentException("Spawn ID cannot be empty.", nameof(spawnId));

        if (driver != null)
            return;

        pendingLocationSpawnId = spawnId;
        Load(sceneName);
    }

    public static void ApplyPendingLocationSpawn(GameObject player)
    {
        if (player == null || string.IsNullOrEmpty(pendingLocationSpawnId))
            return;

        string requestedId = pendingLocationSpawnId;
        LocationSpawnPoint[] spawnPoints = Object.FindObjectsByType<LocationSpawnPoint>();
        foreach (LocationSpawnPoint spawnPoint in spawnPoints)
        {
            if (spawnPoint == null || spawnPoint.SpawnId != requestedId)
                continue;

            CharacterController characterController = player.GetComponent<CharacterController>();
            if (characterController != null)
                characterController.enabled = false;

            player.transform.SetPositionAndRotation(
                spawnPoint.SpawnTransform.position,
                spawnPoint.SpawnTransform.rotation);

            if (characterController != null)
                characterController.enabled = true;

            Physics.SyncTransforms();
            pendingLocationSpawnId = null;
            return;
        }

        // Keep the request so a later retry can still apply it. The player calls
        // this from Start, after all active scene objects have completed Awake.
        Debug.LogError($"Location spawn point '{requestedId}' was not found in scene '{SceneManager.GetActiveScene().name}'. The pending spawn request was kept.", player);
    }

    public static void LoadMainMenu()
    {
        Load("MainMenu");
    }

    public static void ReportWorldPreparation(float progress)
    {
        if (driver != null)
            driver.SetProgress(Mathf.Lerp(0.78f, 0.98f, Mathf.Clamp01(progress)));
    }

    public static void NotifyWorldReady()
    {
        if (driver != null)
            driver.Finish();
    }

    public static void ClearDriver()
    {
        driver = null;
    }
}
