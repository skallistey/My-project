#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;

namespace MyProject.Characters.Editor
{
    /// <summary>
    /// Validates appearance catalog sprites before they are used with Sprite Skin.
    /// It does not generate or modify sprite rigs.
    /// </summary>
    public static class CharacterAppearanceRigValidator
    {
        [MenuItem("My Project/Characters/Validate Selected Appearance Catalog")]
        private static void ValidateSelectedCatalog()
        {
            CharacterAppearanceCatalog catalog = Selection.activeObject as CharacterAppearanceCatalog;
            if (catalog == null)
            {
                EditorUtility.DisplayDialog(
                    "Character Rig Validation",
                    "Select a CharacterAppearanceCatalog asset in the Project window first.",
                    "OK");
                return;
            }

            int errors = 0;
            int warnings = 0;
            int checkedSprites = 0;
            HashSet<string> ids = new HashSet<string>();

            IReadOnlyList<CharacterAppearanceOption> options = catalog.Options;
            for (int i = 0; i < options.Count; i++)
            {
                CharacterAppearanceOption option = options[i];
                string label = "Option #" + (i + 1);

                if (option == null)
                {
                    Debug.LogError("[Character Rig] " + label + " is null.", catalog);
                    errors++;
                    continue;
                }

                label = string.IsNullOrWhiteSpace(option.id) ? label : option.slot + "/" + option.id;
                if (string.IsNullOrWhiteSpace(option.id))
                {
                    Debug.LogError("[Character Rig] " + label + ": stable ID is empty.", catalog);
                    errors++;
                }
                else if (!ids.Add(option.slot + ":" + option.id))
                {
                    Debug.LogError("[Character Rig] " + label + ": duplicate slot/ID.", catalog);
                    errors++;
                }

                if (IsColorOnlySlot(option.slot))
                    continue;

                if (option.sprite == null)
                {
                    Debug.LogWarning("[Character Rig] " + label + ": no sprite assigned yet.", catalog);
                    warnings++;
                    continue;
                }

                checkedSprites++;
                SpriteBone[] bones = option.sprite.GetBones();
                if (bones == null || bones.Length == 0)
                {
                    Debug.LogWarning(
                        "[Character Rig] " + label + ": sprite has no Skinning Editor bones. " +
                        "Open Sprite Editor > Skinning Editor and author its bone hierarchy.",
                        option.sprite);
                    warnings++;
                    continue;
                }

                HashSet<string> boneNames = new HashSet<string>();
                int rootCount = 0;
                for (int boneIndex = 0; boneIndex < bones.Length; boneIndex++)
                {
                    SpriteBone bone = bones[boneIndex];
                    if (string.IsNullOrWhiteSpace(bone.name))
                    {
                        Debug.LogError("[Character Rig] " + label + ": bone #" + boneIndex + " has no name.", option.sprite);
                        errors++;
                    }
                    else if (!boneNames.Add(bone.name))
                    {
                        Debug.LogError(
                            "[Character Rig] " + label + ": duplicate bone name '" + bone.name +
                            "'. Auto Rebind requires unambiguous bone names and hierarchy.",
                            option.sprite);
                        errors++;
                    }

                    if (bone.parentId < 0)
                        rootCount++;
                    else if (bone.parentId >= bones.Length || bone.parentId == boneIndex)
                    {
                        Debug.LogError(
                            "[Character Rig] " + label + ": bone '" + bone.name +
                            "' has an invalid parent index " + bone.parentId + ".",
                            option.sprite);
                        errors++;
                    }
                }

                if (rootCount != 1)
                {
                    Debug.LogError(
                        "[Character Rig] " + label + ": expected exactly one root bone, found " + rootCount + ".",
                        option.sprite);
                    errors++;
                }
            }

            string summary = "Catalog: " + catalog.name +
                             "\nOptions: " + options.Count +
                             "\nSprites checked: " + checkedSprites +
                             "\nErrors: " + errors +
                             "\nWarnings: " + warnings +
                             "\n\nThis check validates bone metadata only. It does not verify skin weights, bind poses, SpriteSkin binding, or deformation in the Scene.";

            Debug.Log("[Character Rig] Validation finished. " + summary, catalog);
            EditorUtility.DisplayDialog("Character Rig Validation", summary, "OK");
        }

        private static bool IsColorOnlySlot(CharacterAppearanceSlot slot)
        {
            return slot == CharacterAppearanceSlot.SkinColor ||
                   slot == CharacterAppearanceSlot.EyeColor ||
                   slot == CharacterAppearanceSlot.HairColor ||
                   slot == CharacterAppearanceSlot.BeardColor;
        }

        [MenuItem("My Project/Characters/Validate Selected Appearance Catalog", true)]
        private static bool ValidateMenu()
        {
            return Selection.activeObject is CharacterAppearanceCatalog;
        }
    }
}
#endif
