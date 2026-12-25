#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace MyProject.Characters.Editor
{
    /// <summary>
    /// Builds a non-destructive reference hierarchy for the single shared character skeleton.
    /// This is an authoring reference; sprite mesh geometry and skin weights remain per-sprite data.
    /// </summary>
    public static class CharacterReferenceRigBuilder
    {
        private const string RootName = "CharacterReferenceRig";

        private struct Bone
        {
            public readonly string Name;
            public readonly int Parent;
            public readonly Vector2 Position;

            public Bone(string name, int parent, float x, float y)
            {
                Name = name;
                Parent = parent;
                Position = new Vector2(x, y);
            }
        }

        // Normalized proportions, origin at the feet. One canonical hierarchy for male and female.
        private static readonly Bone[] Bones =
        {
            new Bone("Root", -1, 0.50f, 0.05f),
            new Bone("Body", 0, 0.50f, 0.40f),
            new Bone("Spine", 1, 0.50f, 0.52f),
            new Bone("Chest", 2, 0.50f, 0.63f),
            new Bone("Neck", 3, 0.50f, 0.72f),
            new Bone("Head", 4, 0.50f, 0.83f),
            new Bone("LeftArm", 3, 0.37f, 0.62f),
            new Bone("LeftForearm", 6, 0.33f, 0.46f),
            new Bone("LeftHand", 7, 0.31f, 0.36f),
            new Bone("RightArm", 3, 0.63f, 0.62f),
            new Bone("RightForearm", 9, 0.67f, 0.46f),
            new Bone("RightHand", 10, 0.69f, 0.36f),
            new Bone("LeftLeg", 1, 0.445f, 0.24f),
            new Bone("LeftFoot", 12, 0.425f, 0.07f),
            new Bone("RightLeg", 1, 0.555f, 0.24f),
            new Bone("RightFoot", 14, 0.575f, 0.07f),
            new Bone("RightHandSocket", 11, 0.69f, 0.36f),
            new Bone("LeftHandSocket", 8, 0.31f, 0.36f),
            new Bone("BackSocket", 3, 0.50f, 0.60f),
            new Bone("HeadSocket", 5, 0.50f, 0.83f)
        };

        [MenuItem("My Project/Characters/Create Canonical Reference Rig")]
        private static void CreateReferenceRig()
        {
            var selected = Selection.activeGameObject;
            if (selected == null)
            {
                EditorUtility.DisplayDialog("Character Rig", "Select an empty GameObject or the character artwork root first.", "OK");
                return;
            }

            var existing = selected.transform.Find(RootName);
            if (existing != null)
            {
                if (!EditorUtility.DisplayDialog("Character Rig",
                    "A reference rig already exists under this object. Replace only that reference rig?",
                    "Replace", "Cancel"))
                    return;
                Undo.DestroyObjectImmediate(existing.gameObject);
            }

            const float referenceHeight = 2f;
            var rig = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(rig, "Create Canonical Reference Rig");
            rig.transform.SetParent(selected.transform, false);

            var transforms = new Transform[Bones.Length];
            for (int i = 0; i < Bones.Length; i++)
            {
                var boneObject = new GameObject(Bones[i].Name);
                Undo.RegisterCreatedObjectUndo(boneObject, "Create Reference Bone");
                transforms[i] = boneObject.transform;
                transforms[i].SetParent(Bones[i].Parent < 0 ? rig.transform : transforms[Bones[i].Parent], false);

                Vector2 worldReference = new Vector2(
                    (Bones[i].Position.x - 0.5f) * referenceHeight * 0.55f,
                    Bones[i].Position.y * referenceHeight);
                Vector2 parentReference = Bones[i].Parent < 0
                    ? Vector2.zero
                    : new Vector2(
                        (Bones[Bones[i].Parent].Position.x - 0.5f) * referenceHeight * 0.55f,
                        Bones[Bones[i].Parent].Position.y * referenceHeight);

                transforms[i].localPosition = new Vector3(
                    worldReference.x - parentReference.x,
                    worldReference.y - parentReference.y,
                    0f);
            }

            Selection.activeGameObject = rig;
            EditorGUIUtility.PingObject(rig);
            EditorUtility.DisplayDialog("Character Rig",
                "Created the canonical 20-bone reference hierarchy. This is a positioning/parenting guide, not a weighted SpriteSkin yet. Use the same bone names and parent relationships for male and female artwork.",
                "OK");
        }

        [MenuItem("My Project/Characters/Create Canonical Reference Rig", true)]
        private static bool ValidateCreate()
        {
            return Selection.activeGameObject != null;
        }
    }
}
#endif
