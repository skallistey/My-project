using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Пользовательские настройки хранятся отдельно от игровых сохранений.
/// </summary>
public static class GameSettings
{
    private const string LanguageKey = "game.language";
    private const string MasterVolumeKey = "game.masterVolume";
    private const string MusicVolumeKey = "settings.musicVolume";
    private const string EffectsVolumeKey = "settings.effectsVolume";
    private const string AutosaveIntervalKey = "settings.autosaveIntervalMinutes";
    private const string AutosaveCountKey = "settings.autosaveCount";

    public static int AutosaveIntervalMinutes
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(AutosaveIntervalKey, 5), 1, 1440);
        set { PlayerPrefs.SetInt(AutosaveIntervalKey, Mathf.Clamp(value, 1, 1440)); PlayerPrefs.Save(); }
    }

    public static int AutosaveCount
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(AutosaveCountKey, 3), 1, 20);
        set { PlayerPrefs.SetInt(AutosaveCountKey, Mathf.Clamp(value, 1, 20)); PlayerPrefs.Save(); }
    }

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(MusicVolumeKey, 1f);
        set { PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    public static float EffectsVolume
    {
        get => PlayerPrefs.GetFloat(EffectsVolumeKey, 1f);
        set { PlayerPrefs.SetFloat(EffectsVolumeKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    public static bool MusicEnabled
    {
        get => PlayerPrefs.GetInt("settings.musicEnabled", 1) == 1;
        set { PlayerPrefs.SetInt("settings.musicEnabled", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static bool EffectsEnabled
    {
        get => PlayerPrefs.GetInt("settings.effectsEnabled", 1) == 1;
        set { PlayerPrefs.SetInt("settings.effectsEnabled", value ? 1 : 0); PlayerPrefs.Save(); }
    }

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
        int width = PlayerPrefs.GetInt("settings.resolutionWidth", 1920);
        int height = PlayerPrefs.GetInt("settings.resolutionHeight", 1080);
        bool supported = (width == 1024 && height == 768) ||
            (width == 1280 && height == 720) || (width == 1280 && height == 1024) ||
            (width == 1366 && height == 768) || (width == 1600 && height == 900) ||
            (width == 1920 && height == 1080);
        if (!supported) { width = 1920; height = 1080; }
        int displayMode = PlayerPrefs.GetInt("settings.displayMode", Screen.fullScreen ? 0 : 1);
        Screen.fullScreenMode = displayMode == 2 ? FullScreenMode.FullScreenWindow :
            displayMode == 1 ? FullScreenMode.Windowed : FullScreenMode.ExclusiveFullScreen;
        Screen.SetResolution(width, height, displayMode != 1);
        QualitySettings.vSyncCount = PlayerPrefs.GetInt("settings.vsync", QualitySettings.vSyncCount > 0 ? 1 : 0);
        int quality = PlayerPrefs.GetInt("settings.quality", QualitySettings.GetQualityLevel());
        if (QualitySettings.names.Length > 0)
            QualitySettings.SetQualityLevel(Mathf.Clamp(quality, 0, QualitySettings.names.Length - 1));
        AudioCategorySettings.MusicVolume = MusicVolume;
        AudioCategorySettings.EffectsVolume = EffectsVolume;
        AudioCategorySettings.MusicEnabled = MusicEnabled;
        AudioCategorySettings.EffectsEnabled = EffectsEnabled;
        AudioCategorySettings.ApplyAll();
        ScreenBrightnessOverlay.SetBrightness(PlayerPrefs.GetFloat("settings.brightness", 1f));
    }
}

public static class AudioCategorySettings
{
    private static readonly List<AudioSource> MusicSources = new List<AudioSource>();
    private static readonly List<AudioSource> EffectSources = new List<AudioSource>();

    public static float MusicVolume { get; set; } = 1f;
    public static float EffectsVolume { get; set; } = 1f;
    public static bool MusicEnabled { get; set; } = true;
    public static bool EffectsEnabled { get; set; } = true;

    public static void Register(AudioSource source, bool isMusic)
    {
        if (source == null) return;
        List<AudioSource> list = isMusic ? MusicSources : EffectSources;
        if (!list.Contains(source)) list.Add(source);
        ApplyTo(source, isMusic);
    }

    public static void ApplyTo(AudioSource source, bool isMusic)
    {
        if (source == null) return;
        source.volume = isMusic
            ? (MusicEnabled ? MusicVolume : 0f)
            : (EffectsEnabled ? EffectsVolume : 0f);
    }

    public static void ApplyAll()
    {
        for (int i = MusicSources.Count - 1; i >= 0; i--)
        {
            if (MusicSources[i] == null) MusicSources.RemoveAt(i);
            else ApplyTo(MusicSources[i], true);
        }
        for (int i = EffectSources.Count - 1; i >= 0; i--)
        {
            if (EffectSources[i] == null) EffectSources.RemoveAt(i);
            else ApplyTo(EffectSources[i], false);
        }
    }
}

public sealed class ScreenBrightnessOverlay : MonoBehaviour
{
    private static ScreenBrightnessOverlay instance;
    private UnityEngine.UI.Image overlay;

    public static void SetBrightness(float brightness)
    {
        if (instance == null)
        {
            GameObject root = new GameObject("Screen Brightness Overlay");
            instance = root.AddComponent<ScreenBrightnessOverlay>();
            DontDestroyOnLoad(root);
        }
        if (instance.overlay != null)
            instance.overlay.color = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(brightness));
        else
            instance.pendingBrightness = Mathf.Clamp01(brightness);
    }

    private float pendingBrightness = 1f;

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        GameObject canvasObject = new GameObject("Brightness Canvas", typeof(RectTransform), typeof(Canvas));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1;
        GameObject imageObject = new GameObject("Brightness", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        imageObject.transform.SetParent(canvasObject.transform, false);
        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        overlay = imageObject.GetComponent<UnityEngine.UI.Image>();
        overlay.raycastTarget = false;
        overlay.color = new Color(0f, 0f, 0f, 1f - pendingBrightness);
    }
}
