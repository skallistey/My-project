#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using MyProject.Characters;

namespace MyProject.Characters.Editor
{
    /// <summary>One-click setup for the visual-only character adapter on the selected Player.</summary>
    public static class CharacterRigSetupEditor
    {
        [MenuItem("My Project/Characters/Attach Visual Rig To Selected Player")]
        private static void AttachToSelectedPlayer()
        {
            GameObject target = Selection.activeGameObject;
            if (target == null)
            {
                EditorUtility.DisplayDialog("Character System", "Select the existing Player GameObject first.", "OK");
                return;
            }

            Undo.RecordObject(target, "Attach Character Visual Rig");
            if (target.GetComponent<CharacterVisualController>() == null)
                Undo.AddComponent<CharacterVisualController>(target);
            if (target.GetComponent<CharacterAppearanceSaveSection>() == null)
                Undo.AddComponent<CharacterAppearanceSaveSection>(target);

            EditorUtility.SetDirty(target);
            EditorUtility.DisplayDialog(
                "Character System",
                "Visual-only character adapter attached. Existing movement components were not modified. The CharacterVisualRoot and shared bone hierarchy are created when the Player starts.",
                "OK");
        }

        [MenuItem("My Project/Characters/Attach Visual Rig To Selected Player", true)]
        private static bool ValidateAttach()
        {
            return Selection.activeGameObject != null &&
                   Selection.activeGameObject.CompareTag("Player");
        }
    }
}
#endif