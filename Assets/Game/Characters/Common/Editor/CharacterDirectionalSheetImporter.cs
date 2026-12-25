#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.U2D;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace MyProject.Characters.Editor
{
    /// <summary>
    /// Imports a 2x2 directional character reference sheet as four separate Sprite sub-assets.
    /// It prepares slicing/import settings only; it does not create bones or skin weights.
    /// </summary>
    public static class CharacterDirectionalSheetImporter
    {
        private const string MenuPath = "My Project/Characters/Slice Selected 2x2 Directional Sheet";

        [MenuItem(MenuPath)]
        private static void SliceSelectedSheet()
        {
            Texture2D texture = Selection.activeObject as Texture2D;
            if (texture == null)
            {
                EditorUtility.DisplayDialog(
                    "Character Sheet Import",
                    "Select the source PNG texture in the Project window.",
                    "OK");
                return;
            }

            string path = AssetDatabase.GetAssetPath(texture);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                EditorUtility.DisplayDialog("Character Sheet Import", "Selected asset is not a TextureImporter asset.", "OK");
                return;
            }

            if (EditorUtility.DisplayDialog(
                    "Slice directional character sheet",
                    "The selected texture will be configured as a 2D Sprite (Multiple) and split into four equal grid cells. Existing Sprite slicing metadata on this texture will be replaced.",
                    "Slice",
                    "Cancel") == false)
                return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
            importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                EditorUtility.DisplayDialog("Character Sheet Import", "Texture importer could not be reacquired after reimport.", "OK");
                return;
            }

            texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                EditorUtility.DisplayDialog("Character Sheet Import", "Texture could not be reloaded after applying import settings.", "OK");
                return;
            }

            int leftWidth = texture.width / 2;
            int rightWidth = texture.width - leftWidth;
            int bottomHeight = texture.height / 2;
            int topHeight = texture.height - bottomHeight;

            SpriteRect[] rects =
            {
                // Sheet convention: top-left = South/front, top-right = West/profile,
                // bottom-left = East/profile, bottom-right = North/back.
                CreateRect("body_male_south", new Rect(0, bottomHeight, leftWidth, topHeight)),
                CreateRect("body_male_west", new Rect(leftWidth, bottomHeight, rightWidth, topHeight)),
                CreateRect("body_male_east", new Rect(0, 0, leftWidth, bottomHeight)),
                CreateRect("body_male_north", new Rect(leftWidth, 0, rightWidth, bottomHeight))
            };

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
            {
                EditorUtility.DisplayDialog(
                    "Character Sheet Import",
                    "Unity did not provide Sprite Editor data access. Verify that 2D Animation / Sprite Editor packages are installed.",
                    "OK");
                return;
            }

            dataProvider.InitSpriteEditorDataProvider();
            dataProvider.SetSpriteRects(rects);
            dataProvider.Apply();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            EditorUtility.DisplayDialog(
                "Character Sheet Import",
                "Created four directional Sprite slices:\\n" +
                "body_male_south\\nbody_male_west\\nbody_male_east\\nbody_male_north\\n\\n" +
                "Next: open Sprite Editor > Skinning Editor and author the shared bone layout and weights. These slices are still unrigged reference sprites.",
                "OK");
        }

        private static SpriteRect CreateRect(string spriteName, Rect rect)
        {
            return new SpriteRect
            {
                name = spriteName,
                rect = rect,
                alignment = SpriteAlignment.Custom,
                pivot = new Vector2(0.5f, 0.05f),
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
