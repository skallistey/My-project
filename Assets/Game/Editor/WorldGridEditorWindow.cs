using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public sealed class WorldGridEditorWindow : EditorWindow
{
    private enum ViewMode { WorldMap, Region }
    private const float DefaultCellPixels = 14f;
    private WorldGrid targetGrid;
    private PseudoSceneTransitionSystem transitionSystem;
    private ViewMode viewMode;
    private WorldGrid.CellType selectedType = WorldGrid.CellType.Walkable;
    private Vector2Int selectedRegion;
    private Vector2 scroll;
    private float cellPixels = DefaultCellPixels;
    private int lastPaintedX = int.MinValue;
    private int lastPaintedZ = int.MinValue;
    private bool selectionMode;
    private bool isSelectingArea;
    private bool hasSelection;
    private Vector2Int selectionStart;
    private Vector2Int selectionEnd;
    private struct ClipboardCell
    {
        public WorldGrid.CellType type;
        public WorldGrid.TraversalRule traversal;
        public WorldGrid.BuildRule building;
        public bool hasLink;
        public Vector2Int linkedCell;
    }
    private Dictionary<Vector2Int, ClipboardCell> cellClipboard = new Dictionary<Vector2Int, ClipboardCell>();
    private Vector2Int clipboardSize;
    private HashSet<Vector2Int> occupiedCellCache = new HashSet<Vector2Int>();
    private double nextOccupancyRefreshTime;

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

    private void OnDisable() { EditorApplication.hierarchyChanged -= FindSceneComponents; }

    private void FindSceneComponents()
    {
        if (targetGrid == null) targetGrid = FindAnyObjectByType<WorldGrid>();
        if (transitionSystem == null) transitionSystem = FindAnyObjectByType<PseudoSceneTransitionSystem>();
        Repaint();
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("ВИЗУАЛЬНЫЙ РЕДАКТОР СЕТКИ", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Выбери цвет и закрашивай клетки мышью.", EditorStyles.miniLabel);
        if (targetGrid == null)
        {
            EditorGUILayout.HelpBox("В открытой сцене не найден WorldGrid.", MessageType.Warning);
            targetGrid = (WorldGrid)EditorGUILayout.ObjectField("WorldGrid", targetGrid, typeof(WorldGrid), true);
            if (GUILayout.Button("Найти компоненты сцены")) FindSceneComponents();
            return;
        }
        if (targetGrid.GroundCollider == null)
        {
            EditorGUILayout.HelpBox("У WorldGrid не назначен Ground Collider.", MessageType.Error);
            return;
        }
        DrawToolbar();
        OnGUIShortcuts();
        EditorGUILayout.Space(4f);
        if (viewMode == ViewMode.WorldMap) DrawWorldMap(); else DrawRegionEditor();
    }

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        if (GUILayout.Toggle(viewMode == ViewMode.WorldMap, "Вся карта", EditorStyles.toolbarButton)) viewMode = ViewMode.WorldMap;
        if (GUILayout.Toggle(viewMode == ViewMode.Region, "Сетка участка", EditorStyles.toolbarButton)) viewMode = ViewMode.Region;
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Найти Ground", EditorStyles.toolbarButton)) Selection.activeGameObject = targetGrid.GroundCollider.gameObject;
        if (GUILayout.Button("Обновить", EditorStyles.toolbarButton)) Repaint();
        EditorGUILayout.EndHorizontal();
    }

    private float RegionSize
    {
        get
        {
            if (transitionSystem == null) transitionSystem = FindAnyObjectByType<PseudoSceneTransitionSystem>();
            if (transitionSystem == null) return 50f;
            SerializedObject so = new SerializedObject(transitionSystem);
            SerializedProperty p = so.FindProperty("regionSize");
            return p != null ? Mathf.Max(1f, p.floatValue) : 50f;
        }
    }

    private Vector2Int RegionCount
    {
        get
        {
            Bounds b = targetGrid.GetWorldBounds();
            return new Vector2Int(Mathf.Max(1, Mathf.CeilToInt(b.size.x / RegionSize)),
                Mathf.Max(1, Mathf.CeilToInt(b.size.z / RegionSize)));
        }
    }

    private void DrawWorldMap()
    {
        Bounds bounds = targetGrid.GetWorldBounds();
        Vector2Int count = RegionCount;
        EditorGUILayout.LabelField("Карта мира", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"{bounds.size.x:0.#} × {bounds.size.z:0.#} м | участков: {count.x * count.y}");
        float tile = Mathf.Clamp(Mathf.Min((position.width - 50f) / count.x, 62f), 30f, 62f);
        float mapWidth = count.x * tile;
        Rect area = GUILayoutUtility.GetRect(mapWidth, count.y * tile, GUILayout.ExpandWidth(false));
        float left = area.x + Mathf.Max(0f, (position.width - mapWidth - 20f) * 0.5f);
        for (int z=0;z<count.y;z++) for(int x=0;x<count.x;x++)
        {
            Rect r = new Rect(left+x*tile,area.y+(count.y-1-z)*tile,tile-2f,tile-2f);
            bool selected = selectedRegion == new Vector2Int(x,z);
            EditorGUI.DrawRect(r,selected?new Color(.18f,.48f,.72f):new Color(.24f,.27f,.31f));
            GUI.Label(r,$"X{x}\nZ{z}",new GUIStyle(EditorStyles.whiteLabel){alignment=TextAnchor.MiddleCenter,fontStyle=selected?FontStyle.Bold:FontStyle.Normal});
            if(Event.current.type==EventType.MouseDown && Event.current.button==0 && r.Contains(Event.current.mousePosition))
            { selectedRegion=new Vector2Int(x,z); viewMode=ViewMode.Region; Event.current.Use(); }
        }
    }

    private void DrawRegionEditor()
    {
        Vector2Int count=RegionCount;
        selectedRegion.x=Mathf.Clamp(selectedRegion.x,0,count.x-1);
        selectedRegion.y=Mathf.Clamp(selectedRegion.y,0,count.y-1);

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Участок:",GUILayout.Width(58f));
        string[] options=new string[count.x*count.y];
        for(int z=0;z<count.y;z++) for(int x=0;x<count.x;x++) options[z*count.x+x]=$"X{x} / Z{z}";
        int index=selectedRegion.y*count.x+selectedRegion.x;
        int next=EditorGUILayout.Popup(index,options,GUILayout.Width(170f));
        if(next!=index) selectedRegion=new Vector2Int(next%count.x,next/count.x);
        GUILayout.Space(12f);
        EditorGUILayout.LabelField("Размер клетки",GUILayout.Width(90f));
        cellPixels=EditorGUILayout.Slider(cellPixels,6f,26f);
        EditorGUILayout.EndHorizontal();

        DrawPalette();
        DrawEditToolbar();

        Bounds world=targetGrid.GetWorldBounds();
        float size=RegionSize;
        float minX=world.min.x+selectedRegion.x*size, minZ=world.min.z+selectedRegion.y*size;
        float maxX=Mathf.Min(minX+size,world.max.x), maxZ=Mathf.Min(minZ+size,world.max.z);
        int sx=Mathf.FloorToInt((minX-world.min.x)/targetGrid.CellSize);
        int sz=Mathf.FloorToInt((minZ-world.min.z)/targetGrid.CellSize);
        int columns=Mathf.Max(1,Mathf.CeilToInt((maxX-minX)/targetGrid.CellSize));
        int rows=Mathf.Max(1,Mathf.CeilToInt((maxZ-minZ)/targetGrid.CellSize));
        EditorGUILayout.LabelField($"{columns} × {rows} клеток | клетка {targetGrid.CellSize:0.##} м",EditorStyles.miniBoldLabel);

        float cw=columns*cellPixels+2f,ch=rows*cellPixels+2f;
        scroll=EditorGUILayout.BeginScrollView(scroll,GUILayout.ExpandHeight(true));
        Rect canvas=GUILayoutUtility.GetRect(cw,ch,GUILayout.ExpandWidth(false),GUILayout.ExpandHeight(false));
        EditorGUI.DrawRect(canvas,new Color(.12f,.13f,.15f));
        Event e=Event.current;
        if (TryGetCanvasCell(e.mousePosition, canvas, columns, rows, sx, sz, out Vector2Int hoveredCell))
        {
            if (selectionMode && e.type == EventType.MouseDown && e.button == 0 && !e.alt)
            {
                isSelectingArea = true; hasSelection = true;
                selectionStart = selectionEnd = hoveredCell; e.Use();
            }
            else if (selectionMode && e.type == EventType.MouseDrag && isSelectingArea && e.button == 0)
            { selectionEnd = hoveredCell; Repaint(); e.Use(); }
            else if (selectionMode && e.type == EventType.MouseUp && isSelectingArea && e.button == 0)
            { selectionEnd = hoveredCell; isSelectingArea = false; Repaint(); e.Use(); }
            else if (e.type == EventType.MouseDown && e.button == 1 && !e.alt)
            {
                if (ConfirmPassageRemoval(new[] { hoveredCell }, "очистить клетку"))
                {
                    Undo.RecordObject(targetGrid, "Очистить клетку сетки");
                    targetGrid.ClearCell(hoveredCell);
                    EditorUtility.SetDirty(targetGrid);
                    lastPaintedX = lastPaintedZ = int.MinValue;
                }
                e.Use();
            }
            else if (!selectionMode)
            {
                bool paint = (e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0 && !e.alt;
                if (paint && (hoveredCell.x != lastPaintedX || hoveredCell.y != lastPaintedZ))
                {
                    if (selectedType == WorldGrid.CellType.Passage && e.type == EventType.MouseDown &&
                        targetGrid.GetCellType(hoveredCell) == WorldGrid.CellType.Passage)
                        PassageCellLinkPopup.Open(targetGrid, hoveredCell);
                    else PaintCell(hoveredCell);
                    lastPaintedX = hoveredCell.x; lastPaintedZ = hoveredCell.y;
                    e.Use();
                }
            }
        }
        if (e.type == EventType.MouseUp && (e.button == 0 || e.button == 1))
            lastPaintedX = lastPaintedZ = int.MinValue;

        Bounds occupancyArea = new Bounds(new Vector3((minX+maxX)*0.5f, targetGrid.GetWorldBounds().center.y, (minZ+maxZ)*0.5f),
            new Vector3(maxX-minX, 60f, maxZ-minZ));
        if (EditorApplication.timeSinceStartup >= nextOccupancyRefreshTime)
        {
            occupiedCellCache = targetGrid.GetOccupiedCells(occupancyArea);
            nextOccupancyRefreshTime = EditorApplication.timeSinceStartup + 0.5d;
        }
        HashSet<Vector2Int> occupiedCells = occupiedCellCache;
        for(int x=0;x<columns;x++) for(int row=0;row<rows;row++)
        {
            int z=rows-1-row;
            Vector2Int cell=new Vector2Int(sx+x,sz+z);
            bool occupied = occupiedCells.Contains(cell);
            Color color = occupied ? new Color(.92f,.08f,.08f,.52f) : GetCellColor(cell);
            Rect r=new Rect(canvas.x+x*cellPixels,canvas.y+row*cellPixels,cellPixels-1f,cellPixels-1f);
            EditorGUI.DrawRect(r,color);
            if (occupied) GUI.Label(r, "■", EditorStyles.whiteBoldLabel);
            else if(targetGrid.GetCellType(cell)==WorldGrid.CellType.Passage && targetGrid.TryGetLinkedCell(cell,out Vector2Int dest))
                GUI.Label(r,"↔",EditorStyles.whiteBoldLabel);
        }
        if (hasSelection)
        {
            int left = Mathf.Min(selectionStart.x, selectionEnd.x) - sx;
            int right = Mathf.Max(selectionStart.x, selectionEnd.x) - sx;
            int bottom = Mathf.Min(selectionStart.y, selectionEnd.y) - sz;
            int top = Mathf.Max(selectionStart.y, selectionEnd.y) - sz;
            Rect selectionRect = new Rect(canvas.x + left*cellPixels, canvas.y + (rows-1-top)*cellPixels,
                (right-left+1)*cellPixels-1f, (top-bottom+1)*cellPixels-1f);
            DrawSelectionOutline(selectionRect);
        }
        EditorGUILayout.EndScrollView();
        if(GUI.changed) Repaint();
    }

    private bool TryGetCanvasCell(Vector2 mouse, Rect canvas, int columns, int rows, int sx, int sz, out Vector2Int cell)
    {
        cell = default;
        bool inside = canvas.Contains(mouse);
        if (!inside && !isSelectingArea) return false;
        mouse.x = Mathf.Clamp(mouse.x, canvas.x, canvas.xMax-1f);
        mouse.y = Mathf.Clamp(mouse.y, canvas.y, canvas.yMax-1f);
        int x = Mathf.FloorToInt((mouse.x-canvas.x)/cellPixels);
        int row = Mathf.FloorToInt((mouse.y-canvas.y)/cellPixels);
        int z = rows-1-row;
        if (x<0 || x>=columns || z<0 || z>=rows) return false;
        cell = new Vector2Int(sx+x,sz+z);
        return true;
    }

    private void DrawEditToolbar()
    {
        EditorGUILayout.BeginHorizontal();
        bool next = GUILayout.Toggle(selectionMode, "Выделение", "Button", GUILayout.Width(90f));
        if (next != selectionMode) { selectionMode = next; isSelectingArea = false; }
        GUI.enabled = hasSelection && !isSelectingArea;
        if (GUILayout.Button("Заливка", GUILayout.Width(75f))) CellFillColorPopup.Open(this);
        if (GUILayout.Button("Очистить", GUILayout.Width(75f))) ClearSelectedArea();
        if (GUILayout.Button("Копировать", GUILayout.Width(85f))) CopySelectedArea();
        GUI.enabled = cellClipboard.Count > 0 && hasSelection && !isSelectingArea;
        if (GUILayout.Button("Вставить", GUILayout.Width(75f))) PasteClipboard();
        GUI.enabled = true;
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Вся карта", GUILayout.Width(85f))) viewMode = ViewMode.WorldMap;
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.LabelField(selectionMode
            ? "ЛКМ + перетаскивание — выделить область. Выделение сохраняется."
            : "ЛКМ — рисовать; ПКМ — очистить клетку. Ctrl+C / Ctrl+V — копировать / вставить.",
            EditorStyles.miniLabel);
        if (hasSelection)
            EditorGUILayout.LabelField($"Выделено: {Mathf.Abs(selectionEnd.x-selectionStart.x)+1} × {Mathf.Abs(selectionEnd.y-selectionStart.y)+1} клеток", EditorStyles.miniBoldLabel);
    }

    private void OnGUIShortcuts()
    {
        Event e = Event.current;
        if (e.type != EventType.KeyDown || !e.control || !hasSelection || isSelectingArea) return;
        if (e.keyCode == KeyCode.C) { CopySelectedArea(); e.Use(); }
        else if (e.keyCode == KeyCode.V && cellClipboard.Count > 0) { PasteClipboard(); e.Use(); }
    }

    private bool ConfirmPassageRemoval(IEnumerable<Vector2Int> cells, string action)
    {
        List<int> ids = new List<int>();
        foreach (Vector2Int cell in cells)
        {
            int id = targetGrid.GetPassageId(cell);
            if (id > 0 && !ids.Contains(id)) ids.Add(id);
        }
        if (ids.Count == 0) return true;
        ids.Sort();
        return EditorUtility.DisplayDialog("Удаление точки перехода",
            $"При операции «{action}» будут затронуты фиолетовые точки с ID: {string.Join(", ", ids)}. Их связь может быть потеряна.\n\nДействительно продолжить?",
            "Да, продолжить", "Отмена");
    }

    private List<Vector2Int> GetSelectedCells()
    {
        List<Vector2Int> result = new List<Vector2Int>();
        int minX=Mathf.Min(selectionStart.x,selectionEnd.x), maxX=Mathf.Max(selectionStart.x,selectionEnd.x);
        int minZ=Mathf.Min(selectionStart.y,selectionEnd.y), maxZ=Mathf.Max(selectionStart.y,selectionEnd.y);
        for(int x=minX;x<=maxX;x++) for(int z=minZ;z<=maxZ;z++) result.Add(new Vector2Int(x,z));
        return result;
    }

    private void CopySelectedArea()
    {
        cellClipboard.Clear();
        int minX=Mathf.Min(selectionStart.x,selectionEnd.x), minZ=Mathf.Min(selectionStart.y,selectionEnd.y);
        int maxX=Mathf.Max(selectionStart.x,selectionEnd.x), maxZ=Mathf.Max(selectionStart.y,selectionEnd.y);
        clipboardSize = new Vector2Int(maxX-minX+1,maxZ-minZ+1);
        for(int x=minX;x<=maxX;x++) for(int z=minZ;z<=maxZ;z++)
        {
            Vector2Int cell=new Vector2Int(x,z);
            targetGrid.GetCellRules(cell,out WorldGrid.TraversalRule tr,out WorldGrid.BuildRule br);
            bool linked=targetGrid.TryGetLinkedCell(cell,out Vector2Int destination);
            cellClipboard[new Vector2Int(x-minX,z-minZ)] = new ClipboardCell {
                type=targetGrid.GetCellType(cell), traversal=tr, building=br,
                hasLink=linked, linkedCell=linked ? destination-new Vector2Int(minX,minZ) : default
            };
        }
        ShowNotification(new GUIContent($"Скопировано: {clipboardSize.x} × {clipboardSize.y}"));
    }

    private void PasteClipboard()
    {
        if(cellClipboard.Count==0 || !hasSelection) return;
        int minX=Mathf.Min(selectionStart.x,selectionEnd.x), minZ=Mathf.Min(selectionStart.y,selectionEnd.y);
        List<Vector2Int> overwritten = new List<Vector2Int>();
        foreach(var pair in cellClipboard) overwritten.Add(new Vector2Int(minX+pair.Key.x,minZ+pair.Key.y));
        if (!ConfirmPassageRemoval(overwritten, "вставить область")) return;
        Undo.RecordObject(targetGrid,"Вставить область сетки");
        foreach(var pair in cellClipboard)
        {
            Vector2Int dst=new Vector2Int(minX+pair.Key.x,minZ+pair.Key.y);
            targetGrid.ClearCell(dst);
            targetGrid.SetCellType(dst,pair.Value.type);
            targetGrid.SetCell(dst,pair.Value.traversal,pair.Value.building);
        }
        foreach(var pair in cellClipboard)
        {
            if(!pair.Value.hasLink || !cellClipboard.ContainsKey(pair.Value.linkedCell)) continue;
            Vector2Int a=new Vector2Int(minX+pair.Key.x,minZ+pair.Key.y);
            Vector2Int b=new Vector2Int(minX+pair.Value.linkedCell.x,minZ+pair.Value.linkedCell.y);
            if(a!=b) targetGrid.LinkPassageCells(a,b);
        }
        EditorUtility.SetDirty(targetGrid); Repaint();
    }

    private void ClearSelectedArea()
    {
        if(!hasSelection) return;
        int minX=Mathf.Min(selectionStart.x,selectionEnd.x), maxX=Mathf.Max(selectionStart.x,selectionEnd.x);
        int minZ=Mathf.Min(selectionStart.y,selectionEnd.y), maxZ=Mathf.Max(selectionStart.y,selectionEnd.y);
        List<Vector2Int> selectedCells = GetSelectedCells();
        if (!ConfirmPassageRemoval(selectedCells, "очистить область")) return;
        Undo.RecordObject(targetGrid,"Очистить выделенную область");
        foreach(Vector2Int cell in selectedCells) targetGrid.ClearCell(cell);
        EditorUtility.SetDirty(targetGrid); Repaint();
    }

    private void FillSelectedArea(Vector2Int a, Vector2Int b, WorldGrid.CellType fillType)
    {
        int minX=Mathf.Min(a.x,b.x), maxX=Mathf.Max(a.x,b.x);
        int minZ=Mathf.Min(a.y,b.y), maxZ=Mathf.Max(a.y,b.y);
        List<Vector2Int> selectedCells = GetSelectedCells();
        if (fillType != WorldGrid.CellType.Passage && !ConfirmPassageRemoval(selectedCells, "залить область другим цветом")) return;
        Undo.RecordObject(targetGrid, "Залить область сетки");
        foreach(Vector2Int cell in selectedCells) ApplyCellType(cell,fillType);
        EditorUtility.SetDirty(targetGrid);
        Repaint();
    }

    private void DrawSelectionOutline(Rect r)
    {
        Color c = Color.white;
        EditorGUI.DrawRect(new Rect(r.x,r.y,r.width,2f),c);
        EditorGUI.DrawRect(new Rect(r.x,r.yMax-2f,r.width,2f),c);
        EditorGUI.DrawRect(new Rect(r.x,r.y,2f,r.height),c);
        EditorGUI.DrawRect(new Rect(r.xMax-2f,r.y,2f,r.height),c);
    }

    private void DrawPalette()
    {
        EditorGUILayout.BeginHorizontal();
        DrawColorButton(WorldGrid.CellType.Walkable,new Color(.12f,.78f,.28f),"Зелёный — обычная клетка, персонаж может ходить.");
        DrawColorButton(WorldGrid.CellType.Path,new Color(1f,.82f,.08f),"Жёлтый — тропинка или дорога, ходить можно.");
        DrawColorButton(WorldGrid.CellType.BuildSite,new Color(.12f,.42f,1f),"Синий — место для строительства. Пока объект не установлен, клетка проходима.");
        DrawColorButton(WorldGrid.CellType.Blocked,new Color(.9f,.12f,.12f),"Красный — преграда: проход и действия запрещены.");
        DrawColorButton(WorldGrid.CellType.Passage,new Color(.68f,.2f,.9f),"Фиолетовый — точка перехода. Повторно нажми клетку, чтобы связать её с другой клеткой по ID.");
        EditorGUILayout.EndHorizontal();
    }

    private void DrawColorButton(WorldGrid.CellType type,Color color,string tooltip)
    {
        GUIContent content=new GUIContent(" ",tooltip);
        Color old=GUI.backgroundColor;
        GUI.backgroundColor=color;
        bool chosen=selectedType==type;
        if(GUILayout.Toggle(chosen,content,"Button",GUILayout.Width(30f),GUILayout.Height(27f)))
            selectedType=type;
        GUI.backgroundColor=old;
    }

    private Color GetCellColor(Vector2Int cell)
    {
        switch(targetGrid.GetCellType(cell))
        {
            case WorldGrid.CellType.Walkable:return new Color(.12f,.78f,.28f);
            case WorldGrid.CellType.Path:return new Color(1f,.82f,.08f);
            case WorldGrid.CellType.BuildSite:return new Color(.12f,.42f,1f);
            case WorldGrid.CellType.Blocked:return new Color(.9f,.12f,.12f);
            case WorldGrid.CellType.Passage:return new Color(.68f,.2f,.9f);
            default:
                targetGrid.GetCellRules(cell,out WorldGrid.TraversalRule tr,out WorldGrid.BuildRule br);
                if(tr==WorldGrid.TraversalRule.Blocked)return new Color(.9f,.12f,.12f);
                if(tr==WorldGrid.TraversalRule.Walkable)return new Color(.12f,.78f,.28f);
                if(br==WorldGrid.BuildRule.Allowed)return new Color(.12f,.42f,1f);
                if(br==WorldGrid.BuildRule.Blocked)return new Color(1f,.82f,.08f);
                return new Color(.34f,.36f,.39f);
        }
    }

    private void PaintCell(Vector2Int cell)
    {
        if (selectedType != WorldGrid.CellType.Passage &&
            !ConfirmPassageRemoval(new[] { cell }, "закрасить клетку другим цветом")) return;
        Undo.RecordObject(targetGrid,"Раскрасить клетку сетки");
        ApplyCellType(cell);
        EditorUtility.SetDirty(targetGrid);
        Repaint();
    }

    private void ApplyCellType(Vector2Int cell) { ApplyCellType(cell,selectedType); }
    private void ApplyCellType(Vector2Int cell,WorldGrid.CellType type)
    {
        targetGrid.SetCellType(cell,type);
        if(type==WorldGrid.CellType.Walkable||type==WorldGrid.CellType.Path||type==WorldGrid.CellType.BuildSite||type==WorldGrid.CellType.Passage)
            targetGrid.SetCell(cell,WorldGrid.TraversalRule.Walkable,type==WorldGrid.CellType.BuildSite?WorldGrid.BuildRule.Allowed:WorldGrid.BuildRule.Default);
        else if(type==WorldGrid.CellType.Blocked)
            targetGrid.SetCell(cell,WorldGrid.TraversalRule.Blocked,WorldGrid.BuildRule.Blocked);
    }
    public void FillSelection(WorldGrid.CellType type)
    { if(hasSelection) FillSelectedArea(selectionStart,selectionEnd,type); }
}

public sealed class PassageCellLinkPopup : EditorWindow
{
    private WorldGrid grid;
    private Vector2Int source;
    private Vector2Int destination;
    private int selectedIndex;
    private Vector2Int[] cells;
    private string[] ids;

    public static void Open(WorldGrid target,Vector2Int cell)
    {
        PassageCellLinkPopup w=CreateInstance<PassageCellLinkPopup>();
        w.grid=target; w.source=cell; w.BuildOptions();
        if(target.TryGetLinkedCell(cell,out Vector2Int linked))
        {
            for(int i=0;i<w.cells.Length;i++) if(w.cells[i]==linked) { w.selectedIndex=i; break; }
        }
        w.titleContent=new GUIContent("Связь перехода");
        w.position=new Rect(Screen.width/2f,Screen.height/2f,280f,145f);
        w.ShowUtility();
    }

    private void BuildOptions()
    {
        List<Vector2Int> passageCells = new List<Vector2Int>();
        List<int> passageIds = new List<int>();
        grid.GetPassageCells(passageCells, passageIds);
        List<Vector2Int> availableCells = new List<Vector2Int>();
        List<string> availableIds = new List<string>();
        for (int i = 0; i < passageCells.Count; i++)
        {
            if (passageCells[i] == source) continue;
            availableCells.Add(passageCells[i]);
            availableIds.Add($"ID {passageIds[i]} — {grid.GetCellId(passageCells[i])}");
        }
        cells = availableCells.ToArray();
        ids = availableIds.ToArray();
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField($"Исходная точка: ID {grid.GetPassageId(source)}",EditorStyles.boldLabel);
        EditorGUILayout.SelectableLabel(grid.GetCellId(source),EditorStyles.textField,GUILayout.Height(20f));
        EditorGUILayout.Space(5f);
        EditorGUILayout.LabelField("Связать с точкой");
        if (cells.Length == 0)
        {
            EditorGUILayout.HelpBox("Других фиолетовых точек пока нет. Создай ещё одну и нажми на неё для настройки связи.", MessageType.Info);
            if (GUILayout.Button("Закрыть")) Close();
            return;
        }
        selectedIndex=EditorGUILayout.Popup(selectedIndex,ids);
        if(GUILayout.Button("Связать",GUILayout.Height(27f)))
        {
            Undo.RecordObject(grid,"Связать точки перехода");
            destination=cells[Mathf.Clamp(selectedIndex,0,cells.Length-1)];
            grid.LinkPassageCells(source,destination);
            EditorUtility.SetDirty(grid);
            Close();
        }
    }
}

public sealed class CellFillColorPopup : EditorWindow
{
    private WorldGridEditorWindow owner;
    public static void Open(WorldGridEditorWindow window)
    {
        CellFillColorPopup popup=CreateInstance<CellFillColorPopup>();
        popup.owner=window; popup.titleContent=new GUIContent("Цвет заливки");
        popup.position=new Rect(Screen.width/2f,Screen.height/2f,245f,190f); popup.ShowUtility();
    }
    private void OnGUI()
    {
        EditorGUILayout.LabelField("Выбери цвет для выделенной области",EditorStyles.boldLabel);
        DrawOption(WorldGrid.CellType.Walkable,"Зелёный");
        DrawOption(WorldGrid.CellType.Path,"Жёлтый");
        DrawOption(WorldGrid.CellType.BuildSite,"Синий");
        DrawOption(WorldGrid.CellType.Blocked,"Красный");
        DrawOption(WorldGrid.CellType.Passage,"Фиолетовый");
    }
    private void DrawOption(WorldGrid.CellType type,string label)
    { if(GUILayout.Button(label,GUILayout.Height(25f))) { owner.FillSelection(type); Close(); } }
}
