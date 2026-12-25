#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.U2D;

namespace MyProject.Characters.Editor
{
    /// <summary>
    /// Creates a consistent starter bone hierarchy on the four directional body sprites.
    /// Bone positions are an editable starting template; this tool intentionally does not
    /// generate mesh geometry, skin weights, or claim that deformation is ready.
    /// </summary>
    public static class CharacterDirectionalBoneAuthoring
    {
        private const string MenuPath = "My Project/Characters/Create Starter Bones For Directional Sheet";

        private struct BoneDefinition
        {
            public string name;
            public int parent;
            public Vector3 position;
            public float length;

            public BoneDefinition(string name, int parent, Vector3 position, float length)
            {
                this.name = name;
                this.parent = parent;
                this.position = position;
                this.length = length;
            }
        }

        // Parent indices precede their children. Names and hierarchy match the runtime visual controller.
        private static readonly BoneDefinition[] Skeleton =
        {
            new BoneDefinition("Root", -1, Vector3.zero, 0f),
            new BoneDefinition("Body", 0, new Vector3(0f, 0.30f, 0f), 0.22f),
            new BoneDefinition("Spine", 1, new Vector3(0f, 0.12f, 0f), 0.16f),
            new BoneDefinition("Chest", 2, new Vector3(0f, 0.14f, 0f), 0.18f),
            new BoneDefinition("Neck", 3, new Vector3(0f, 0.15f, 0f), 0.08f),
            new BoneDefinition("Head", 4, new Vector3(0f, 0.10f, 0f), 0.16f),
            new BoneDefinition("LeftArm", 3, new Vector3(-0.16f, 0.08f, 0f), 0.16f),
            new BoneDefinition("LeftForearm", 6, new Vector3(-0.12f, -0.04f, 0f), 0.14f),
            new BoneDefinition("LeftHand", 7, new Vector3(-0.11f, -0.04f, 0f), 0.06f),
            new BoneDefinition("RightArm", 3, new Vector3(0.16f, 0.08f, 0f), 0.16f),
            new BoneDefinition("RightForearm", 9, new Vector3(0.12f, -0.04f, 0f), 0.14f),
            new BoneDefinition("RightHand", 10, new Vector3(0.11f, -0.04f, 0f), 0.06f),
            new BoneDefinition("LeftLeg", 1, new Vector3(-0.07f, -0.10f, 0f), 0.18f),
            new BoneDefinition("LeftFoot", 12, new Vector3(0f, -0.18f, 0f), 0.09f),
            new BoneDefinition("RightLeg", 1, new Vector3(0.07f, -0.10f, 0f), 0.18f),
            new BoneDefinition("RightFoot", 14, new Vector3(0f, -0.18f, 0f), 0.09f),
            new BoneDefinition("RightHandSocket", 11, Vector3.zero, 0f),
            new BoneDefinition("LeftHandSocket", 8, Vector3.zero, 0f),
            new BoneDefinition("BackSocket", 3, new Vector3(0f, 0.04f, 0f), 0f),
            new BoneDefinition("HeadSocket", 5, Vector3.zero, 0f)
        };

        private static readonly string[] RequiredNames =
        {
            "body_male_south", "body_male_west", "body_male_east", "body_male_north"
        };

        [MenuItem(MenuPath)]
        private static void CreateStarterBones()
        {
            Texture2D texture = Selection.activeObject as Texture2D;
            if (texture == null) return;

            string path = AssetDatabase.GetAssetPath(texture);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                EditorUtility.DisplayDialog("Character Rig", "Selected asset is not a texture importer.", "OK");
                return;
            }

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
            {
                EditorUtility.DisplayDialog("Character Rig", "Sprite Editor data provider is unavailable. Check the 2D Animation package.", "OK");
                return;
            }

            dataProvider.InitSpriteEditorDataProvider();
            ISpriteBoneDataProvider boneProvider = dataProvider.GetDataProvider<ISpriteBoneDataProvider>();
            if (boneProvider == null)
            {
                EditorUtility.DisplayDialog("Character Rig", "Unity did not provide Sprite bone data access.", "OK");
                return;
            }

            SpriteRect[] rects = dataProvider.GetSpriteRects();
            SpriteRect[] selectedRects = new SpriteRect[RequiredNames.Length];
            for (int i = 0; i < RequiredNames.Length; i++)
            {
                int rectIndex = Array.FindIndex(rects, item => item.name == RequiredNames[i]);
                if (rectIndex < 0)
                {
                    EditorUtility.DisplayDialog("Character Rig", "Missing Sprite slice: " + RequiredNames[i] + ". Run Slice Selected 2x2 Directional Sheet first.", "OK");
                    return;
                }

                selectedRects[i] = rects[rectIndex];
                List<SpriteBone> existing = boneProvider.GetBones(selectedRects[i].spriteID);
                if (existing != null && existing.Length > 0)
                {
                    EditorUtility.DisplayDialog(
                        "Character Rig",
                        "At least one directional slice already has authored bones. Nothing was changed to protect existing rig work. Remove existing bones intentionally before generating a fresh starter rig.",
                        "OK");
                    return;
                }
            }

            if (!EditorUtility.DisplayDialog(
                    "Create starter bone hierarchy",
                    "This creates the same 20-bone hierarchy on all four directional sprites. Positions are approximate starter points in sprite units and must be adjusted in Skinning Editor to fit the artwork. No skin weights or deformation data will be generated.",
                    "Create Bones",
                    "Cancel"))
                return;

            for (int i = 0; i < selectedRects.Length; i++)
            {
                List<SpriteBone> bones = new List<SpriteBone>(Skeleton.Length);
                for (int b = 0; b < Skeleton.Length; b++)
                {
                    BoneDefinition definition = Skeleton[b];
                    bones.Add(new SpriteBone
                    {
                        name = definition.name,
                        parentId = definition.parent,
                        position = definition.position,
                        rotation = Quaternion.identity,
                        length = definition.length
                    });
                }
                boneProvider.SetBones(selectedRects[i].spriteID, bones);
            }

            dataProvider.Apply();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog(
                "Character Rig",
                "Starter bones were added to all four directions. Next open Sprite Editor > Skinning Editor, adjust each bone to the artwork, generate/edit geometry, then assign and inspect skin weights. Do not treat this starter rig as animation-ready.",
                "OK");
        }

        [MenuItem(MenuPath, true)]
        private static bool ValidateMenu()
        {
            return Selection.activeObject is Texture2D;
        }
    }
}
#endif
