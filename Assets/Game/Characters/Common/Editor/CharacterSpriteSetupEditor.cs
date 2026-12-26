#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using MyProject.Characters;

namespace MyProject.Characters.Editor
{
    /// <summary>Attaches the sprite-only visual adapter and appearance save section to the selected Player.</summary>
    public static class CharacterSpriteSetupEditor
    {
        [MenuItem("My Project/Characters/Attach Sprite Visuals To Selected Player")]
        private static void AttachToSelectedPlayer()
        {
            GameObject target = Selection.activeGameObject;
            if (target == null)
            {
                EditorUtility.DisplayDialog("Character System", "Select the existing Player GameObject first.", "OK");
                return;
            }

            Undo.RecordObject(target, "Attach Character Sprite Visuals");
            if (target.GetComponent<CharacterVisualController>() == null)
                Undo.AddComponent<CharacterVisualController>(target);
            if (target.GetComponent<CharacterSpriteAnimationDriver>() == null)
                Undo.AddComponent<CharacterSpriteAnimationDriver>(target);
            if (target.GetComponent<CharacterAppearanceSaveSection>() == null)
                Undo.AddComponent<CharacterAppearanceSaveSection>(target);

            EditorUtility.SetDirty(target);
            EditorUtility.DisplayDialog(
                "Character System",
                "Sprite visual controller, frame-animation driver and appearance save section attached. CharacterVisualRoot is created at runtime. Existing movement and collision components are not modified.",
                "OK");
        }

        [MenuItem("My Project/Characters/Attach Sprite Visuals To Selected Player", true)]
        private static bool ValidateAttach()
        {
            return Selection.activeGameObject != null &&
                   Selection.activeGameObject.CompareTag("Player");
        }
    }
}
#endif