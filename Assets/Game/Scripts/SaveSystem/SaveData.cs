using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class SaveInfo
{
    public string saveId;
    public string displayName;
    public string createdUtc;
    public string lastPlayedUtc;
    public float playTimeSeconds;
    public int saveVersion = 1;
    public int currentDay = 1;
}

[Serializable]
public sealed class SaveSection
{
    public string key;
    [TextArea] public string json;
}

/// <summary>
/// Основной контейнер состояния мира. Новые игровые подсистемы добавляют собственные секции,
/// не меняя форматтер и файловую структуру сохранений.
/// </summary>
[Serializable]
public sealed class WorldSaveData
{
    public int saveVersion = 1;
    public string sceneName = "IsometricPrototype";
    public bool hasPlayerPosition;
    public Vector3 playerPosition;
    public Quaternion playerRotation = Quaternion.identity;
    public float playTimeSeconds;
    public List<SaveSection> sections = new List<SaveSection>();

    public void SetSection(string key, string json)
    {
        SaveSection section = sections.Find(item => item.key == key);
        if (section == null)
        {
            section = new SaveSection { key = key };
            sections.Add(section);
        }
        section.json = json;
    }

    public string GetSection(string key)
    {
        SaveSection section = sections.Find(item => item.key == key);
        return section != null ? section.json : null;
    }
}

[Serializable]
internal sealed class SaveInfoWrapper
{
    public SaveInfo info;
}


/// <summary>
/// Контракт подключения будущих игровых подсистем к общему сохранению.
/// Реализация регистрируется в OnEnable и снимается в OnDisable.
/// </summary>
public interface IGameSaveSection
{
    string SaveKey { get; }
    string CaptureJson();
    void RestoreJson(string json);
}
