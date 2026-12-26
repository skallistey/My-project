#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace MyProject.Characters.Editor
{
    /// <summary>
    /// Slices a 4x4 directional Idle sheet and creates/updates its animation set.
    /// Rows are South, West, East, North; columns are sequential animation frames.
    /// </summary>
    public static class CharacterIdleSheetImporter
    {
        private const string MenuPath = "My Project/Characters/Import 4x4 Idle Sprite Sheet";
        private const string OutputFolder = "Assets/Game/Characters/Bodies/Male/Animations";
        private const string AnimationSetPath = OutputFolder + "/Male_Idle_AnimationSet.asset";

        private static readonly CharacterDirection[] RowDirections =
        {
            CharacterDirection.South,
            CharacterDirection.West,
            CharacterDirection.East,
            CharacterDirection.North
        };

        [MenuItem(MenuPath)]
        private static void ImportSelectedSheet()
        {
            Texture2D texture = Selection.activeObject as Texture2D;
            if (texture == null)
            {
                EditorUtility.DisplayDialog("Idle Sprite Import", "Select the 4x4 PNG texture in the Project window.", "OK");
                return;
            }

            if (texture.width != texture.height || texture.width % 4 != 0)
            {
                EditorUtility.DisplayDialog(
                    "Idle Sprite Import",
                    "The image must be square and its width and height must be divisible by four. No changes were made.",
                    "OK");
                return;
            }

            string path = AssetDatabase.GetAssetPath(texture);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                EditorUtility.DisplayDialog("Idle Sprite Import", "The selected asset is not a PNG texture.", "OK");
                return;
            }

            if (!EditorUtility.DisplayDialog(
                    "Import 4x4 Idle sheet",
                    "This will replace slicing metadata on the selected image, create 16 sprites, and create/update Male_Idle_AnimationSet.asset. The original PNG pixels will not be changed.",
                    "Import",
                    "Cancel"))
                return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();

            importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                EditorUtility.DisplayDialog("Idle Sprite Import", "Could not reacquire the texture importer after reimport.", "OK");
                return;
            }

            int cellSize = texture.width / 4;
            var rects = new SpriteRect[16];
            for (int row = 0; row < 4; row++)
            {
                for (int column = 0; column < 4; column++)
                {
                    int spriteIndex = row * 4 + column;
                    int y = (3 - row) * cellSize;
                    rects[spriteIndex] = new SpriteRect
                    {
                        name = string.Format("male_idle_{0}_{1:00}", RowDirections[row].ToString().ToLowerInvariant(), column + 1),
                        rect = new Rect(column * cellSize, y, cellSize, cellSize),
                        alignment = SpriteAlignment.Custom,
                        pivot = new Vector2(0.5f, 0.02f),
                        spriteID = GUID.Generate()
                    };
                }
            }

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
            {
                EditorUtility.DisplayDialog("Idle Sprite Import", "Unity Sprite Editor data provider is unavailable.", "OK");
                return;
            }

            dataProvider.InitSpriteEditorDataProvider();
            dataProvider.SetSpriteRects(rects);
            dataProvider.Apply();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            Directory.CreateDirectory(OutputFolder);
            CharacterSpriteAnimationSet animationSet = AssetDatabase.LoadAssetAtPath<CharacterSpriteAnimationSet>(AnimationSetPath);
            if (animationSet == null)
            {
                animationSet = ScriptableObject.CreateInstance<CharacterSpriteAnimationSet>();
                AssetDatabase.CreateAsset(animationSet, AnimationSetPath);
            }

            var spritesByName = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            UnityEngine.Object[] importedAssets = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (UnityEngine.Object asset in importedAssets)
            {
                Sprite sprite = asset as Sprite;
                if (sprite != null)
                    spritesByName[sprite.name] = sprite;
            }

            int assignedFrames = 0;
            for (int row = 0; row < 4; row++)
            {
                CharacterSpriteFrameSequence sequence = animationSet.GetSequence(RowDirections[row], CharacterSpriteMotion.Idle);
                if (sequence == null)
                    continue;

                sequence.frames = new Sprite[4];
                sequence.framesPerSecond = 2f;
                sequence.loop = true;

                for (int column = 0; column < 4; column++)
                {
                    string spriteName = string.Format("male_idle_{0}_{1:00}", RowDirections[row].ToString().ToLowerInvariant(), column + 1);
                    if (spritesByName.TryGetValue(spriteName, out Sprite frame))
                    {
                        sequence.frames[column] = frame;
                        assignedFrames++;
                    }
                }
            }

            EditorUtility.SetDirty(animationSet);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            CharacterSpriteAnimationDriver[] sceneDrivers =
                UnityEngine.Object.FindObjectsByType<CharacterSpriteAnimationDriver>(FindObjectsSortMode.None);
            int assignedToPlayers = 0;
            foreach (CharacterSpriteAnimationDriver driver in sceneDrivers)
            {
                SerializedObject serializedDriver = new SerializedObject(driver);
                SerializedProperty animationSetProperty = serializedDriver.FindProperty("animationSet");
                if (animationSetProperty == null)
                    continue;

                animationSetProperty.objectReferenceValue = animationSet;
                serializedDriver.ApplyModifiedProperties();
                EditorUtility.SetDirty(driver);
                assignedToPlayers++;
            }

            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog(
                "Idle Sprite Import",
                string.Format(
                    "Created 16 sprite slices and assigned {0}/16 frames to:\\n{1}\\n\\nFrame rate: 2 FPS.\\nAnimation set auto-assigned to {2} scene driver(s).",
                    assignedFrames,
                    AnimationSetPath,
                    assignedToPlayers),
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
