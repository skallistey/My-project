using UnityEditor;
using UnityEngine;

/// <summary>
/// Полноценный 2D-редактор правил WorldGrid по отдельным псевдолокациям.
/// Данные остаются в единственном компоненте WorldGrid и используются runtime-навигацией.
/// </summary>
public sealed class WorldGridEditorWindow : EditorWindow
{
    private enum ViewMode { WorldMap, Region }
    private enum PaintLayer { Navigation, Building }

    private const float DefaultCellPixels = 14f;
    private WorldGrid targetGrid;
    private PseudoSceneTransitionSystem transitionSystem;
    private ViewMode viewMode;
    private PaintLayer paintLayer;
    private WorldGrid.TraversalRule traversalBrush = WorldGrid.TraversalRule.Blocked;
    private WorldGrid.BuildRule buildingBrush = WorldGrid.BuildRule.Allowed;
    private Vector2Int selectedRegion;
    private Vector2 scroll;
    private float cellPixels = DefaultCellPixels;
    private bool isPainting;
    private int lastPaintedX = int.MinValue;
    private int lastPaintedZ = int.MinValue;

    [MenuItem("Tools/World Grid/Визуальный редактор 2D")]
    private static void Open()
    {
        WorldGridEditorWindow window = GetWindow<WorldGridEditorWindow>("Редактор сетки");
        window.minSize = new Vector2(560f, 420f);
        window.Show();
    }

    private void OnEnable()
    {
        FindSceneComponents();
        EditorApplication.hierarchyChanged += FindSceneComponents;
    }

    private void OnDisable()
    {
        EditorApplication.hierarchyChanged -= FindSceneComponents;
    }

    private void FindSceneComponents()
    {
        if (targetGrid == null)
            targetGrid = FindObjectOfType<WorldGrid>();
        if (transitionSystem == null)
            transitionSystem = FindObjectOfType<PseudoSceneTransitionSystem>();
        Repaint();
    }

    private void OnGUI()
    {
        DrawHeader();
        if (targetGrid == null)
        {
            EditorGUILayout.HelpBox("В открытой сцене не найден WorldGrid. Назначьте компонент на объект Ground.", MessageType.Warning);
            targetGrid = (WorldGrid)EditorGUILayout.ObjectField("WorldGrid", targetGrid, typeof(WorldGrid), true);
            if (GUILayout.Button("Найти компоненты сцены")) FindSceneComponents();
            return;
        }

        if (targetGrid.GroundCollider == null)
        {
            EditorGUILayout.HelpBox("У WorldGrid не назначен Ground Collider. Без него нельзя определить границы карты.", MessageType.Error);
            return;
        }

        DrawToolbar();
        EditorGUILayout.Space(4f);
        if (viewMode == ViewMode.WorldMap)
            DrawWorldMap();
        else
            DrawRegionEditor();
    }

    private void DrawHeader()
    {
        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("ВИЗУАЛЬНЫЙ РЕДАКТОР СЕТКИ", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Выбери участок карты, затем закрашивай клетки прямо в 2D.", EditorStyles.miniLabel);
        EditorGUILayout.Space(4f);
    }

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        if (GUILayout.Toggle(viewMode == ViewMode.WorldMap, "Вся карта", EditorStyles.toolbarButton))
            viewMode = ViewMode.WorldMap;
        if (GUILayout.Toggle(viewMode == ViewMode.Region, "Сетка участка", EditorStyles.toolbarButton))
            viewMode = ViewMode.Region;
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Найти Ground", EditorStyles.toolbarButton))
            Selection.activeGameObject = targetGrid.GroundCollider.gameObject;
        if (GUILayout.Button("Обновить", EditorStyles.toolbarButton))
            Repaint();
        EditorGUILayout.EndHorizontal();
    }

    private float RegionSize
    {
        get
        {
            if (transitionSystem == null) transitionSystem = FindObjectOfType<PseudoSceneTransitionSystem>();
            if (transitionSystem == null) return 50f;
            SerializedObject serialized = new SerializedObject(transitionSystem);
            SerializedProperty property = serialized.FindProperty("regionSize");
            return property != null ? Mathf.Max(1f, property.floatValue) : 50f;
        }
    }

    private Vector2Int RegionCount
    {
        get
        {
            Bounds bounds = targetGrid.GetWorldBounds();
            float size = RegionSize;
            return new Vector2Int(Mathf.Max(1, Mathf.CeilToInt(bounds.size.x / size)),
                Mathf.Max(1, Mathf.CeilToInt(bounds.size.z / size)));
        }
    }

    private void DrawWorldMap()
    {
        Bounds bounds = targetGrid.GetWorldBounds();
        Vector2Int count = RegionCount;
        EditorGUILayout.LabelField("Карта мира", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"{bounds.size.x:0.#} × {bounds.size.z:0.#} м    |    участков: {count.x * count.y}    |    размер участка: {RegionSize:0.#} м");
        EditorGUILayout.HelpBox("Нажми на любой прямоугольник, чтобы открыть его клетки. Координаты X идут слева направо, Z — снизу вверх.", MessageType.Info);

        float tile = Mathf.Clamp(Mathf.Min((position.width - 50f) / count.x, 62f), 30f, 62f);
        float mapWidth = count.x * tile;
        float mapHeight = count.y * tile;
        Rect area = GUILayoutUtility.GetRect(mapWidth, mapHeight, GUILayout.ExpandWidth(false));
        float left = area.x + Mathf.Max(0f, (position.width - mapWidth - 20f) * 0.5f);
        for (int z = 0; z < count.y; z++)
        for (int x = 0; x < count.x; x++)
        {
            // Display Z=highest row at the top, while world Z grows upward.
            Rect tileRect = new Rect(left + x * tile, area.y + (count.y - 1 - z) * tile, tile - 2f, tile - 2f);
            bool selected = selectedRegion == new Vector2Int(x, z);
            EditorGUI.DrawRect(tileRect, selected ? new Color(0.18f, 0.48f, 0.72f) : new Color(0.24f, 0.27f, 0.31f));
            GUI.Label(tileRect, $"X{x}\nZ{z}", new GUIStyle(EditorStyles.whiteLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = selected ? FontStyle.Bold : FontStyle.Normal,
                fontSize = 11
            });
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && tileRect.Contains(Event.current.mousePosition))
            {
                selectedRegion = new Vector2Int(x, z);
                viewMode = ViewMode.Region;
                Event.current.Use();
                GUI.changed = true;
            }
        }
        EditorGUILayout.Space(8f);
        if (GUILayout.Button("Открыть выбранный участок", GUILayout.Height(28f)))
            viewMode = ViewMode.Region;
    }

    private void DrawRegionEditor()
    {
        Vector2Int count = RegionCount;
        selectedRegion.x = Mathf.Clamp(selectedRegion.x, 0, count.x - 1);
        selectedRegion.y = Mathf.Clamp(selectedRegion.y, 0, count.y - 1);

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Участок:", GUILayout.Width(65f));
        string[] options = new string[count.x * count.y];
        for (int z = 0; z < count.y; z++)
        for (int x = 0; x < count.x; x++)
            options[z * count.x + x] = $"Участок X{x} / Z{z}";
        int selectedIndex = selectedRegion.y * count.x + selectedRegion.x;
        int newIndex = EditorGUILayout.Popup(selectedIndex, options);
        if (newIndex != selectedIndex)
            selectedRegion = new Vector2Int(newIndex % count.x, newIndex / count.x);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        paintLayer = (PaintLayer)EditorGUILayout.EnumPopup("Редактируем:", paintLayer);
        cellPixels = EditorGUILayout.Slider("Размер клеток", cellPixels, 6f, 26f);
        EditorGUILayout.EndHorizontal();

        if (paintLayer == PaintLayer.Navigation)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Кисть:", GUILayout.Width(65f));
            traversalBrush = (WorldGrid.TraversalRule)EditorGUILayout.EnumPopup(traversalBrush);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.HelpBox("Зелёный — ходить можно. Красный — проход закрыт. Серый — автоматическое правило (по коллайдерам).", MessageType.None);
        }
        else
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Кисть:", GUILayout.Width(65f));
            buildingBrush = (WorldGrid.BuildRule)EditorGUILayout.EnumPopup(buildingBrush);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.HelpBox("Синий — строительство разрешено. Жёлтый — запрещено. Серый — правило по умолчанию.", MessageType.None);
        }

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Авто / стереть правило")) ApplyBrush(WorldGrid.TraversalRule.Automatic, WorldGrid.BuildRule.Default, true);
        if (GUILayout.Button("Вся карта"))
        {
            isPainting = false;
            viewMode = ViewMode.WorldMap;
        }
        EditorGUILayout.EndHorizontal();

        Bounds world = targetGrid.GetWorldBounds();
        float regionSize = RegionSize;
        float minX = world.min.x + selectedRegion.x * regionSize;
        float minZ = world.min.z + selectedRegion.y * regionSize;
        float maxX = Mathf.Min(minX + regionSize, world.max.x);
        float maxZ = Mathf.Min(minZ + regionSize, world.max.z);
        int startCellX = Mathf.FloorToInt((minX - world.min.x) / targetGrid.CellSize);
        int startCellZ = Mathf.FloorToInt((minZ - world.min.z) / targetGrid.CellSize);
        int columns = Mathf.Max(1, Mathf.CeilToInt((maxX - minX) / targetGrid.CellSize));
        int rows = Mathf.Max(1, Mathf.CeilToInt((maxZ - minZ) / targetGrid.CellSize));

        EditorGUILayout.LabelField($"{columns} × {rows} клеток    |    клетка {targetGrid.CellSize:0.##} × {targetGrid.CellSize:0.##} м", EditorStyles.miniBoldLabel);
        EditorGUILayout.LabelField("ЛКМ — рисовать. Зажми и веди мышью для непрерывной кисти. Ctrl+Z — отмена.", EditorStyles.miniLabel);

        float canvasWidth = columns * cellPixels + 2f;
        float canvasHeight = rows * cellPixels + 2f;
        scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.ExpandHeight(true));
        Rect canvas = GUILayoutUtility.GetRect(canvasWidth, canvasHeight, GUILayout.ExpandWidth(false), GUILayout.ExpandHeight(false));
        EditorGUI.DrawRect(canvas, new Color(0.12f, 0.13f, 0.15f));

        Event e = Event.current;
        bool paintEvent = (e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0 && !e.alt;
        if (paintEvent && canvas.Contains(e.mousePosition))
        {
            int localX = Mathf.FloorToInt((e.mousePosition.x - canvas.x) / cellPixels);
            int localRow = Mathf.FloorToInt((e.mousePosition.y - canvas.y) / cellPixels);
            int localZ = rows - 1 - localRow;
            if (localX >= 0 && localX < columns && localZ >= 0 && localZ < rows)
            {
                int cellX = startCellX + localX;
                int cellZ = startCellZ + localZ;
                if (cellX != lastPaintedX || cellZ != lastPaintedZ)
                {
                    PaintCell(new Vector2Int(cellX, cellZ));
                    lastPaintedX = cellX;
                    lastPaintedZ = cellZ;
                }
                isPainting = true;
                e.Use();
            }
        }
        if (e.type == EventType.MouseUp && e.button == 0)
        {
            isPainting = false;
            lastPaintedX = lastPaintedZ = int.MinValue;
        }

        for (int x = 0; x < columns; x++)
        for (int row = 0; row < rows; row++)
        {
            int z = rows - 1 - row;
            Vector2Int cell = new Vector2Int(startCellX + x, startCellZ + z);
            targetGrid.GetCellRules(cell, out WorldGrid.TraversalRule traversal, out WorldGrid.BuildRule building);
            Color color = GetCellColor(traversal, building);
            Rect cellRect = new Rect(canvas.x + x * cellPixels, canvas.y + row * cellPixels, cellPixels - 1f, cellPixels - 1f);
            EditorGUI.DrawRect(cellRect, color);
        }

        EditorGUILayout.EndScrollView();
        if (GUI.changed) Repaint();
    }

    private Color GetCellColor(WorldGrid.TraversalRule traversal, WorldGrid.BuildRule building)
    {
        if (paintLayer == PaintLayer.Navigation)
        {
            if (traversal == WorldGrid.TraversalRule.Walkable) return new Color(0.12f, 0.68f, 0.32f);
            if (traversal == WorldGrid.TraversalRule.Blocked) return new Color(0.78f, 0.20f, 0.20f);
            return new Color(0.34f, 0.36f, 0.39f);
        }
        if (building == WorldGrid.BuildRule.Allowed) return new Color(0.16f, 0.43f, 0.82f);
        if (building == WorldGrid.BuildRule.Blocked) return new Color(0.88f, 0.66f, 0.12f);
        return new Color(0.34f, 0.36f, 0.39f);
    }

    private void PaintCell(Vector2Int cell)
    {
        ApplyBrush(traversalBrush, buildingBrush, false, cell);
    }

    private void ApplyBrush(WorldGrid.TraversalRule traversal, WorldGrid.BuildRule building, bool reset)
    {
        if (reset)
        {
            // Reset current visible region only.
            Bounds world = targetGrid.GetWorldBounds();
            float size = RegionSize;
            int sx = Mathf.FloorToInt((world.min.x + selectedRegion.x * size - world.min.x) / targetGrid.CellSize);
            int sz = Mathf.FloorToInt((world.min.z + selectedRegion.y * size - world.min.z) / targetGrid.CellSize);
            int width = Mathf.CeilToInt(Mathf.Min(size, world.max.x - (world.min.x + selectedRegion.x * size)) / targetGrid.CellSize);
            int depth = Mathf.CeilToInt(Mathf.Min(size, world.max.z - (world.min.z + selectedRegion.y * size)) / targetGrid.CellSize);
            Undo.RecordObject(targetGrid, "Сбросить правила участка");
            for (int x = 0; x < width; x++)
            for (int z = 0; z < depth; z++)
                targetGrid.SetCell(new Vector2Int(sx + x, sz + z), WorldGrid.TraversalRule.Automatic, WorldGrid.BuildRule.Default);
            EditorUtility.SetDirty(targetGrid);
            Repaint();
        }
    }

    private void ApplyBrush(WorldGrid.TraversalRule traversal, WorldGrid.BuildRule building, bool reset, Vector2Int cell)
    {
        Undo.RecordObject(targetGrid, "Изменить клетку сетки");
        targetGrid.GetCellRules(cell, out WorldGrid.TraversalRule currentTraversal, out WorldGrid.BuildRule currentBuilding);
        if (paintLayer == PaintLayer.Navigation)
            targetGrid.SetCell(cell, traversalBrush, currentBuilding);
        else
            targetGrid.SetCell(cell, currentTraversal, buildingBrush);
        EditorUtility.SetDirty(targetGrid);
        Repaint();
    }
}
