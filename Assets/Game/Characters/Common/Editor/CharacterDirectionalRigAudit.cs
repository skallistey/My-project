#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;

namespace MyProject.Characters.Editor
{
    /// <summary>
    /// Checks that all four directional Sprite slices exist and share the same
    /// SpriteBone hierarchy before the artist authors or revises skin weights.
    /// </summary>
    public static class CharacterDirectionalRigAudit
    {
        private static readonly string[] RequiredNames =
        {
            "body_male_south",
            "body_male_west",
            "body_male_east",
            "body_male_north"
        };

        [MenuItem("My Project/Characters/Audit Directional Character Sheet")]
        private static void AuditSelectedSheet()
        {
            Texture2D texture = Selection.activeObject as Texture2D;
            if (texture == null)
            {
                EditorUtility.DisplayDialog("Directional Rig Audit", "Select the 2x2 character sheet texture.", "OK");
                return;
            }

            string path = AssetDatabase.GetAssetPath(texture);
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
            for (int i = 0; i < assets.Length; i++)
            {
                Sprite sprite = assets[i] as Sprite;
                if (sprite != null) sprites[sprite.name] = sprite;
            }

            int errors = 0;
            int warnings = 0;
            SpriteBone[] referenceBones = null;
            string referenceName = null;

            for (int i = 0; i < RequiredNames.Length; i++)
            {
                string spriteName = RequiredNames[i];
                Sprite sprite;
                if (!sprites.TryGetValue(spriteName, out sprite))
                {
                    Debug.LogError("[Directional Rig] Missing slice: " + spriteName, texture);
                    errors++;
                    continue;
                }

                SpriteBone[] bones = sprite.GetBones();
                var bindPoses = sprite.GetBindPoses();
                int bindPoseCount = bindPoses.Length;
                bindPoses.Dispose();

                if (bones == null || bones.Length == 0)
                {
                    Debug.LogWarning("[Directional Rig] " + spriteName + " has no authored bones yet.", sprite);
                    warnings++;
                    continue;
                }

                if (bindPoseCount != bones.Length)
                {
                    Debug.LogError("[Directional Rig] " + spriteName + " has " + bones.Length +
                                   " bones but " + bindPoseCount + " bind poses.", sprite);
                    errors++;
                }

                int rootCount = 0;
                HashSet<string> names = new HashSet<string>();
                for (int boneIndex = 0; boneIndex < bones.Length; boneIndex++)
                {
                    SpriteBone bone = bones[boneIndex];
                    if (string.IsNullOrWhiteSpace(bone.name) || !names.Add(bone.name))
                    {
                        Debug.LogError("[Directional Rig] " + spriteName +
                                       " contains an empty or duplicate bone name.", sprite);
                        errors++;
                    }

                    if (bone.parentId < 0) rootCount++;
                    else if (bone.parentId >= bones.Length || bone.parentId == boneIndex)
                    {
                        Debug.LogError("[Directional Rig] " + spriteName +
                                       " contains an invalid parent index.", sprite);
                        errors++;
                    }
                }

                if (rootCount != 1)
                {
                    Debug.LogError("[Directional Rig] " + spriteName +
                                   " must have exactly one root bone; found " + rootCount + ".", sprite);
                    errors++;
                }

                if (referenceBones == null)
                {
                    referenceBones = bones;
                    referenceName = spriteName;
                }
                else if (!SameHierarchy(referenceBones, bones))
                {
                    Debug.LogError("[Directional Rig] " + spriteName +
                                   " does not match the bone names/order/parent hierarchy in " + referenceName + ".", sprite);
                    errors++;
                }
            }

            string summary = "Texture: " + texture.name +
                             "\\nExpected slices: " + RequiredNames.Length +
                             "\\nErrors: " + errors +
                             "\\nWarnings: " + warnings +
                             "\\n\\nThis audit checks slice presence and shared bone topology. It does not generate skin weights or verify visual deformation.";
            Debug.Log("[Directional Rig] Audit finished. " + summary, texture);
            EditorUtility.DisplayDialog("Directional Rig Audit", summary, "OK");
        }

        private static bool SameHierarchy(SpriteBone[] a, SpriteBone[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i].name != b[i].name || a[i].parentId != b[i].parentId)
                    return false;
            return true;
        }

        [MenuItem("My Project/Characters/Audit Directional Character Sheet", true)]
        private static bool ValidateMenu()
        {
            return Selection.activeObject is Texture2D;
        }
    }
}
#endif
