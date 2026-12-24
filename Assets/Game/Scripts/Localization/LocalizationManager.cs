using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class LocalizationEntry
{
    public string key;
    [TextArea] public string value;
}

[Serializable]
public sealed class LocalizationFile
{
    public string language;
    public List<LocalizationEntry> entries = new List<LocalizationEntry>();
}

/// <summary>
/// Простая локализация на JSON-таблицах. Новые языки добавляются без изменения игровых скриптов.
/// Таблицы размещаются в Resources/Localization/{ru,uk,en}.json.
/// </summary>
public static class LocalizationManager
{
    public static event Action LanguageChanged;

    private static readonly Dictionary<string, string> Texts = new Dictionary<string, string>();
    private static string loadedLanguage;

    public static string CurrentLanguage => GameSettings.Language;

    public static void SetLanguage(string language)
    {
        if (language != "ru" && language != "uk" && language != "en")
            language = "ru";

        if (GameSettings.Language == language && loadedLanguage == language)
            return;

        GameSettings.Language = language;
        LoadLanguage(language);
        LanguageChanged?.Invoke();
    }

    public static string Get(string key)
    {
        if (loadedLanguage != GameSettings.Language)
            LoadLanguage(GameSettings.Language);

        if (Texts.TryGetValue(key, out string value))
            return value;

        Debug.LogWarning("Missing localization entry: " + key + " (" + GameSettings.Language + ")");
        switch (GameSettings.Language)
        {
            case "uk": return "Текст ще не перекладено";
            case "en": return "Text not yet translated";
            default: return "Текст ещё не переведён";
        }
    }

    public static void LoadLanguage(string language)
    {
        Texts.Clear();
        TextAsset asset = Resources.Load<TextAsset>("Localization/" + language);

        if (asset == null && language != "en")
            asset = Resources.Load<TextAsset>("Localization/en");

        if (asset != null)
        {
            LocalizationFile file = JsonUtility.FromJson<LocalizationFile>(asset.text);
            if (file != null && file.entries != null)
            {
                foreach (LocalizationEntry entry in file.entries)
                {
                    if (entry != null && !string.IsNullOrEmpty(entry.key))
                        Texts[entry.key] = entry.value ?? string.Empty;
                }
            }
        }

        loadedLanguage = language;
    }
}
