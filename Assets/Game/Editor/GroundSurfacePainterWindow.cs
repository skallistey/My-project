using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Cell painter for the persistent visual ground surface map.</summary>
public sealed class GroundSurfacePainterWindow : EditorWindow
{
    private static readonly string[] RegionLabels =
    {
        "X0/Z0", "X1/Z0", "X2/Z0", "X3/Z0", "X4/Z0", "X5/Z0", "X6/Z0", "X7/Z0",
        "X0/Z1", "X1/Z1", "X2/Z1", "X3/Z1", "X4/Z1", "X5/Z1", "X6/Z1", "X7/Z1",
        "X0/Z2", "X1/Z2", "X2/Z2", "X3/Z2", "X4/Z2", "X5/Z2", "X6/Z2", "X7/Z2",
        "X0/Z3", "X1/Z3", "X2/Z3", "X3/Z3", "X4/Z3", "X5/Z3", "X6/Z3", "X7/Z3",
        "X0/Z4", "X1/Z4", "X2/Z4", "X3/Z4", "X4/Z4", "X5/Z4", "X6/Z4", "X7/Z4"
    };

    private WorldGroundSurfaceMap surfaceMap;
    private int selectedRegionX;
    private int selectedRegionZ;
    private WorldGroundSurfaceMap.SurfaceType selectedType = WorldGroundSurfaceMap.SurfaceType.Path;
    private Vector2 scroll;
    private int lastPaintedX = int.MinValue;
    private int lastPaintedZ = int.MinValue;
    private const float RegionSize = 50f;
    private const float CellPixels = 7f;

    [MenuItem("Tools/World Grid/Рисование поверхности")]
    public static void Open()
    {
        GroundSurfacePainterWindow window = GetWindow<GroundSurfacePainterWindow>("Поверхность земли");
        window.minSize = new Vector2(430f, 420f);
        window.Show();
    }

    private void OnEnable()
    {
        Undo.undoRedoPerformed += HandleUndoRedo;
        FindOrCreateSurfaceMap();
    }

    private void OnDisable()
    {
        Undo.undoRedoPerformed -= HandleUndoRedo;
    }

    private void HandleUndoRedo()
    {
        if (surfaceMap == null) FindOrCreateSurfaceMap();
        if (surfaceMap != null) surfaceMap.RefreshSurfaceMap();
        SceneView.RepaintAll();
        Repaint();
    }

    private void OnSelectionChange()
    {
        FindOrCreateSurfaceMap();
        Repaint();
    }

    private void FindOrCreateSurfaceMap()
    {
        GameObject ground = GameObject.Find("World Ground");
        if (ground == null)
        {
            surfaceMap = null;
            return;
        }

        surfaceMap = ground.GetComponent<WorldGroundSurfaceMap>();
        if (surfaceMap == null)
        {
            Undo.AddComponent<WorldGroundSurfaceMap>(ground);
            surfaceMap = ground.GetComponent<WorldGroundSurfaceMap>();
            if (surfaceMap != null) EditorUtility.SetDirty(surfaceMap);
        }
    }

    private void OnGUI()
    {
        if (surfaceMap == null)
        {
            EditorGUILayout.HelpBox("В открытой сцене не найден объект World Ground. Открой игровую сцену и повтори.", MessageType.Warning);
            if (GUILayout.Button("Найти World Ground")) FindOrCreateSurfaceMap();
            return;
        }

        EditorGUILayout.LabelField("РИСОВАНИЕ ПОВЕРХНОСТИ", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Отдельная визуальная разметка. Не меняет проходимость и строительные правила World Grid.", EditorStyles.wordWrappedMiniLabel);
        DrawPalette();
        EditorGUILayout.Space(5f);
        DrawRegionSelector();
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Участок X{selectedRegionX} / Z{selectedRegionZ} · 50 × 50 м", EditorStyles.miniBoldLabel);
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Очистить участок", GUILayout.Width(125f)))
        {
            if (EditorUtility.DisplayDialog("Очистить поверхность", "Удалить всю нарисованную поверхность выбранного участка?", "Очистить", "Отмена"))
                ClearRegion();
        }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.LabelField($"Клетка {surfaceMap.CellSize:0.##} м · {Mathf.CeilToInt(RegionSize / surfaceMap.CellSize)} × {Mathf.CeilToInt(RegionSize / surfaceMap.CellSize)} клеток", EditorStyles.miniLabel);
        DrawCanvas();
        EditorGUILayout.HelpBox("ЛКМ — рисовать выбранным материалом; ПКМ — вернуть процедурную поверхность. Удерживай кнопку мыши для непрерывной линии. Ctrl+Z отменяет действие.", MessageType.Info);
    }

    private void DrawPalette()
    {
        EditorGUILayout.BeginHorizontal();
        DrawTypeButton(WorldGroundSurfaceMap.SurfaceType.Grass, "Трава", new Color32(82, 125, 48, 255));
        DrawTypeButton(WorldGroundSurfaceMap.SurfaceType.Soil, "Грунт", new Color32(119, 78, 43, 255));
        DrawTypeButton(WorldGroundSurfaceMap.SurfaceType.Sand, "Песок", new Color32(190, 163, 111, 255));
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.BeginHorizontal();
        DrawTypeButton(WorldGroundSurfaceMap.SurfaceType.Stone, "Камень", new Color32(112, 111, 105, 255));
        DrawTypeButton(WorldGroundSurfaceMap.SurfaceType.Mud, "Грязь", new Color32(72, 58, 43, 255));
        DrawTypeButton(WorldGroundSurfaceMap.SurfaceType.Path, "Дорожка", new Color32(145, 104, 65, 255));
        EditorGUILayout.EndHorizontal();
    }

    private void DrawTypeButton(WorldGroundSurfaceMap.SurfaceType type, string label, Color color)
    {
        Color old = GUI.backgroundColor;
        GUI.backgroundColor = color;
        bool selected = GUILayout.Toggle(selectedType == type, label, "Button", GUILayout.Height(25f));
        GUI.backgroundColor = old;
        if (selected) selectedType = type;
    }

    private void DrawRegionSelector()
    {
        for (int z = 4; z >= 0; z--)
        {
            EditorGUILayout.BeginHorizontal();
            for (int x = 0; x < 8; x++)
            {
                bool selected = selectedRegionX == x && selectedRegionZ == z;
                if (GUILayout.Toggle(selected, $"X{x}/Z{z}", "Button", GUILayout.Height(22f)))
                {
                    selectedRegionX = x;
                    selectedRegionZ = z;
                }
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    private void DrawCanvas()
    {
        int cellsPerSide = Mathf.Max(1, Mathf.CeilToInt(RegionSize / surfaceMap.CellSize));
        float canvasSize = cellsPerSide * CellPixels;
        scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.ExpandHeight(true));
        Rect canvas = GUILayoutUtility.GetRect(canvasSize, canvasSize, GUILayout.Width(canvasSize), GUILayout.Height(canvasSize));
        EditorGUI.DrawRect(canvas, new Color(0.17f, 0.22f, 0.14f));

        Event e = Event.current;
        if (TryGetCell(e.mousePosition, canvas, cellsPerSide, out Vector2Int hovered))
        {
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && (e.button == 0 || e.button == 1))
            {
                if (hovered.x != lastPaintedX || hovered.y != lastPaintedZ)
                {
                    Paint(hovered, e.button == 0 ? selectedType : WorldGroundSurfaceMap.SurfaceType.None);
                    lastPaintedX = hovered.x;
                    lastPaintedZ = hovered.y;
                }
                e.Use();
            }
        }
        if (e.type == EventType.MouseUp) lastPaintedX = lastPaintedZ = int.MinValue;

        List<Vector2Int> painted = new List<Vector2Int>();
        List<WorldGroundSurfaceMap.SurfaceType> types = new List<WorldGroundSurfaceMap.SurfaceType>();
        surfaceMap.GetPaintedCells(painted, types);
        for (int i = 0; i < painted.Count; i++)
        {
            Vector2Int cell = painted[i];
            int localX = cell.x - selectedRegionX * cellsPerSide;
            int localZ = cell.y - selectedRegionZ * cellsPerSide;
            if (localX < 0 || localZ < 0 || localX >= cellsPerSide || localZ >= cellsPerSide) continue;
            Rect r = new Rect(canvas.x + localX * CellPixels, canvas.y + (cellsPerSide - 1 - localZ) * CellPixels, CellPixels - 1f, CellPixels - 1f);
            EditorGUI.DrawRect(r, GetColor(types[i]));
        }
        EditorGUILayout.EndScrollView();
    }

    private bool TryGetCell(Vector2 mouse, Rect canvas, int cellsPerSide, out Vector2Int cell)
    {
        cell = default;
        if (!canvas.Contains(mouse)) return false;
        int x = Mathf.FloorToInt((mouse.x - canvas.x) / CellPixels);
        int row = Mathf.FloorToInt((mouse.y - canvas.y) / CellPixels);
        int z = cellsPerSide - 1 - row;
        if (x < 0 || z < 0 || x >= cellsPerSide || z >= cellsPerSide) return false;
        cell = new Vector2Int(selectedRegionX * cellsPerSide + x, selectedRegionZ * cellsPerSide + z);
        return true;
    }

    private void Paint(Vector2Int cell, WorldGroundSurfaceMap.SurfaceType type)
    {
        Undo.RecordObject(surfaceMap, "Нарисовать поверхность земли");
        surfaceMap.SetSurface(cell, type);
        EditorUtility.SetDirty(surfaceMap);
        SceneView.RepaintAll();
        Repaint();
    }

    private void ClearRegion()
    {
        int cellsPerSide = Mathf.Max(1, Mathf.CeilToInt(RegionSize / surfaceMap.CellSize));
        Undo.RecordObject(surfaceMap, "Очистить участок поверхности");
        surfaceMap.ClearRegionCells(new Vector2Int(selectedRegionX * cellsPerSide, selectedRegionZ * cellsPerSide), cellsPerSide, cellsPerSide);
        EditorUtility.SetDirty(surfaceMap);
        SceneView.RepaintAll();
        Repaint();
    }

    private static Color GetColor(WorldGroundSurfaceMap.SurfaceType type)
    {
        switch (type)
        {
            case WorldGroundSurfaceMap.SurfaceType.Grass: return new Color32(82, 125, 48, 255);
            case WorldGroundSurfaceMap.SurfaceType.Soil: return new Color32(119, 78, 43, 255);
            case WorldGroundSurfaceMap.SurfaceType.Sand: return new Color32(190, 163, 111, 255);
            case WorldGroundSurfaceMap.SurfaceType.Stone: return new Color32(112, 111, 105, 255);
            case WorldGroundSurfaceMap.SurfaceType.Mud: return new Color32(72, 58, 43, 255);
            case WorldGroundSurfaceMap.SurfaceType.Path: return new Color32(145, 104, 65, 255);
            default: return Color.clear;
        }
    }
}
