using System;
using System.IO;
using System.Linq;
using FarmGame.WorldObjects;
using UnityEditor;
using UnityEngine;

namespace FarmGame.Editor.WorldObjects
{
    public sealed class FarmingAtlasPrefabGenerator : EditorWindow
    {
        private const string AtlasFolder = "Assets/Downloads";
        private const string OutputRoot = "Assets/Game/Art/WorldObjects/Prefabs";

        private Texture2D atlas;
        private Vector2 scroll;
        private string status = "Выберите PNG-атлас из Assets/Downloads.";

        [MenuItem("Tools/Farming Assets/Atlas Importer & Prefab Generator")]
        private static void Open()
        {
            GetWindow<FarmingAtlasPrefabGenerator>("Farming Assets");
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Импорт фермерских атласов", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Сначала настройте PNG как Sprite (2D and UI) / Multiple и нарежьте каждый объект в Sprite Editor. " +
                "Затем генератор создаст отдельный Prefab для каждого нарезанного Sprite.",
                MessageType.Info);

            atlas = (Texture2D)EditorGUILayout.ObjectField("Атлас", atlas, typeof(Texture2D), false);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Найти атласы в Assets/Downloads"))
                    SelectFirstAtlas();

                GUI.enabled = atlas != null;
                if (GUILayout.Button("Настроить импорт"))
                    ConfigureAtlas();
                if (GUILayout.Button("Открыть Sprite Editor"))
                    OpenSpriteEditor();
                GUI.enabled = true;
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Создание Prefab", EditorStyles.boldLabel);
            if (GUILayout.Button("Создать Prefab для каждого Sprite", GUILayout.Height(32)))
                GeneratePrefabs();

            EditorGUILayout.HelpBox(status, MessageType.None);
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Что будет создано", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("• SpriteRenderer с исходным Sprite");
            EditorGUILayout.LabelField("• FarmWorldObject с категорией по имени");
            EditorGUILayout.LabelField("• Prefab в отдельной папке для выбранного атласа");
            EditorGUILayout.LabelField("• Без Collider по умолчанию — коллизии настраиваются осознанно для каждого типа объекта");
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Папка результата: " + OutputRoot, EditorStyles.miniLabel);
        }

        private void SelectFirstAtlas()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { AtlasFolder });
            string path = guids.Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => p.EndsWith(".png", StringComparison.OrdinalIgnoreCase));

            if (string.IsNullOrEmpty(path))
            {
                status = "В Assets/Downloads не найдено PNG.";
                return;
            }

            atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Selection.activeObject = atlas;
            status = "Выбран атлас: " + path;
        }

        private void ConfigureAtlas()
        {
            string path = AssetDatabase.GetAssetPath(atlas);
            if (string.IsNullOrEmpty(path))
                return;

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                status = "Не удалось получить TextureImporter для выбранного файла.";
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.SaveAndReimport();

            atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Selection.activeObject = atlas;
            status = "Импорт настроен как Sprite / Multiple. Теперь нарежьте объекты в Sprite Editor и задайте им понятные имена.";
        }

        private void OpenSpriteEditor()
        {
            if (atlas == null)
                return;

            Selection.activeObject = atlas;
            EditorGUIUtility.PingObject(atlas);
            EditorApplication.ExecuteMenuItem("Window/2D/Sprite Editor");
            status = "Открыт Sprite Editor для выбранного атласа.";
        }

        private void GeneratePrefabs()
        {
            if (atlas == null)
                return;

            string atlasPath = AssetDatabase.GetAssetPath(atlas);
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(atlasPath)
                .OfType<Sprite>()
                .OrderBy(s => s.name, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (sprites.Length == 0)
            {
                status = "В атласе пока нет нарезанных Sprite. Откройте Sprite Editor, выполните Slice и нажмите Apply.";
                return;
            }

            string atlasName = Path.GetFileNameWithoutExtension(atlasPath);
            string outputFolder = OutputRoot + "/" + MakeSafeName(atlasName);
            EnsureFolder(OutputRoot);
            EnsureFolder(outputFolder);

            int created = 0;
            foreach (Sprite sprite in sprites)
            {
                string safeName = MakeSafeName(sprite.name);
                if (string.IsNullOrEmpty(safeName))
                    safeName = "Sprite_" + created.ToString("D3");

                string prefabPath = AssetDatabase.GenerateUniqueAssetPath(outputFolder + "/" + safeName + ".prefab");
                var root = new GameObject(safeName);
                var renderer = root.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingOrder = 0;

                var marker = root.AddComponent<FarmWorldObject>();
                marker.Configure(GuessCategory(sprite.name));

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                DestroyImmediate(root);
                created++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            status = "Готово: создано Prefab: " + created + ". Папка: " + outputFolder;
            EditorUtility.DisplayDialog("Farming Assets", status, "OK");
        }

        private static WorldObjectCategory GuessCategory(string sourceName)
        {
            string n = sourceName.ToLowerInvariant();

            if (ContainsAny(n, "bed", "plot", "гряд", "soil", "ground", "path", "земл"))
                return WorldObjectCategory.Ground;
            if (ContainsAny(n, "house", "barn", "cottage", "mill", "дом", "сарай", "построй"))
                return WorldObjectCategory.Building;
            if (ContainsAny(n, "fence", "gate", "забор", "ворот"))
                return WorldObjectCategory.Fence;
            if (ContainsAny(n, "rock", "stone", "boulder", "кам", "булыж"))
                return WorldObjectCategory.Nature;
            if (ContainsAny(n, "flower", "grass", "well", "lamp", "sign", "цвет", "трава", "колод", "фонар", "указ"))
                return WorldObjectCategory.Decoration;
            if (ContainsAny(n, "shovel", "hoe", "rake", "watering", "scythe", "лопат", "тяп", "граб", "лейк", "кос"))
                return WorldObjectCategory.Tool;

            return WorldObjectCategory.Prop;
        }

        private static bool ContainsAny(string value, params string[] terms)
        {
            return terms.Any(value.Contains);
        }

        private static string MakeSafeName(string value)
        {
            foreach (char invalid in Path.GetInvalidFileNameChars())
                value = value.Replace(invalid, '_');

            return value.Trim().Replace(' ', '_');
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string folder = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);

            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
