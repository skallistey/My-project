#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.U2D;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace MyProject.Characters.Editor
{
    /// <summary>
    /// Splits a horizontal four-direction reference sheet into four regular 2D sprites.
    /// This importer does not create bones, meshes, weights or SpriteSkin data.
    /// </summary>
    public static class CharacterDirectionalSheetImporter
    {
        private const string MenuPath = "My Project/Characters/Import Four-Direction Sprite Sheet";

        [MenuItem(MenuPath)]
        private static void ImportSelectedSheet()
        {
            Texture2D texture = Selection.activeObject as Texture2D;
            if (texture == null)
            {
                EditorUtility.DisplayDialog("Character Sprite Import", "Select the source PNG texture in the Project window.", "OK");
                return;
            }

            string path = AssetDatabase.GetAssetPath(texture);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                EditorUtility.DisplayDialog("Character Sprite Import", "Selected asset is not a TextureImporter asset.", "OK");
                return;
            }

            if (texture.width != texture.height * 4)
            {
                EditorUtility.DisplayDialog(
                    "Character Sprite Import",
                    "The sheet must contain four equal square panels arranged horizontally (width = height x 4). No changes were made.",
                    "OK");
                return;
            }

            if (!EditorUtility.DisplayDialog(
                    "Import four-direction sprite sheet",
                    "The selected texture will be configured as Sprite (Multiple) and split left-to-right into South, West, East and North. Existing slicing metadata will be replaced.",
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
                EditorUtility.DisplayDialog("Character Sprite Import", "Texture importer could not be reacquired after reimport.", "OK");
                return;
            }

            int cellSize = texture.height;
            SpriteRect[] rects =
            {
                CreateRect("body_male_south", new Rect(0, 0, cellSize, cellSize)),
                CreateRect("body_male_west", new Rect(cellSize, 0, cellSize, cellSize)),
                CreateRect("body_male_east", new Rect(cellSize * 2, 0, cellSize, cellSize)),
                CreateRect("body_male_north", new Rect(cellSize * 3, 0, cellSize, cellSize))
            };

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
            {
                EditorUtility.DisplayDialog("Character Sprite Import", "Unity Sprite Editor data access is unavailable. Verify the 2D Sprite package.", "OK");
                return;
            }

            dataProvider.InitSpriteEditorDataProvider();
            dataProvider.SetSpriteRects(rects);
            dataProvider.Apply();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            EditorUtility.DisplayDialog(
                "Character Sprite Import",
                "Created four regular Sprite slices:\nbody_male_south\nbody_male_west\nbody_male_east\nbody_male_north\n\nThese are static directional sprites. Animation frames will be added as separate sequences.",
                "OK");
        }

        private static SpriteRect CreateRect(string spriteName, Rect rect)
        {
            return new SpriteRect
            {
                name = spriteName,
                rect = rect,
                alignment = SpriteAlignment.Custom,
                pivot = new Vector2(0.5f, 0.02f),
                spriteID = GUID.Generate()
            };
        }

        [MenuItem(MenuPath, true)]
        private static bool ValidateMenu()
        {
            return Selection.activeObject is Texture2D;
        }
    }
}
#endif