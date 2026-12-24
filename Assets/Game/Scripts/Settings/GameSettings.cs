using UnityEngine;

/// <summary>
/// Пользовательские настройки хранятся отдельно от игровых сохранений.
/// </summary>
public static class GameSettings
{
    private const string LanguageKey = "game.language";
    private const string MasterVolumeKey = "game.masterVolume";

    public static string Language
    {
        get => PlayerPrefs.GetString(LanguageKey, "ru");
        set
        {
            PlayerPrefs.SetString(LanguageKey, value);
            PlayerPrefs.Save();
        }
    }

    public static float MasterVolume
    {
        get => PlayerPrefs.GetFloat(MasterVolumeKey, 1f);
        set
        {
            float clamped = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MasterVolumeKey, clamped);
            AudioListener.volume = clamped;
            PlayerPrefs.Save();
        }
    }

    public static void Apply()
    {
        AudioListener.volume = MasterVolume;
    }
}
