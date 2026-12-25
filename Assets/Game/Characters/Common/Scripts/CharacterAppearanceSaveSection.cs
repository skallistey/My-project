using UnityEngine;

namespace MyProject.Characters
{
    /// <summary>Stores only stable appearance IDs in the existing extensible save-section system.</summary>
    [DisallowMultipleComponent]
    public sealed class CharacterAppearanceSaveSection : MonoBehaviour, IGameSaveSection
    {
        private const string SectionKey = "character.appearance.v1";
        [SerializeField] private CharacterVisualController character;

        public string SaveKey => SectionKey;

        private void Awake()
        {
            if (character == null) character = GetComponent<CharacterVisualController>();
        }

        private void OnEnable() { SaveManager.RegisterSection(this); }
        private void OnDisable() { SaveManager.UnregisterSection(this); }

        public string CaptureJson()
        {
            if (character == null) character = GetComponent<CharacterVisualController>();
            CharacterAppearanceData data = character != null ? character.Appearance : new CharacterAppearanceData();
            return JsonUtility.ToJson(data);
        }

        public void RestoreJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;
            if (character == null) character = GetComponent<CharacterVisualController>();
            if (character == null) return;

            CharacterAppearanceData data = JsonUtility.FromJson<CharacterAppearanceData>(json);
            if (data == null) data = new CharacterAppearanceData();
            character.ApplyAppearance(data);
        }
    }
}