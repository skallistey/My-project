#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MyProject.Characters;

namespace MyProject.Characters.Editor
{
    /// <summary>Configures the selected scene Player for the imported frame-based sprite animation.</summary>
    public static class CharacterSpriteSetupEditor
    {
        private const string AnimationSetPath =
            "Assets/Game/Characters/Bodies/Male/Animations/Male_Idle_AnimationSet.asset";

        [MenuItem("My Project/Characters/Configure Selected Player For Sprite Animation")]
        private static void ConfigureSelectedPlayer()
        {
            GameObject target = Selection.activeGameObject;
            if (target == null || !target.CompareTag("Player"))
            {
                EditorUtility.DisplayDialog("Character System", "Select the Player GameObject in the open gameplay scene.", "OK");
                return;
            }

            CharacterSpriteAnimationSet animationSet =
                AssetDatabase.LoadAssetAtPath<CharacterSpriteAnimationSet>(AnimationSetPath);
            if (animationSet == null)
            {
                EditorUtility.DisplayDialog(
                    "Character System",
                    "Male_Idle_AnimationSet.asset was not found. Import the Idle and Walk sheets first.",
                    "OK");
                return;
            }

            Undo.RecordObject(target, "Configure Player Sprite Animation");

            CharacterVisualController visual = target.GetComponent<CharacterVisualController>();
            if (visual == null)
                visual = Undo.AddComponent<CharacterVisualController>(target);

            CharacterSpriteAnimationDriver driver = target.GetComponent<CharacterSpriteAnimationDriver>();
            if (driver == null)
                driver = Undo.AddComponent<CharacterSpriteAnimationDriver>(target);

            CharacterAppearanceSaveSection saveSection = target.GetComponent<CharacterAppearanceSaveSection>();
            if (saveSection == null)
                saveSection = Undo.AddComponent<CharacterAppearanceSaveSection>(target);

            driver.SetAnimationSet(animationSet);
            driver.UseAutomaticMovementDetection(true);

            // The existing Player uses a legacy 3D mesh on its root. Hide mesh renderers only;
            // CharacterController, colliders, movement and SpriteRenderers remain untouched.
            MeshRenderer[] legacyRenderers = target.GetComponentsInChildren<MeshRenderer>(true);
            foreach (MeshRenderer renderer in legacyRenderers)
            {
                Undo.RecordObject(renderer, "Disable Legacy Player Mesh Renderer");
                renderer.enabled = false;
                EditorUtility.SetDirty(renderer);
            }

            EditorUtility.SetDirty(target);
            EditorUtility.SetDirty(visual);
            EditorUtility.SetDirty(driver);
            EditorUtility.SetDirty(saveSection);
            EditorSceneManager.MarkSceneDirty(target.scene);

            EditorUtility.DisplayDialog(
                "Character System",
                "Player configured. Idle and Walk animation data assigned, automatic movement detection enabled, and legacy 3D mesh renderers disabled. Movement and collision components were not changed.",
                "OK");
        }

        [MenuItem("My Project/Characters/Configure Selected Player For Sprite Animation", true)]
        private static bool ValidateConfigureSelectedPlayer()
        {
            return Selection.activeGameObject != null &&
                   Selection.activeGameObject.CompareTag("Player");
        }
    }
}
#endif
