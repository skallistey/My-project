using UnityEditor;
using UnityEngine;

/// <summary>Scene-view painter for the shared rectangular world grid.</summary>
public sealed class WorldGridEditorWindow : EditorWindow
{
    private enum PaintLayer { Navigation, Building }

    // Drawing thousands of individual cell polygons on every SceneView repaint
    // can stall the entire Unity editor. Keep previews opt-in and strictly bounded.
    private const int MaxGridLinesPerAxis = 400;
    private const int MaxFilledCells = 1024;

    private WorldGrid targetGrid;
    private PaintLayer paintLayer;
    private WorldGrid.TraversalRule traversalBrush = WorldGrid.TraversalRule.Blocked;
    private WorldGrid.BuildRule buildingBrush = WorldGrid.BuildRule.Blocked;
    private bool showGrid;
    private bool showCellFill;

    [MenuItem("Tools/World Grid Editor")]
    private static void Open() => GetWindow<WorldGridEditorWindow>("World Grid");

    private void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        if (Selection.activeGameObject != null)
            targetGrid = Selection.activeGameObject.GetComponent<WorldGrid>();
    }

    private void OnDisable() => SceneView.duringSceneGui -= OnSceneGUI;

    private void OnGUI()
    {
        EditorGUILayout.LabelField("World Grid — прямоугольная сетка X/Z", EditorStyles.boldLabel);
        targetGrid = (WorldGrid)EditorGUILayout.ObjectField("Grid component", targetGrid, typeof(WorldGrid), true);

        if (targetGrid == null)
        {
            EditorGUILayout.HelpBox("Добавьте компонент WorldGrid на объект Ground и назначьте его здесь.", MessageType.Info);
            GameObject selectedGround = Selection.activeGameObject;
            if (selectedGround != null)
            {
                // Reuse an existing component. AddComponent must never be called
                // when the selected Ground already owns a WorldGrid.
                WorldGrid existingGrid = selectedGround.GetComponent<WorldGrid>();
                if (existingGrid != null)
                {
                    targetGrid = existingGrid;
                }
                else if (GUILayout.Button("Добавить WorldGrid выбранному Ground"))
                {
                    targetGrid = Undo.AddComponent<WorldGrid>(selectedGround);
                }
            }
            return;
        }

        EditorGUILayout.LabelField("Размер клетки правил", targetGrid.CellSize.ToString("0.##") + " м");
        Bounds gridBounds = targetGrid.GetWorldBounds();
        int navWidth = Mathf.Max(1, Mathf.FloorToInt(gridBounds.size.x / 2f));
        int navDepth = Mathf.Max(1, Mathf.FloorToInt(gridBounds.size.z / 2f));
        long estimatedNavigationCells = (long)navWidth * navDepth;
        EditorGUILayout.LabelField("Оценка клеток навигации (шаг 2 м)", estimatedNavigationCells.ToString("N0"));
        if (estimatedNavigationCells > 30000)
            EditorGUILayout.HelpBox("Локация слишком велика для одной навигационной сетки. Разделите её на отдельные сцены/локации или увеличьте шаг навигации.", MessageType.Error);
        else
            EditorGUILayout.HelpBox("Навигация использует отдельный шаг 2 м; правила WorldGrid и кисть сохраняют собственный размер клетки.", MessageType.Info);
        EditorGUILayout.HelpBox("Предпросмотр выключен по умолчанию, чтобы не нагружать Scene View. Кисть работает и без отображения сетки.", MessageType.Info);
        showGrid = EditorGUILayout.Toggle("Показывать линии сетки", showGrid);
        showCellFill = EditorGUILayout.Toggle("Показывать заливку клеток", showCellFill);
        paintLayer = (PaintLayer)EditorGUILayout.EnumPopup("Слой кисти", paintLayer);

        if (paintLayer == PaintLayer.Navigation)
            traversalBrush = (WorldGrid.TraversalRule)EditorGUILayout.EnumPopup("Проходимость", traversalBrush);
        else
            buildingBrush = (WorldGrid.BuildRule)EditorGUILayout.EnumPopup("Строительство", buildingBrush);

        EditorGUILayout.HelpBox("В Scene View: удерживайте левую кнопку мыши и проводите по клеткам. Alt + ЛКМ оставляет управление камерой. Automatic/Default сбрасывает ручное правило.", MessageType.Info);
        if (GUILayout.Button("Выделить Ground") && targetGrid.GroundCollider != null)
            Selection.activeGameObject = targetGrid.GroundCollider.gameObject;
    }

    private void OnSceneGUI(SceneView sceneView)
    {
        if (targetGrid == null || targetGrid.GroundCollider == null)
            return;

        Event e = Event.current;
        Bounds bounds = targetGrid.GetWorldBounds();
        float size = targetGrid.CellSize;
        int width = Mathf.CeilToInt(bounds.size.x / size);
        int depth = Mathf.CeilToInt(bounds.size.z / size);
        if (width <= 0 || depth <= 0)
            return;

        if (showGrid)
            DrawGridLines(bounds, size, width, depth);

        long totalCells = (long)width * depth;
        if (showCellFill && totalCells <= MaxFilledCells)
            DrawCellFills(bounds, size, width, depth);

        // Painting is independent from preview rendering.
        if (e.alt || (e.type != EventType.MouseDown && e.type != EventType.MouseDrag) || e.button != 0)
            return;

        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
        if (!targetGrid.GroundCollider.Raycast(ray, out RaycastHit hit, 10000f))
            return;

        Vector2Int paintCell = targetGrid.WorldToCell(hit.point);
        if (paintCell.x < 0 || paintCell.y < 0 || paintCell.x >= width || paintCell.y >= depth)
            return;

        Undo.RecordObject(targetGrid, "Paint World Grid Cell");
        targetGrid.GetCellRules(paintCell, out var currentTraversal, out var currentBuilding);
        if (paintLayer == PaintLayer.Navigation)
            targetGrid.SetCell(paintCell, traversalBrush, currentBuilding);
        else
            targetGrid.SetCell(paintCell, currentTraversal, buildingBrush);

        EditorUtility.SetDirty(targetGrid);
        e.Use();
    }

    private static void DrawGridLines(Bounds bounds, float size, int width, int depth)
    {
        float y = bounds.max.y + 0.025f;
        Handles.zTest = UnityEngine.Rendering.CompareFunction.LessEqual;
        Handles.color = new Color(0.15f, 0.85f, 1f, 0.55f);

        // Draw a bounded number of long lines instead of four polygons per cell.
        int xStride = Mathf.Max(1, Mathf.CeilToInt((float)width / MaxGridLinesPerAxis));
        int zStride = Mathf.Max(1, Mathf.CeilToInt((float)depth / MaxGridLinesPerAxis));

        for (int x = 0; x <= width; x += xStride)
        {
            float worldX = Mathf.Min(bounds.min.x + x * size, bounds.max.x);
            Handles.DrawLine(
                new Vector3(worldX, y, bounds.min.z),
                new Vector3(worldX, y, bounds.max.z));
        }
        if (width % xStride != 0)
            Handles.DrawLine(new Vector3(bounds.max.x, y, bounds.min.z), new Vector3(bounds.max.x, y, bounds.max.z));

        for (int z = 0; z <= depth; z += zStride)
        {
            float worldZ = Mathf.Min(bounds.min.z + z * size, bounds.max.z);
            Handles.DrawLine(
                new Vector3(bounds.min.x, y, worldZ),
                new Vector3(bounds.max.x, y, worldZ));
        }
        if (depth % zStride != 0)
            Handles.DrawLine(new Vector3(bounds.min.x, y, bounds.max.z), new Vector3(bounds.max.x, y, bounds.max.z));
    }

    private void DrawCellFills(Bounds bounds, float size, int width, int depth)
    {
        float y = bounds.max.y + 0.026f;
        for (int x = 0; x < width; x++)
        for (int z = 0; z < depth; z++)
        {
            Vector2Int cell = new Vector2Int(x, z);
            targetGrid.GetCellRules(cell, out var traversal, out var building);

            Color fill = new Color(0f, 0f, 0f, 0f);
            if (paintLayer == PaintLayer.Navigation)
            {
                if (traversal == WorldGrid.TraversalRule.Walkable) fill = new Color(0.1f, 0.85f, 0.25f, 0.22f);
                else if (traversal == WorldGrid.TraversalRule.Blocked) fill = new Color(0.95f, 0.12f, 0.12f, 0.30f);
            }
            else
            {
                if (building == WorldGrid.BuildRule.Allowed) fill = new Color(0.1f, 0.45f, 1f, 0.24f);
                else if (building == WorldGrid.BuildRule.Blocked) fill = new Color(1f, 0.7f, 0.05f, 0.28f);
            }

            if (fill.a <= 0f)
                continue;

            float minX = bounds.min.x + x * size;
            float minZ = bounds.min.z + z * size;
            Vector3[] corners =
            {
                new Vector3(minX, y, minZ),
                new Vector3(Mathf.Min(minX + size, bounds.max.x), y, minZ),
                new Vector3(Mathf.Min(minX + size, bounds.max.x), y, Mathf.Min(minZ + size, bounds.max.z)),
                new Vector3(minX, y, Mathf.Min(minZ + size, bounds.max.z))
            };
            Handles.color = fill;
            Handles.DrawSolidRectangleWithOutline(corners, fill, new Color(fill.r, fill.g, fill.b, 0.65f));
        }
    }
}
