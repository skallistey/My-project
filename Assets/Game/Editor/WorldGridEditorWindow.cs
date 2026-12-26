using UnityEditor;
using UnityEngine;

/// <summary>Scene-view painter for the shared rectangular world grid.</summary>
public sealed class WorldGridEditorWindow : EditorWindow
{
    private enum PaintLayer { Navigation, Building }
    private WorldGrid targetGrid;
    private PaintLayer paintLayer;
    private WorldGrid.TraversalRule traversalBrush = WorldGrid.TraversalRule.Blocked;
    private WorldGrid.BuildRule buildingBrush = WorldGrid.BuildRule.Blocked;
    private bool showGrid = true;
    private bool showCellFill = true;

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
            if (GUILayout.Button("Добавить WorldGrid выбранному Ground") && Selection.activeGameObject != null)
            {
                Undo.AddComponent<WorldGrid>(Selection.activeGameObject);
                targetGrid = Selection.activeGameObject.GetComponent<WorldGrid>();
            }
            return;
        }

        EditorGUILayout.LabelField("Размер клетки", targetGrid.CellSize.ToString("0.##") + " м");
        EditorGUILayout.HelpBox("Размер клетки задаётся в Inspector компонента WorldGrid. Рисование выполняется прямо в Scene View.", MessageType.None);
        showGrid = EditorGUILayout.Toggle("Показывать линии сетки", showGrid);
        showCellFill = EditorGUILayout.Toggle("Показывать заливку клеток", showCellFill);
        paintLayer = (PaintLayer)EditorGUILayout.EnumPopup("Слой кисти", paintLayer);

        if (paintLayer == PaintLayer.Navigation)
            traversalBrush = (WorldGrid.TraversalRule)EditorGUILayout.EnumPopup("Проходимость", traversalBrush);
        else
            buildingBrush = (WorldGrid.BuildRule)EditorGUILayout.EnumPopup("Строительство", buildingBrush);

        EditorGUILayout.HelpBox("В Scene View: удерживайте левую кнопку мыши и проводите по клеткам. Alt + ЛКМ оставляет управление камерой. Automatic/Default сбрасывает ручное правило.", MessageType.Info);
        if (GUILayout.Button("Выделить Ground"))
        {
            if (targetGrid.GroundCollider != null)
                Selection.activeGameObject = targetGrid.GroundCollider.gameObject;
        }
        if (GUILayout.Button("Обновить Scene View")) SceneView.RepaintAll();
    }

    private void OnSceneGUI(SceneView sceneView)
    {
        if (targetGrid == null || targetGrid.GroundCollider == null) return;
        Event e = Event.current;
        Bounds bounds = targetGrid.GetWorldBounds();
        float y = bounds.max.y + 0.025f;
        float size = targetGrid.CellSize;
        int width = Mathf.CeilToInt(bounds.size.x / size);
        int depth = Mathf.CeilToInt(bounds.size.z / size);

        Handles.zTest = UnityEngine.Rendering.CompareFunction.LessEqual;
        for (int x = 0; x < width; x++)
        for (int z = 0; z < depth; z++)
        {
            Vector2Int cell = new Vector2Int(x, z);
            Vector3 min = new Vector3(bounds.min.x + x * size, y, bounds.min.z + z * size);
            Vector3 max = new Vector3(Mathf.Min(min.x + size, bounds.max.x), y, Mathf.Min(min.z + size, bounds.max.z));
            Vector3[] corners =
            {
                new Vector3(min.x, y, min.z), new Vector3(max.x, y, min.z),
                new Vector3(max.x, y, max.z), new Vector3(min.x, y, max.z)
            };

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

            if (showCellFill && fill.a > 0f)
            {
                Handles.color = fill;
                Handles.DrawSolidRectangleWithOutline(corners, fill, new Color(fill.r, fill.g, fill.b, 0.65f));
            }
            if (showGrid)
            {
                Handles.color = new Color(0.15f, 0.85f, 1f, 0.55f);
                Handles.DrawAAPolyLine(1f, corners[0], corners[1], corners[2], corners[3], corners[0]);
            }
        }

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
        SceneView.RepaintAll();
    }
}