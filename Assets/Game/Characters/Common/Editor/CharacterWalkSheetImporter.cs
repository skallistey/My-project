#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace MyProject.Characters.Editor
{
    /// <summary>Imports a 4x4 Walk sheet into the existing male frame animation set.</summary>
    public static class CharacterWalkSheetImporter
    {
        private const string MenuPath = "My Project/Characters/Import 4x4 Walk Sprite Sheet";
        private const string AnimationSetPath = "Assets/Game/Characters/Bodies/Male/Animations/Male_Idle_AnimationSet.asset";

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
                EditorUtility.DisplayDialog("Walk Sprite Import", "Select the 4x4 Walk PNG texture in the Project window.", "OK");
                return;
            }

            if (texture.width != texture.height || texture.width % 4 != 0)
            {
                EditorUtility.DisplayDialog("Walk Sprite Import", "The image must be square and its width and height divisible by four. No changes were made.", "OK");
                return;
            }

            CharacterSpriteAnimationSet animationSet =
                AssetDatabase.LoadAssetAtPath<CharacterSpriteAnimationSet>(AnimationSetPath);
            if (animationSet == null)
            {
                EditorUtility.DisplayDialog("Walk Sprite Import", "Male_Idle_AnimationSet.asset was not found. Import the Idle sheet first.", "OK");
                return;
            }

            string path = AssetDatabase.GetAssetPath(texture);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                EditorUtility.DisplayDialog("Walk Sprite Import", "The selected asset is not a texture.", "OK");
                return;
            }

            if (!EditorUtility.DisplayDialog(
                    "Import 4x4 Walk sheet",
                    "The selected PNG will be sliced into 16 Walk frames and assigned to the existing Male_Idle_AnimationSet. Idle frames will not be changed. Existing slicing metadata on this PNG will be replaced.",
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
                EditorUtility.DisplayDialog("Walk Sprite Import", "Could not reacquire the texture importer after reimport.", "OK");
                return;
            }

            int cellSize = texture.width / 4;
            var rects = new SpriteRect[16];
            for (int row = 0; row < 4; row++)
            {
                for (int column = 0; column < 4; column++)
                {
                    rects[row * 4 + column] = new SpriteRect
                    {
                        name = string.Format("male_walk_{0}_{1:00}", RowDirections[row].ToString().ToLowerInvariant(), column + 1),
                        rect = new Rect(column * cellSize, (3 - row) * cellSize, cellSize, cellSize),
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
                EditorUtility.DisplayDialog("Walk Sprite Import", "Unity Sprite Editor data provider is unavailable.", "OK");
                return;
            }

            dataProvider.InitSpriteEditorDataProvider();
            dataProvider.SetSpriteRects(rects);
            dataProvider.Apply();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var spritesByName = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                Sprite sprite = asset as Sprite;
                if (sprite != null)
                    spritesByName[sprite.name] = sprite;
            }

            int assignedFrames = 0;
            for (int row = 0; row < 4; row++)
            {
                CharacterSpriteFrameSequence sequence =
                    animationSet.GetSequence(RowDirections[row], CharacterSpriteMotion.Walk);
                if (sequence == null)
                    continue;

                sequence.frames = new Sprite[4];
                sequence.framesPerSecond = 8f;
                sequence.loop = true;

                for (int column = 0; column < 4; column++)
                {
                    string spriteName = string.Format("male_walk_{0}_{1:00}", RowDirections[row].ToString().ToLowerInvariant(), column + 1);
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

            EditorUtility.DisplayDialog(
                "Walk Sprite Import",
                string.Format("Created 16 sprite slices and assigned {0}/16 Walk frames.\\nIdle sequences were preserved.\\nFrame rate: 8 FPS.", assignedFrames),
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
