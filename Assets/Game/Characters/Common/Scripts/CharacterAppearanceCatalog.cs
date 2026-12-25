using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyProject.Characters
{
    [Serializable]
    public sealed class CharacterAppearanceOption
    {
        [Tooltip("Stable ID stored in save files. Never use a localized display name here.")]
        public string id;
        public CharacterAppearanceSlot slot;
        public CharacterBodyType bodyType;
        public bool supportsBothBodyTypes = true;
        public Sprite sprite;
        public Color tint = Color.white;
        public string localizationKey;
        public bool isDefault;
    }

    /// <summary>Data-only catalog. Add new appearance items without changing player code.</summary>
    [CreateAssetMenu(menuName = "My Project/Characters/Appearance Catalog", fileName = "CharacterAppearanceCatalog")]
    public sealed class CharacterAppearanceCatalog : ScriptableObject
    {
        [SerializeField] private List<CharacterAppearanceOption> options = new List<CharacterAppearanceOption>();
        public IReadOnlyList<CharacterAppearanceOption> Options => options;

        public CharacterAppearanceOption Find(CharacterAppearanceSlot slot, string id, CharacterBodyType bodyType)
        {
            if (string.IsNullOrWhiteSpace(id)) return FindDefault(slot, bodyType);
            for (int i = 0; i < options.Count; i++)
            {
                CharacterAppearanceOption option = options[i];
                if (option == null || option.slot != slot || option.id != id) continue;
                if (option.supportsBothBodyTypes || option.bodyType == bodyType) return option;
            }
            return FindDefault(slot, bodyType);
        }

        public CharacterAppearanceOption FindDefault(CharacterAppearanceSlot slot, CharacterBodyType bodyType)
        {
            for (int i = 0; i < options.Count; i++)
            {
                CharacterAppearanceOption option = options[i];
                if (option == null || option.slot != slot || !option.isDefault) continue;
                if (option.supportsBothBodyTypes || option.bodyType == bodyType) return option;
            }
            return null;
        }

        private void OnValidate()
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (CharacterAppearanceOption option in options)
            {
                if (option == null || string.IsNullOrWhiteSpace(option.id)) continue;
                string key = option.slot + ":" + option.id;
                if (!ids.Add(key))
                    Debug.LogError("Duplicate character appearance ID: " + key, this);
            }
        }
    }
}