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

    [Serializable]
    private sealed class CellData
    {
        public int x;
        public int z;
        public TraversalRule traversal;
        public BuildRule building;
    }

    [Header("Grid")]
    [SerializeField, Min(0.1f)] private float cellSize = 0.5f;
    [SerializeField] private Collider groundCollider;
    [SerializeField] private List<CellData> cells = new List<CellData>();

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
    private bool runtimeGridVisible;
    private Vector2Int displayedRegion = new Vector2Int(int.MinValue, int.MinValue);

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
                RefreshRuntimeGridRegion(true);
            if (runtimeGridObject != null)
                runtimeGridObject.SetActive(runtimeGridVisible);
        }

        if (runtimeGridVisible)
            RefreshRuntimeGridRegion(false);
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
            lookup[new Vector2Int(cell.x, cell.z)] = cell;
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

    public bool TryGetWalkabilityOverride(Vector2Int cell, out bool walkable)
    {
        if (lookup.TryGetValue(cell, out CellData data) && data.traversal != TraversalRule.Automatic)
        {
            walkable = data.traversal == TraversalRule.Walkable;
            return true;
        }
        walkable = false;
        return false;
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