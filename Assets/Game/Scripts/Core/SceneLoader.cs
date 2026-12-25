using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Единая точка переходов. Игровые сцены загружаются асинхронно под экраном
/// загрузки; экран закрывается только после подготовки навигационной сетки.
/// </summary>
public static class SceneLoader
{
    private static SceneLoadingController driver;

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
