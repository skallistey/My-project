using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Stores the visual ground as physically separated region tiles while keeping
/// the original full-size collider as the stable logical coordinate surface.
/// Only the tile under the player is brought back to logical world coordinates.
/// </summary>
[DisallowMultipleComponent]
public sealed class PseudoSceneGroundPartition : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField, Min(1f)] private float regionSize = 50f;
    [SerializeField, Min(100f)] private float storageOrigin = 10000f;
    [SerializeField, Min(1f)] private float storageSpacing = 60f;

    private readonly Dictionary<Vector2Int, Transform> tiles = new Dictionary<Vector2Int, Transform>();
    private Collider logicalGround;
    private Vector2Int activeRegion = new Vector2Int(int.MinValue, int.MinValue);
    private bool ready;

    public float RegionSize => regionSize;
    public Collider LogicalGround => logicalGround;
    public Vector2Int RegionCount
    {
        get
        {
            if (logicalGround == null) return Vector2Int.zero;
            Bounds b = logicalGround.bounds;
            return new Vector2Int(Mathf.Max(1, Mathf.CeilToInt(b.size.x / regionSize)),
                Mathf.Max(1, Mathf.CeilToInt(b.size.z / regionSize)));
        }
    }

    private void Awake()
    {
        logicalGround = GetComponent<Collider>();
        MeshRenderer originalRenderer = GetComponent<MeshRenderer>();
        if (originalRenderer != null) originalRenderer.enabled = false;

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null) player = playerObject.transform;
        }

        CacheTiles();
        if (logicalGround == null || player == null || tiles.Count == 0)
        {
            Debug.LogError("PseudoSceneGroundPartition: missing logical ground, player, or partition tiles.", this);
            enabled = false;
            return;
        }

        ready = true;
        RefreshActiveTile(true);
    }

    private void LateUpdate()
    {
        if (ready) RefreshActiveTile(false);
    }

    private void CacheTiles()
    {
        tiles.Clear();
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform tile = transform.GetChild(i);
            if (!TryParseTileName(tile.name, out Vector2Int region)) continue;
            if (tiles.ContainsKey(region))
            {
                Debug.LogError($"Duplicate ground tile for region {region}.", tile);
                continue;
            }
            tiles.Add(region, tile);
        }
    }

    private void RefreshActiveTile(bool force)
    {
        if (player == null || logicalGround == null) return;
        Bounds bounds = logicalGround.bounds;
        Vector2Int count = RegionCount;
        Vector2Int region = new Vector2Int(
            Mathf.Clamp(Mathf.FloorToInt((player.position.x - bounds.min.x) / regionSize), 0, count.x - 1),
            Mathf.Clamp(Mathf.FloorToInt((player.position.z - bounds.min.z) / regionSize), 0, count.y - 1));

        if (!force && region == activeRegion) return;
        if (!tiles.TryGetValue(region, out Transform nextTile))
        {
            Debug.LogError($"PseudoSceneGroundPartition: tile X{region.x} Z{region.y} was not found.", this);
            return;
        }

        // Put the incoming tile in place before parking the previous one,
        // so the visible floor never has a one-frame gap during region changes.
        float minX = bounds.min.x + region.x * regionSize;
        float minZ = bounds.min.z + region.y * regionSize;
        float width = Mathf.Min(regionSize, bounds.max.x - minX);
        float depth = Mathf.Min(regionSize, bounds.max.z - minZ);
        Vector3 center = new Vector3(minX + width * 0.5f, bounds.max.y, minZ + depth * 0.5f);
        nextTile.localPosition = transform.InverseTransformPoint(center);

        if (activeRegion.x != int.MinValue && tiles.TryGetValue(activeRegion, out Transform previousTile) && previousTile != nextTile)
            ParkTile(previousTile, activeRegion);

        activeRegion = region;
    }

    private void ParkTile(Transform tile, Vector2Int region)
    {
        Vector3 parkedWorld = new Vector3(storageOrigin + region.x * storageSpacing,
            logicalGround.bounds.max.y, storageOrigin + region.y * storageSpacing);
        tile.localPosition = transform.InverseTransformPoint(parkedWorld);
    }

    public Transform GetTile(Vector2Int region)
    {
        return tiles.TryGetValue(region, out Transform tile) ? tile : null;
    }

    /// <summary>Restores the serialized editor layout: every tile is parked remotely.</summary>
    public void RebuildStorageLayout()
    {
        CacheTiles();
        foreach (KeyValuePair<Vector2Int, Transform> pair in tiles)
            ParkTile(pair.Value, pair.Key);
        activeRegion = new Vector2Int(int.MinValue, int.MinValue);
    }

    private static bool TryParseTileName(string tileName, out Vector2Int region)
    {
        region = default;
        if (!tileName.StartsWith("Ground Tile X")) return false;
        int zMarker = tileName.IndexOf(" Z", 13);
        if (zMarker < 0) return false;
        string xText = tileName.Substring(13, zMarker - 13);
        string zText = tileName.Substring(zMarker + 2);
        if (!int.TryParse(xText, out int x) || !int.TryParse(zText, out int z))
            return false;
        region = new Vector2Int(x, z);
        return true;
    }
}
