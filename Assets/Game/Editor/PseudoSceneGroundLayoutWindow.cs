using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;

/// <summary>2D logical-layout view for the physically separated ground tiles.</summary>
public sealed class PseudoSceneGroundLayoutWindow : EditorWindow
{
    private PseudoSceneGroundPartition partition;
    private Vector2Int selectedRegion;
    private Vector2 scroll;

    [MenuItem("Tools/Pseudo-scenes/2D layout")]
    private static void Open()
    {
        PseudoSceneGroundLayoutWindow window = GetWindow<PseudoSceneGroundLayoutWindow>("Псевдосцены");
        window.minSize = new Vector2(460f, 360f);
        window.Show();
    }

    private void OnEnable()
    {
        FindPartition();
        EditorApplication.hierarchyChanged += FindPartition;
    }

    private void OnDisable()
    {
        EditorApplication.hierarchyChanged -= FindPartition;
    }

    private void FindPartition()
    {
        if (partition == null) partition = FindAnyObjectByType<PseudoSceneGroundPartition>();
        if (partition != null) partition.RefreshTileCache();
        Repaint();
    }

    private void BuildPartitionInOpenScene()
    {
        GameObject ground = GameObject.Find("World Ground");
        if (ground == null)
        {
            EditorUtility.DisplayDialog("Разбивка псевдосцен", "В сцене не найден объект World Ground.", "OK");
            return;
        }

        Collider collider = ground.GetComponent<Collider>();
        MeshRenderer sourceRenderer = ground.GetComponent<MeshRenderer>();
        if (collider == null || sourceRenderer == null)
        {
            EditorUtility.DisplayDialog("Разбивка псевдосцен", "World Ground должен содержать Collider и MeshRenderer.", "OK");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(ground, "Разбить World Ground на фрагменты");
        PseudoSceneGroundPartition.EnsureTileObjects(ground.transform, collider, sourceRenderer, 50f, 10000f, 60f);
        sourceRenderer.enabled = false;
        partition = ground.GetComponent<PseudoSceneGroundPartition>();
        if (partition == null) partition = Undo.AddComponent<PseudoSceneGroundPartition>(ground);
        partition.RebuildStorageLayout();
        EditorUtility.SetDirty(ground);
        EditorUtility.SetDirty(partition);
        EditorSceneManager.MarkSceneDirty(ground.scene);
        Selection.activeGameObject = ground;
        Repaint();
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("ФИЗИЧЕСКИ РАЗДЕЛЁННЫЕ УЧАСТКИ", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Фрагменты хранятся раздельно, а здесь автоматически стыкуются по логическим координатам.", EditorStyles.wordWrappedMiniLabel);

        if (partition == null)
        {
            EditorGUILayout.HelpBox("Сцена ещё не разбита на фрагменты. Создай 40 отдельных участков World Ground; они сохранят общие логические координаты.", MessageType.Info);
            if (GUILayout.Button("Разбить World Ground на физические фрагменты"))
                BuildPartitionInOpenScene();
            if (GUILayout.Button("Найти компонент")) FindPartition();
            return;
        }

        Vector2Int count = partition.RegionCount;
        EditorGUILayout.LabelField($"Размер участка: {partition.RegionSize:0.#} м    Карта: {count.x} × {count.y}    Фрагментов: {count.x * count.y}");
        EditorGUILayout.Space(6f);

        float tileSize = Mathf.Clamp(Mathf.Min((position.width - 36f) / Mathf.Max(1, count.x), 76f), 38f, 76f);
        float mapWidth = count.x * tileSize;
        float mapHeight = count.y * tileSize;
        scroll = EditorGUILayout.BeginScrollView(scroll);
        Rect map = GUILayoutUtility.GetRect(mapWidth, mapHeight, GUILayout.ExpandWidth(false), GUILayout.ExpandHeight(false));

        for (int z = 0; z < count.y; z++)
        {
            for (int x = 0; x < count.x; x++)
            {
                Vector2Int region = new Vector2Int(x, z);
                Rect cell = new Rect(map.x + x * tileSize, map.y + (count.y - 1 - z) * tileSize, tileSize - 2f, tileSize - 2f);
                Transform tile = partition.GetTile(region);
                bool selected = selectedRegion == region;
                EditorGUI.DrawRect(cell, tile == null
                    ? new Color(0.42f, 0.12f, 0.12f)
                    : selected ? new Color(0.16f, 0.46f, 0.72f) : new Color(0.22f, 0.27f, 0.32f));
                GUI.Label(cell, tile == null ? $"X{x} Z{z}\nНЕТ" : $"X{x} / Z{z}",
                    new GUIStyle(EditorStyles.whiteLabel) { alignment = TextAnchor.MiddleCenter, fontStyle = selected ? FontStyle.Bold : FontStyle.Normal });

                if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && cell.Contains(Event.current.mousePosition))
                {
                    selectedRegion = region;
                    if (tile != null) Selection.activeGameObject = tile.gameObject;
                    Event.current.Use();
                    Repaint();
                }
            }
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space(8f);
        Transform selectedTile = partition.GetTile(selectedRegion);
        EditorGUILayout.LabelField($"Выбран фрагмент: X{selectedRegion.x} / Z{selectedRegion.y}");
        using (new EditorGUI.DisabledScope(selectedTile == null))
        {
            if (GUILayout.Button("Выделить фрагмент в Hierarchy"))
                Selection.activeGameObject = selectedTile.gameObject;
        }

        EditorGUILayout.Space(4f);
        EditorGUILayout.HelpBox("В сцене фрагменты физически разнесены на удалённые координаты. Во время игры к логической позиции игрока подставляется только нужный участок; общая коллизия и координаты сетки остаются непрерывными.", MessageType.Info);

        if (GUILayout.Button("Восстановить физическую раскладку (все фрагменты разнести)"))
        {
            Undo.RecordObjects(GetTileTransforms(), "Разнести фрагменты псевдосцен");
            partition.RebuildStorageLayout();
            EditorUtility.SetDirty(partition);
            EditorSceneManager.MarkSceneDirty(partition.gameObject.scene);
        }
    }

    private Object[] GetTileTransforms()
    {
        System.Collections.Generic.List<Object> result = new System.Collections.Generic.List<Object>();
        Vector2Int count = partition.RegionCount;
        for (int z = 0; z < count.y; z++)
            for (int x = 0; x < count.x; x++)
            {
                Transform tile = partition.GetTile(new Vector2Int(x, z));
                if (tile != null) result.Add(tile);
            }
        return result.ToArray();
    }
}

/// <summary>
/// Applies the requested partition to IsometricWorld when that scene is opened.
/// The operation is idempotent and saves the scene only when fragments were missing.
/// </summary>
[InitializeOnLoad]
internal static class PseudoSceneGroundSceneInstaller
{
    private const string TargetScenePath = "Assets/Game/Scenes/IsometricWorld.unity";

    static PseudoSceneGroundSceneInstaller()
    {
        EditorSceneManager.sceneOpened += OnSceneOpened;
        EditorApplication.delayCall += InstallIfTargetSceneIsAlreadyOpen;
    }

    private static void InstallIfTargetSceneIsAlreadyOpen()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.IsValid() && scene.path == TargetScenePath)
            Install(scene);
    }

    private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        if (scene.IsValid() && scene.path == TargetScenePath)
            EditorApplication.delayCall += () => Install(scene);
    }

    private static void Install(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded || scene.path != TargetScenePath) return;

        GameObject ground = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform candidate = root.transform.Find("World Ground");
            if (root.name == "World Ground") { ground = root; break; }
            if (candidate != null) { ground = candidate.gameObject; break; }
        }
        if (ground == null) return;

        Collider collider = ground.GetComponent<Collider>();
        MeshRenderer sourceRenderer = ground.GetComponent<MeshRenderer>();
        if (collider == null || sourceRenderer == null) return;

        PseudoSceneGroundPartition partition = ground.GetComponent<PseudoSceneGroundPartition>();
        bool hadPartition = partition != null;
        bool rendererWasEnabled = sourceRenderer.enabled;
        int before = ground.transform.childCount;
        PseudoSceneGroundPartition.EnsureTileObjects(ground.transform, collider, sourceRenderer, 50f, 10000f, 60f);
        sourceRenderer.enabled = false;
        if (partition == null) partition = ground.AddComponent<PseudoSceneGroundPartition>();
        partition.RebuildStorageLayout();

        bool changed = before != ground.transform.childCount || !hadPartition || rendererWasEnabled;
        if (!changed) return;

        EditorUtility.SetDirty(ground);
        EditorUtility.SetDirty(partition);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("IsometricWorld: World Ground разбит на физически разнесённые фрагменты. Логическая сетка и коллизия сохранены.", ground);
    }
}
