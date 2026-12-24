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
/// JSON localization system.
/// Main tables: Resources/Localization/{ru,uk,en}.json
/// Optional domain tables: Resources/Localization/{language}/{Domain}.json
/// All tables use the same LocalizationFile JSON structure.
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

    /// <summary>
    /// Returns a localized string. Optional arguments replace {0}, {1}, etc.
    /// Example: Get("QUEST_PROGRESS", 3, 5).
    /// </summary>
    public static string Get(string key, params object[] args)
    {
        if (loadedLanguage != GameSettings.Language)
            LoadLanguage(GameSettings.Language);

        if (string.IsNullOrEmpty(key))
            return GetMissingText();

        if (!Texts.TryGetValue(key, out string value))
        {
            Debug.LogWarning("Missing localization entry: " + key + " (" + GameSettings.Language + ")");
            return GetMissingText();
        }

        if (args == null || args.Length == 0)
            return value;

        try
        {
            return string.Format(value, args);
        }
        catch (FormatException exception)
        {
            Debug.LogWarning("Invalid localization format for key '" + key + "': " + exception.Message);
            return value;
        }
    }

    public static void LoadLanguage(string language)
    {
        Texts.Clear();

        // Keep the original flat file as the required base table for each language.
        TextAsset baseAsset = Resources.Load<TextAsset>("Localization/" + language);
        if (baseAsset == null && language != "en")
            baseAsset = Resources.Load<TextAsset>("Localization/en");

        if (baseAsset != null)
            AddEntries(baseAsset, "Localization/" + language + ".json");

        // Optional domain tables are loaded from Localization/{language}/.
        // Examples: Quests.json, Dialogues.json, Items.json and Plants.json.
        TextAsset[] domainAssets = Resources.LoadAll<TextAsset>("Localization/" + language);
        foreach (TextAsset asset in domainAssets)
        {
            if (asset == null || asset == baseAsset)
                continue;

            AddEntries(asset, asset.name);
        }

        loadedLanguage = language;
    }

    private static void AddEntries(TextAsset asset, string sourceName)
    {
        LocalizationFile file = JsonUtility.FromJson<LocalizationFile>(asset.text);
        if (file == null || file.entries == null)
        {
            Debug.LogWarning("Invalid localization file: " + sourceName);
            return;
        }

        foreach (LocalizationEntry entry in file.entries)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.key))
                continue;

            if (Texts.ContainsKey(entry.key))
            {
                Debug.LogWarning("Duplicate localization key '" + entry.key + "' in " + sourceName + ". The first value is kept.");
                continue;
            }

            Texts.Add(entry.key, entry.value ?? string.Empty);
        }
    }

    private static string GetMissingText()
    {
        switch (GameSettings.Language)
        {
            case "uk": return "Текст ще не перекладено";
            case "en": return "Text not yet translated";
            default: return "Текст ещё не переведён";
        }
    }
}
