using System;
using System.Collections.Generic;
using UnityEngine;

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

    public float CellSize => Mathf.Max(0.1f, cellSize);
    public Collider GroundCollider => groundCollider != null ? groundCollider : GetComponent<Collider>();

    private void Awake() => RebuildLookup();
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
        if (!lookup.TryGetValue(cell, out CellData data)) return true;
        return data.building != BuildRule.Blocked;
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