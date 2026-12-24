using UnityEngine.SceneManagement;

/// <summary>
/// Единая точка переходов между сценами.
/// </summary>
public static class SceneLoader
{
    public static void Load(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            throw new System.ArgumentException("Scene name cannot be empty.", nameof(sceneName));

        SceneManager.LoadScene(sceneName);
    }

    public static void LoadMainMenu()
    {
        Load("MainMenu");
    }
}
