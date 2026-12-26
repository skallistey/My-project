using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Persistent rectangular XZ grid shared by navigation, construction and editor painting.
/// Attach this component to the Ground object (the object with the ground collider).
/// </summary>
[DisallowMultipleComponent]
public sealed class WorldGrid : MonoBehaviour
{
    public enum TraversalRule { Automatic, Walkable, Blocked }
    public enum BuildRule { Default, Allowed, Blocked }
    public enum CellType { Automatic, Walkable, Path, BuildSite, Blocked, Passage }

    [Serializable]
    private sealed class CellData
    {
        public int x;
        public int z;
        public TraversalRule traversal;
        public BuildRule building;
        public CellType type;
        public Vector2Int linkedCell;
        public bool hasLinkedCell;
        public int passageId;
    }

    [Header("Grid")]
    [SerializeField, Min(0.1f)] private float cellSize = 0.5f;
    [SerializeField] private Collider groundCollider;
    [SerializeField] private List<CellData> cells = new List<CellData>();
    [SerializeField, Min(1)] private int nextPassageId = 1;

    private readonly Dictionary<Vector2Int, CellData> lookup = new Dictionary<Vector2Int, CellData>();

    [Header("Runtime Grid Display")]
    [SerializeField] private Key gridToggleKey = Key.F4;
    [SerializeField] private Color runtimeGridColor = new Color(0.2f, 0.85f, 1f, 0.8f);
    [SerializeField, Min(0f)] private float runtimeGridHeightOffset = 0.035f;
    [SerializeField, Min(1f)] private float runtimeRegionSize = 50f;
    [SerializeField] private Transform runtimePlayer;
    private GameObject runtimeGridObject;
    private Mesh runtimeGridMesh;
    private Material runtimeGridMaterial;
    private GameObject runtimeCellOverlayObject;
    private Mesh runtimeCellOverlayMesh;
    private Material runtimeCellOverlayMaterial;
    private bool runtimeGridVisible;
    private Vector2Int displayedRegion = new Vector2Int(int.MinValue, int.MinValue);
    private Vector2Int overlayDisplayedRegion = new Vector2Int(int.MinValue, int.MinValue);

    public float CellSize => Mathf.Max(0.1f, cellSize);
    public Collider GroundCollider => groundCollider != null ? groundCollider : GetComponent<Collider>();

    private void Awake()
    {
        RebuildLookup();
        if (runtimePlayer == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                runtimePlayer = playerObject.transform;
        }
        CreateRuntimeGrid();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard[gridToggleKey].wasPressedThisFrame)
        {
            runtimeGridVisible = !runtimeGridVisible;
            if (runtimeGridVisible)
            {
                RefreshRuntimeGridRegion(true);
                RefreshRuntimeCellOverlay(true);
            }
            if (runtimeGridObject != null) runtimeGridObject.SetActive(runtimeGridVisible);
            if (runtimeCellOverlayObject != null) runtimeCellOverlayObject.SetActive(runtimeGridVisible);
        }

        if (runtimeGridVisible)
        {
            RefreshRuntimeGridRegion(false);
            RefreshRuntimeCellOverlay(false);
        }
    }

    private void CreateRuntimeGrid()
    {
        Collider ground = GroundCollider;
        if (ground == null)
            return;

        runtimeGridObject = new GameObject("Runtime Pseudo-scene Grid");
        runtimeGridObject.transform.SetParent(transform, false);
        runtimeGridMesh = new Mesh { name = "Runtime Pseudo-scene Grid Mesh" };

        MeshFilter filter = runtimeGridObject.AddComponent<MeshFilter>();
        filter.sharedMesh = runtimeGridMesh;
        MeshRenderer renderer = runtimeGridObject.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            runtimeGridMaterial = new Material(shader) { name = "Runtime Pseudo-scene Grid Material" };
            if (runtimeGridMaterial.HasProperty("_BaseColor"))
                runtimeGridMaterial.SetColor("_BaseColor", runtimeGridColor);
            if (runtimeGridMaterial.HasProperty("_Color"))
                runtimeGridMaterial.SetColor("_Color", runtimeGridColor);
            renderer.sharedMaterial = runtimeGridMaterial;
        }

        RefreshRuntimeGridRegion(true);
        CreateRuntimeCellOverlay();
        runtimeGridObject.SetActive(false);
    }

    private void RefreshRuntimeGridRegion(bool force)
    {
        Collider ground = GroundCollider;
        if (ground == null || runtimeGridMesh == null)
            return;

        if (runtimePlayer == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                runtimePlayer = playerObject.transform;
        }

        Bounds bounds = ground.bounds;
        Vector2Int region = runtimePlayer != null
            ? new Vector2Int(
                Mathf.Clamp(Mathf.FloorToInt((runtimePlayer.position.x - bounds.min.x) / runtimeRegionSize), 0,
                    Mathf.Max(0, Mathf.CeilToInt(bounds.size.x / runtimeRegionSize) - 1)),
                Mathf.Clamp(Mathf.FloorToInt((runtimePlayer.position.z - bounds.min.z) / runtimeRegionSize), 0,
                    Mathf.Max(0, Mathf.CeilToInt(bounds.size.z / runtimeRegionSize) - 1)))
            : Vector2Int.zero;

        if (!force && region == displayedRegion)
            return;

        displayedRegion = region;
        float minX = bounds.min.x + region.x * runtimeRegionSize;
        float minZ = bounds.min.z + region.y * runtimeRegionSize;
        float maxX = Mathf.Min(minX + runtimeRegionSize, bounds.max.x);
        float maxZ = Mathf.Min(minZ + runtimeRegionSize, bounds.max.z);
        int width = Mathf.Max(1, Mathf.CeilToInt((maxX - minX) / CellSize));
        int depth = Mathf.Max(1, Mathf.CeilToInt((maxZ - minZ) / CellSize));

        List<Vector3> vertices = new List<Vector3>((width + depth + 2) * 2);
        List<int> indices = new List<int>((width + depth + 2) * 2);
        float y = bounds.max.y + runtimeGridHeightOffset;

        void AddLine(Vector3 start, Vector3 end)
        {
            int index = vertices.Count;
            vertices.Add(transform.InverseTransformPoint(start));
            vertices.Add(transform.InverseTransformPoint(end));
            indices.Add(index);
            indices.Add(index + 1);
        }

        for (int x = 0; x <= width; x++)
        {
            float worldX = Mathf.Min(minX + x * CellSize, maxX);
            AddLine(new Vector3(worldX, y, minZ), new Vector3(worldX, y, maxZ));
        }
        for (int z = 0; z <= depth; z++)
        {
            float worldZ = Mathf.Min(minZ + z * CellSize, maxZ);
            AddLine(new Vector3(minX, y, worldZ), new Vector3(maxX, y, worldZ));
        }

        runtimeGridMesh.Clear();
        runtimeGridMesh.SetVertices(vertices);
        runtimeGridMesh.SetIndices(indices, MeshTopology.Lines, 0);
        runtimeGridMesh.RecalculateBounds();
    }

    private void CreateRuntimeCellOverlay()
    {
        runtimeCellOverlayObject = new GameObject("Runtime Grid Cell Colors");
        runtimeCellOverlayObject.transform.SetParent(transform, false);
        runtimeCellOverlayMesh = new Mesh { name = "Runtime Grid Cell Color Mesh" };
        runtimeCellOverlayObject.AddComponent<MeshFilter>().sharedMesh = runtimeCellOverlayMesh;
        MeshRenderer renderer = runtimeCellOverlayObject.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            runtimeCellOverlayMaterial = new Material(shader);
            renderer.sharedMaterial = runtimeCellOverlayMaterial;
        }
        RefreshRuntimeCellOverlay(true);
        runtimeCellOverlayObject.SetActive(false);
    }

    private void RefreshRuntimeCellOverlay(bool force)
    {
        if (!runtimeGridVisible || runtimeCellOverlayMesh == null || GroundCollider == null) return;
        Bounds bounds = GroundCollider.bounds;
        Vector2Int region = runtimePlayer != null
            ? new Vector2Int(Mathf.Clamp(Mathf.FloorToInt((runtimePlayer.position.x - bounds.min.x) / runtimeRegionSize), 0, Mathf.Max(0, Mathf.CeilToInt(bounds.size.x / runtimeRegionSize) - 1)),
                Mathf.Clamp(Mathf.FloorToInt((runtimePlayer.position.z - bounds.min.z) / runtimeRegionSize), 0, Mathf.Max(0, Mathf.CeilToInt(bounds.size.z / runtimeRegionSize) - 1)))
            : Vector2Int.zero;
        if (!force && region == overlayDisplayedRegion) return;
        overlayDisplayedRegion = region;
        float minX = bounds.min.x + region.x * runtimeRegionSize;
        float minZ = bounds.min.z + region.y * runtimeRegionSize;
        float maxX = Mathf.Min(minX + runtimeRegionSize, bounds.max.x);
        float maxZ = Mathf.Min(minZ + runtimeRegionSize, bounds.max.z);
        int width = Mathf.Max(1, Mathf.CeilToInt((maxX - minX) / CellSize));
        int depth = Mathf.Max(1, Mathf.CeilToInt((maxZ - minZ) / CellSize));
        var vertices = new List<Vector3>(width * depth * 4);
        var triangles = new List<int>(width * depth * 6);
        var colors = new List<Color>(width * depth * 4);
        Bounds occupancyArea = new Bounds(new Vector3((minX+maxX)*0.5f,bounds.center.y,(minZ+maxZ)*0.5f),
            new Vector3(maxX-minX,60f,maxZ-minZ));
        HashSet<Vector2Int> occupiedCells = GetOccupiedCells(occupancyArea);
        float y = bounds.max.y + runtimeGridHeightOffset * 0.65f;
        for (int x=0;x<width;x++) for(int z=0;z<depth;z++)
        {
            Vector2Int cell = WorldToCell(new Vector3(minX+(x+0.5f)*CellSize,y,minZ+(z+0.5f)*CellSize));
            bool occupied = occupiedCells.Contains(cell);
            if (!occupied && (!lookup.TryGetValue(cell,out CellData data) || data.type == CellType.Automatic)) continue;
            Color c = occupied ? new Color(0.92f,0.08f,0.08f,0.28f) : GetCellTypeColor(lookup[cell].type);
            c.a = occupied ? 0.28f : 0.30f;
            int i=vertices.Count;
            Vector3 a=transform.InverseTransformPoint(new Vector3(minX+x*CellSize,y,minZ+z*CellSize));
            Vector3 b=transform.InverseTransformPoint(new Vector3(Mathf.Min(minX+(x+1)*CellSize,maxX),y,minZ+z*CellSize));
            Vector3 d=transform.InverseTransformPoint(new Vector3(minX+x*CellSize,y,Mathf.Min(minZ+(z+1)*CellSize,maxZ)));
            Vector3 e=transform.InverseTransformPoint(new Vector3(Mathf.Min(minX+(x+1)*CellSize,maxX),y,Mathf.Min(minZ+(z+1)*CellSize,maxZ)));
            vertices.Add(a);vertices.Add(b);vertices.Add(d);vertices.Add(e);
            colors.Add(c);colors.Add(c);colors.Add(c);colors.Add(c);
            triangles.Add(i);triangles.Add(i+2);triangles.Add(i+1);
            triangles.Add(i+1);triangles.Add(i+2);triangles.Add(i+3);
        }
        runtimeCellOverlayMesh.Clear();
        runtimeCellOverlayMesh.SetVertices(vertices);
        runtimeCellOverlayMesh.SetColors(colors);
        runtimeCellOverlayMesh.SetTriangles(triangles,0);
        runtimeCellOverlayMesh.RecalculateBounds();
    }

    private static readonly Collider[] occupancyQueryResults = new Collider[64];

    /// <summary>Returns cells covered by scene colliders, excluding the ground and the player.</summary>
    public HashSet<Vector2Int> GetOccupiedCells(Bounds area)
    {
        HashSet<Vector2Int> occupied = new HashSet<Vector2Int>();
        Collider[] sceneColliders = FindObjectsByType<Collider>();
        Bounds groundBounds = GroundCollider != null ? GroundCollider.bounds : GetWorldBounds();
        float floorY = groundBounds.max.y;
        foreach (Collider sceneCollider in sceneColliders)
        {
            if (sceneCollider == null || !sceneCollider.enabled || sceneCollider.isTrigger ||
                sceneCollider == GroundCollider)
                continue;
            Transform root = sceneCollider.transform.root;
            if (root != null && root.CompareTag("Player")) continue;

            Bounds objectBounds = sceneCollider.bounds;
            if (objectBounds.max.y < floorY - 0.05f || objectBounds.min.y > floorY + 25f ||
                !objectBounds.Intersects(area))
                continue;

            float minX = Mathf.Max(objectBounds.min.x, area.min.x);
            float maxX = Mathf.Min(objectBounds.max.x, area.max.x) - 0.001f;
            float minZ = Mathf.Max(objectBounds.min.z, area.min.z);
            float maxZ = Mathf.Min(objectBounds.max.z, area.max.z) - 0.001f;
            if (maxX < minX || maxZ < minZ) continue;
            Vector2Int minCell = WorldToCell(new Vector3(minX, floorY, minZ));
            Vector2Int maxCell = WorldToCell(new Vector3(maxX, floorY, maxZ));
            for (int x = minCell.x; x <= maxCell.x; x++)
                for (int z = minCell.y; z <= maxCell.y; z++)
                    occupied.Add(new Vector2Int(x, z));
        }
        return occupied;
    }

    private bool IsCellOccupied(Vector2Int cell)
    {
        Vector3 center = CellCenter(cell);
        center.y += 10f;
        Vector3 halfExtents = new Vector3(CellSize * 0.48f, 10.05f, CellSize * 0.48f);
        int count = Physics.OverlapBoxNonAlloc(center, halfExtents, occupancyQueryResults,
            Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider candidate = occupancyQueryResults[i];
            if (candidate == null || candidate == GroundCollider)
                continue;
            Transform root = candidate.transform.root;
            if (root != null && root.CompareTag("Player")) continue;
            return true;
        }
        return false;
    }

    private static Color GetCellTypeColor(CellType type)
    {
        switch(type)
        {
            case CellType.Walkable: return new Color(0.12f,0.78f,0.28f);
            case CellType.Path: return new Color(1f,0.82f,0.08f);
            case CellType.BuildSite: return new Color(0.12f,0.42f,1f);
            case CellType.Blocked: return new Color(0.9f,0.12f,0.12f);
            case CellType.Passage: return new Color(0.68f,0.2f,0.9f);
            default: return Color.clear;
        }
    }

    public CellType GetCellType(Vector2Int cell)
    {
        return lookup.TryGetValue(cell,out CellData data) ? data.type : CellType.Automatic;
    }

    public bool TryGetLinkedCell(Vector2Int cell, out Vector2Int destination)
    {
        if (lookup.TryGetValue(cell,out CellData data) && data.type == CellType.Passage && data.hasLinkedCell)
        { destination=data.linkedCell; return true; }
        destination=default; return false;
    }

    public void SetCellType(Vector2Int cell, CellType type)
    {
        if (!lookup.TryGetValue(cell,out CellData data))
        {
            data=new CellData { x=cell.x, z=cell.y };
            cells.Add(data); lookup.Add(cell,data);
        }
        if (data.type == CellType.Passage && type != CellType.Passage && data.hasLinkedCell &&
            lookup.TryGetValue(data.linkedCell, out CellData linkedData) &&
            linkedData.hasLinkedCell && linkedData.linkedCell == cell)
            linkedData.hasLinkedCell = false;
        if (type == CellType.Passage && data.type != CellType.Passage)
            data.passageId = AllocatePassageId();
        data.type=type;
        if (type != CellType.Passage) { data.hasLinkedCell=false; data.passageId=0; }
        if (type == CellType.Automatic && data.traversal == TraversalRule.Automatic && data.building == BuildRule.Default)
        { cells.Remove(data); lookup.Remove(cell); }
    }

    public void ClearCell(Vector2Int cell)
    {
        if (lookup.TryGetValue(cell, out CellData data) && data.hasLinkedCell &&
            lookup.TryGetValue(data.linkedCell, out CellData linkedData) &&
            linkedData.hasLinkedCell && linkedData.linkedCell == cell)
        {
            // Keep the other endpoint as a passage, but remove its now-invalid link.
            linkedData.hasLinkedCell = false;
        }

        if (lookup.TryGetValue(cell, out data))
        {
            cells.Remove(data);
            lookup.Remove(cell);
        }
    }

    public void LinkPassageCells(Vector2Int source, Vector2Int destination)
    {
        if (source == destination) return;

        SetCellType(source, CellType.Passage);
        SetCellType(destination, CellType.Passage);
        SetCell(source, TraversalRule.Walkable, BuildRule.Default);
        SetCell(destination, TraversalRule.Walkable, BuildRule.Default);

        // Each passage point has exactly one partner. Remove any previous
        // reciprocal links before assigning the new pair.
        ClearReciprocalLink(source);
        ClearReciprocalLink(destination);

        CellData sourceData = lookup[source];
        CellData destinationData = lookup[destination];
        sourceData.linkedCell = destination;
        sourceData.hasLinkedCell = true;
        destinationData.linkedCell = source;
        destinationData.hasLinkedCell = true;
    }

    private void ClearReciprocalLink(Vector2Int cell)
    {
        if (!lookup.TryGetValue(cell, out CellData data) || !data.hasLinkedCell)
            return;

        if (lookup.TryGetValue(data.linkedCell, out CellData oldPartner) &&
            oldPartner.hasLinkedCell && oldPartner.linkedCell == cell)
            oldPartner.hasLinkedCell = false;

        data.hasLinkedCell = false;
    }

    public string GetCellId(Vector2Int cell) => $"X{cell.x} / Z{cell.y}";

    public int GetPassageId(Vector2Int cell)
    {
        return lookup.TryGetValue(cell, out CellData data) && data.type == CellType.Passage ? data.passageId : 0;
    }

    public void GetPassageCells(List<Vector2Int> passageCells, List<int> passageIds)
    {
        passageCells.Clear();
        passageIds.Clear();
        foreach (KeyValuePair<Vector2Int, CellData> pair in lookup)
        {
            if (pair.Value.type != CellType.Passage) continue;
            if (pair.Value.passageId <= 0) pair.Value.passageId = AllocatePassageId();
            passageCells.Add(pair.Key);
            passageIds.Add(pair.Value.passageId);
        }
        // Stable, readable ID order; this only sorts existing passage points.
        for (int i = 0; i < passageIds.Count - 1; i++)
            for (int j = i + 1; j < passageIds.Count; j++)
                if (passageIds[j] < passageIds[i])
                {
                    int id = passageIds[i]; passageIds[i] = passageIds[j]; passageIds[j] = id;
                    Vector2Int cell = passageCells[i]; passageCells[i] = passageCells[j]; passageCells[j] = cell;
                }
    }

    private int AllocatePassageId()
    {
        if (nextPassageId < 1) nextPassageId = 1;
        int id = nextPassageId++;
        return id;
    }

    private void OnValidate()
    {
        cellSize = Mathf.Max(0.1f, cellSize);
        if (groundCollider == null)
            groundCollider = GetComponent<Collider>();
        RebuildLookup();
    }

    private void RebuildLookup()
    {
        lookup.Clear();
        if (cells == null) cells = new List<CellData>();
        foreach (CellData cell in cells)
        {
            if (cell == null) continue;
            if (cell.type == CellType.Passage)
            {
                if (cell.passageId <= 0) cell.passageId = AllocatePassageId();
                else nextPassageId = Mathf.Max(nextPassageId, cell.passageId + 1);
            }
            else cell.passageId = 0;
            lookup[new Vector2Int(cell.x, cell.z)] = cell;
        }

        // Repair older saved grids that contain only one side of a passage link.
        foreach (CellData cell in cells)
        {
            if (cell == null || cell.type != CellType.Passage || !cell.hasLinkedCell)
                continue;

            if (lookup.TryGetValue(cell.linkedCell, out CellData partner) &&
                partner.type == CellType.Passage)
            {
                partner.linkedCell = new Vector2Int(cell.x, cell.z);
                partner.hasLinkedCell = true;
            }
            else
            {
                cell.hasLinkedCell = false;
            }
        }
    }

    public Bounds GetWorldBounds()
    {
        Collider ground = GroundCollider;
        return ground != null ? ground.bounds : new Bounds(transform.position, Vector3.zero);
    }

    public Vector2Int WorldToCell(Vector3 worldPosition)
    {
        Bounds bounds = GetWorldBounds();
        return new Vector2Int(
            Mathf.FloorToInt((worldPosition.x - bounds.min.x) / CellSize),
            Mathf.FloorToInt((worldPosition.z - bounds.min.z) / CellSize));
    }

    public Vector3 CellCenter(Vector2Int cell)
    {
        Bounds bounds = GetWorldBounds();
        return new Vector3(
            bounds.min.x + (cell.x + 0.5f) * CellSize,
            bounds.max.y,
            bounds.min.z + (cell.y + 0.5f) * CellSize);
    }

    /// <summary>Returns only authored traversal rules, without running a physics occupancy query.</summary>
    public bool TryGetTraversalOverride(Vector2Int cell, out bool walkable)
    {
        if (lookup.TryGetValue(cell, out CellData data) && data.traversal != TraversalRule.Automatic && data.type != CellType.BuildSite)
        {
            walkable = data.traversal == TraversalRule.Walkable;
            return true;
        }
        walkable = false;
        return false;
    }

    public bool TryGetWalkabilityOverride(Vector2Int cell, out bool walkable)
    {
        if (IsCellOccupied(cell))
        {
            walkable = false;
            return true;
        }
        return TryGetTraversalOverride(cell, out walkable);
    }

    public bool IsBuildable(Vector2Int cell)
    {
        return lookup.TryGetValue(cell, out CellData data) && data.building == BuildRule.Allowed;
    }

    public void SetCell(Vector2Int cell, TraversalRule traversal, BuildRule building)
    {
        if (!lookup.TryGetValue(cell, out CellData data))
        {
            data = new CellData { x = cell.x, z = cell.y };
            cells.Add(data);
            lookup.Add(cell, data);
        }
        data.traversal = traversal;
        data.building = building;
        if (traversal == TraversalRule.Automatic && building == BuildRule.Default)
        {
            cells.Remove(data);
            lookup.Remove(cell);
        }
    }

    private void OnDestroy()
    {
        if (runtimeGridMesh != null)
            Destroy(runtimeGridMesh);
        if (runtimeCellOverlayMesh != null) Destroy(runtimeCellOverlayMesh);
        if (runtimeCellOverlayMaterial != null) Destroy(runtimeCellOverlayMaterial);
        if (runtimeCellOverlayObject != null) Destroy(runtimeCellOverlayObject);
        if (runtimeGridMaterial != null)
            Destroy(runtimeGridMaterial);
        if (runtimeGridObject != null)
            Destroy(runtimeGridObject);
    }

    public void GetCellRules(Vector2Int cell, out TraversalRule traversal, out BuildRule building)
    {
        if (lookup.TryGetValue(cell, out CellData data))
        {
            traversal = data.traversal;
            building = data.building;
        }
        else
        {
            traversal = TraversalRule.Automatic;
            building = BuildRule.Default;
        }
    }
}