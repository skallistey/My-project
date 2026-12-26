using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Файловые сохранения в Application.persistentDataPath/Saves.
/// Настройки пользователя сюда не попадают.
/// </summary>
public static class SaveManager
{
    private const int CurrentSaveVersion = 1;
    public const int MaxSaveNameLength = 24;
    private const string InfoFileName = "SaveInfo.json";
    private const string WorldFileName = "WorldData.json";

    private static WorldSaveData pendingLoad;
    private static string activeSaveId;
    private const string LastSuccessfulSaveKey = "game.lastSuccessfulSaveUtc";
    private const string AutosaveIndexKey = "game.autosaveIndex";

    public static double SecondsSinceLastSave
    {
        get
        {
            string value = PlayerPrefs.GetString(LastSuccessfulSaveKey, string.Empty);
            if (!DateTime.TryParse(value, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime savedAt))
                return double.MaxValue;
            return Math.Max(0d, (DateTime.UtcNow - savedAt.ToUniversalTime()).TotalSeconds);
        }
    }

    private static void MarkSuccessfulSave()
    {
        PlayerPrefs.SetString(LastSuccessfulSaveKey, DateTime.UtcNow.ToString("o"));
        PlayerPrefs.Save();
    }
    private static readonly List<IGameSaveSection> SaveSections = new List<IGameSaveSection>();

    public static void RegisterSection(IGameSaveSection section)
    {
        if (section != null && !SaveSections.Contains(section))
            SaveSections.Add(section);
    }

    public static void UnregisterSection(IGameSaveSection section)
    {
        if (section != null)
            SaveSections.Remove(section);
    }

    public static string ActiveSaveId => activeSaveId;
    public static string SavesDirectory => Path.Combine(Application.persistentDataPath, "Saves");

    static SaveManager()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    public static List<SaveInfo> GetSaveSlots()
    {
        Directory.CreateDirectory(SavesDirectory);
        List<SaveInfo> result = new List<SaveInfo>();

        foreach (string directory in Directory.GetDirectories(SavesDirectory))
        {
            string path = Path.Combine(directory, InfoFileName);
            if (!File.Exists(path))
                continue;

            try
            {
                SaveInfoWrapper wrapper = JsonUtility.FromJson<SaveInfoWrapper>(File.ReadAllText(path));
                if (wrapper != null && wrapper.info != null)
                    result.Add(wrapper.info);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Не удалось прочитать описание сохранения: " + path + ". " + exception.Message);
            }
        }

        result.Sort((a, b) => string.CompareOrdinal(b.lastPlayedUtc, a.lastPlayedUtc));
        return result;
    }

    public static string CreateNewSave(string displayName = null)
    {
        if (!string.IsNullOrWhiteSpace(displayName))
        {
            displayName = displayName.Trim();
            if (displayName.Length > MaxSaveNameLength)
                displayName = displayName.Substring(0, MaxSaveNameLength);
        }

        string id = "Save_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
        string directory = GetSlotDirectory(id);
        Directory.CreateDirectory(directory);

        DateTime now = DateTime.UtcNow;
        SaveInfo info = new SaveInfo
        {
            saveId = id,
            displayName = string.IsNullOrWhiteSpace(displayName) ? LocalizationManager.Get("SAVE_SLOT_NAME").Replace("{0}", (GetSaveSlots().Count + 1).ToString()) : displayName,
            createdUtc = now.ToString("o"),
            lastPlayedUtc = now.ToString("o"),
            saveVersion = CurrentSaveVersion,
            currentDay = 1
        };

        WorldSaveData world = CaptureCurrentWorld();
        world.sceneName = "IsometricWorld";
        WriteJsonAtomic(Path.Combine(directory, InfoFileName), JsonUtility.ToJson(new SaveInfoWrapper { info = info }, true));
        WriteJsonAtomic(Path.Combine(directory, WorldFileName), JsonUtility.ToJson(world, true));
        activeSaveId = id;
        MarkSuccessfulSave();
        return id;
    }

    public static bool LoadSave(string saveId)
    {
        string worldPath = Path.Combine(GetSlotDirectory(saveId), WorldFileName);
        if (!File.Exists(worldPath))
            return false;

        try
        {
            WorldSaveData data = JsonUtility.FromJson<WorldSaveData>(File.ReadAllText(worldPath));
            if (data == null || data.saveVersion > CurrentSaveVersion || string.IsNullOrEmpty(data.sceneName))
                return false;

            // Legacy saves created before IsometricWorld existed should open the current world.
            if (data.sceneName == "IsometricPrototype")
                data.sceneName = "IsometricWorld";

            pendingLoad = data;
            activeSaveId = saveId;
            MarkSuccessfulSave();
            UpdateLastPlayed(saveId);
            SceneLoader.Load(data.sceneName);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("Ошибка загрузки сохранения " + saveId + ": " + exception);
            pendingLoad = null;
            return false;
        }
    }

    public static bool SaveCurrentGame()
    {
        if (string.IsNullOrEmpty(activeSaveId))
            return false;

        try
        {
            string directory = GetSlotDirectory(activeSaveId);
            Directory.CreateDirectory(directory);
            WorldSaveData world = CaptureCurrentWorld();
            WriteJsonAtomic(Path.Combine(directory, WorldFileName), JsonUtility.ToJson(world, true));

            string infoPath = Path.Combine(directory, InfoFileName);
            SaveInfoWrapper wrapper = JsonUtility.FromJson<SaveInfoWrapper>(File.ReadAllText(infoPath));
            wrapper.info.lastPlayedUtc = DateTime.UtcNow.ToString("o");
            wrapper.info.playTimeSeconds = world.playTimeSeconds;
            WriteJsonAtomic(infoPath, JsonUtility.ToJson(wrapper, true));
            MarkSuccessfulSave();
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("Не удалось сохранить игру: " + exception);
            return false;
        }
    }

    /// <summary>Writes into a bounded rotating set of autosave slots without changing the active manual slot.</summary>
    public static bool CreateAutoSave()
    {
        int count = GameSettings.AutosaveCount;
        int index = Mathf.Clamp(PlayerPrefs.GetInt(AutosaveIndexKey, 0), 0, count - 1);
        string id = "AutoSave_" + (index + 1).ToString("00");
        string directory = GetSlotDirectory(id);
        try
        {
            Directory.CreateDirectory(directory);
            DateTime now = DateTime.UtcNow;
            string infoPath = Path.Combine(directory, InfoFileName);
            SaveInfo info = null;
            if (File.Exists(infoPath))
            {
                SaveInfoWrapper previous = JsonUtility.FromJson<SaveInfoWrapper>(File.ReadAllText(infoPath));
                if (previous != null) info = previous.info;
            }
            if (info == null)
                info = new SaveInfo { saveId = id, createdUtc = now.ToString("o"), saveVersion = CurrentSaveVersion };
            info.saveId = id;
            info.displayName = LocalizationManager.Get("AUTOSAVE_SLOT_NAME").Replace("{0}", (index + 1).ToString());
            info.lastPlayedUtc = now.ToString("o");
            info.playTimeSeconds = Time.timeSinceLevelLoad;
            info.saveVersion = CurrentSaveVersion;
            WorldSaveData world = CaptureCurrentWorld();
            world.sceneName = SceneManager.GetActiveScene().name;
            WriteJsonAtomic(infoPath, JsonUtility.ToJson(new SaveInfoWrapper { info = info }, true));
            WriteJsonAtomic(Path.Combine(directory, WorldFileName), JsonUtility.ToJson(world, true));

            // Remove slots above the newly configured limit.
            for (int i = count + 1; i <= 20; i++)
            {
                string obsolete = GetSlotDirectory("AutoSave_" + i.ToString("00"));
                if (Directory.Exists(obsolete)) Directory.Delete(obsolete, true);
            }
            PlayerPrefs.SetInt(AutosaveIndexKey, (index + 1) % count);
            PlayerPrefs.Save();
            MarkSuccessfulSave();
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("Автосохранение не удалось: " + exception);
            return false;
        }
    }

    public static bool DeleteSave(string saveId)
    {
        if (string.IsNullOrWhiteSpace(saveId) || saveId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return false;

        string directory = GetSlotDirectory(saveId);
        if (!Directory.Exists(directory))
            return false;

        try
        {
            Directory.Delete(directory, true);
            if (activeSaveId == saveId)
                activeSaveId = null;
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("Не удалось удалить сохранение: " + exception);
            return false;
        }
    }

    private static WorldSaveData CaptureCurrentWorld()
    {
        WorldSaveData data = new WorldSaveData
        {
            sceneName = SceneManager.GetActiveScene().name,
            playTimeSeconds = Time.timeSinceLevelLoad
        };

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            data.hasPlayerPosition = true;
            data.playerPosition = player.transform.position;
            data.playerRotation = player.transform.rotation;
        }

        foreach (IGameSaveSection section in SaveSections)
        {
            if (section == null || string.IsNullOrWhiteSpace(section.SaveKey))
                continue;
            try { data.SetSection(section.SaveKey, section.CaptureJson()); }
            catch (Exception exception) { Debug.LogError("Не удалось сохранить секцию " + section.SaveKey + ": " + exception); }
        }

        return data;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (pendingLoad == null)
            return;

        WorldSaveData data = pendingLoad;
        pendingLoad = null;

        if (data.hasPlayerPosition)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                CharacterController controller = player.GetComponent<CharacterController>();
                if (controller != null) controller.enabled = false;
                player.transform.SetPositionAndRotation(data.playerPosition, data.playerRotation);
                if (controller != null) controller.enabled = true;
            }
        }

        foreach (IGameSaveSection section in SaveSections)
        {
            if (section == null) continue;
            string json = data.GetSection(section.SaveKey);
            if (json == null) continue;
            try { section.RestoreJson(json); }
            catch (Exception exception) { Debug.LogError("Не удалось загрузить секцию " + section.SaveKey + ": " + exception); }
        }
    }

    private static void UpdateLastPlayed(string saveId)
    {
        string path = Path.Combine(GetSlotDirectory(saveId), InfoFileName);
        SaveInfoWrapper wrapper = JsonUtility.FromJson<SaveInfoWrapper>(File.ReadAllText(path));
        wrapper.info.lastPlayedUtc = DateTime.UtcNow.ToString("o");
        WriteJsonAtomic(path, JsonUtility.ToJson(wrapper, true));
    }

    private static string GetSlotDirectory(string saveId)
    {
        if (string.IsNullOrWhiteSpace(saveId) || saveId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("Invalid save identifier.", nameof(saveId));
        return Path.Combine(SavesDirectory, saveId);
    }

    private static void WriteJsonAtomic(string path, string contents)
    {
        string temporaryPath = path + ".tmp";
        File.WriteAllText(temporaryPath, contents);
        if (File.Exists(path))
        {
            string backupPath = path + ".bak";
            try
            {
                if (File.Exists(backupPath)) File.Delete(backupPath);
                File.Replace(temporaryPath, path, backupPath);
                if (File.Exists(backupPath)) File.Delete(backupPath);
            }
            catch (PlatformNotSupportedException)
            {
                File.Delete(path);
                File.Move(temporaryPath, path);
            }
        }
        else
        {
            File.Move(temporaryPath, path);
        }
    }
}
