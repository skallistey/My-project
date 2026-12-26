#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;

namespace MyProject.Characters.Editor
{
    /// <summary>
    /// Audits the data authored in Sprite Editor > Skinning Editor.
    /// This intentionally does not fabricate weights or bind poses.
    /// </summary>
    public static class CharacterSpriteSkinAudit
    {
        [MenuItem("My Project/Characters/Audit Selected Skinned Sprite")]
        private static readonly string[] RequiredBones =\n        {\n            "Root", "Body", "Spine", "Chest", "Neck", "Head",\n            "LeftArm", "LeftForearm", "LeftHand",\n            "RightArm", "RightForearm", "RightHand",\n            "LeftLeg", "LeftFoot", "RightLeg", "RightFoot",\n            "RightHandSocket", "LeftHandSocket", "BackSocket", "HeadSocket"\n        };\n\n        private static void AuditSelectedSprite()
        {
            Sprite sprite = Selection.activeObject as Sprite;
            if (sprite == null)
            {
                EditorUtility.DisplayDialog(
                    "Sprite Skin Audit",
                    "Select a Sprite sub-asset in the Project window.",
                    "OK");
                return;
            }

            int errors = 0;
            int warnings = 0;
            SpriteBone[] bones = sprite.GetBones();
            // Unity returns bind poses as a NativeArray, not a managed Matrix4x4[].
            var bindPoses = sprite.GetBindPoses();
            int bindPoseCount = bindPoses.Length;
            bindPoses.Dispose();

            Vector2[] vertices = sprite.vertices;

            if (bones == null || bones.Length == 0)
            {
                Debug.LogError("[Character Sprite] No bones found. Author the skeleton in Sprite Editor > Skinning Editor.", sprite);
                errors++;
            }
            else
            {
                HashSet<string> names = new HashSet<string>();
                int roots = 0;
                for (int i = 0; i < bones.Length; i++)
                {
                    SpriteBone bone = bones[i];
                    if (string.IsNullOrWhiteSpace(bone.name))
                    {
                        Debug.LogError("[Character Sprite] Bone " + i + " has an empty name.", sprite);
                        errors++;
                    }
                    else if (!names.Add(bone.name))
                    {
                        Debug.LogError("[Character Sprite] Duplicate bone name: " + bone.name, sprite);
                        errors++;
                    }

                    if (bone.parentId < 0)
                        roots++;
                    else if (bone.parentId >= bones.Length || bone.parentId == i)
                    {
                        Debug.LogError("[Character Sprite] Invalid parent index on bone " + bone.name + ".", sprite);
                        errors++;
                    }
                }

                if (roots != 1)
                {
                    Debug.LogError("[Character Sprite] Expected one root bone, found " + roots + ".", sprite);
                    errors++;
                }

                for (int i = 0; i < RequiredBones.Length; i++)
                {
                    if (!names.Contains(RequiredBones[i]))
                    {
                        Debug.LogError("[Character Sprite] Missing canonical bone: " + RequiredBones[i], sprite);
                        errors++;
                    }
                }

                if (bones.Length != RequiredBones.Length)
                {
                    Debug.LogWarning("[Character Sprite] Expected exactly " + RequiredBones.Length +
                        " canonical bones, found " + bones.Length + ". Check that this sprite uses the shared rig.", sprite);
                    warnings++;
                }
            }

            if (bindPoseCount == 0)
            {
                Debug.LogError("[Character Sprite] No bind poses found. Generate them in Skinning Editor after setting up the skeleton.", sprite);
                errors++;
            }
            else if (bones != null && bindPoseCount != bones.Length)
            {
                Debug.LogError(
                    "[Character Sprite] Bind pose count (" + bindPoseCount +
                    ") does not match bone count (" + bones.Length + ").",
                    sprite);
                errors++;
            }

            if (vertices == null || vertices.Length == 0)
            {
                Debug.LogError("[Character Sprite] Sprite has no mesh vertices.", sprite);
                errors++;
            }

            if (bones != null && bones.Length > 0 && bindPoseCount == 0)
                warnings++;

            string summary = "Sprite: " + sprite.name +
                             "\nBones: " + (bones == null ? 0 : bones.Length) +
                             "\nBind poses: " + bindPoseCount +
                             "\nMesh vertices: " + (vertices == null ? 0 : vertices.Length) +
                             "\nErrors: " + errors +
                             "\nWarnings: " + warnings +
                             "\n\nThis audit checks rig metadata only. It cannot prove that skin weights are well distributed or that deformation looks correct in animation.";

            Debug.Log("[Character Sprite] Audit finished. " + summary, sprite);
            EditorUtility.DisplayDialog("Sprite Skin Audit", summary, "OK");
        }

        [MenuItem("My Project/Characters/Audit Selected Skinned Sprite", true)]
        private static bool ValidateMenu()
        {
            return Selection.activeObject is Sprite;
        }
    }
}
#endif
