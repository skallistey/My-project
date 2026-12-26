using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Persistent visual surface painting for the shared world ground.
/// This data is deliberately separate from WorldGrid traversal/build rules.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class WorldGroundSurfaceMap : MonoBehaviour
{
    public enum SurfaceType { None, Grass, Soil, Sand, Stone, Mud, Path }

    [Serializable]
    private sealed class SurfaceCell
    {
        public int x;
        public int z;
        public SurfaceType type;
    }

    [Header("Surface painting")]
    [SerializeField, Min(0.1f)] private float cellSize = 0.5f;
    [SerializeField] private Collider groundCollider;
    [SerializeField] private List<SurfaceCell> paintedCells = new List<SurfaceCell>();

    private readonly Dictionary<Vector2Int, SurfaceCell> lookup = new Dictionary<Vector2Int, SurfaceCell>();
    private Texture2D surfaceTexture;
    private Vector2 textureOrigin;
    private Vector2 textureSize;
    private int textureWidth;
    private int textureHeight;

    public float CellSize => Mathf.Max(0.1f, cellSize);
    public Collider GroundCollider => groundCollider != null ? groundCollider : GetComponent<Collider>();
    public Vector2Int CellCount
    {
        get
        {
            Bounds bounds = GetGroundBounds();
            return new Vector2Int(
                Mathf.Max(1, Mathf.CeilToInt(bounds.size.x / CellSize)),
                Mathf.Max(1, Mathf.CeilToInt(bounds.size.z / CellSize)));
        }
    }

    private void OnEnable()
    {
        RebuildLookup();
        RebuildTexture();
    }

    private void OnDisable()
    {
        ClearGlobalBinding();
        ReleaseTexture();
    }

    private void OnDestroy()
    {
        ClearGlobalBinding();
        ReleaseTexture();
    }

    private void OnValidate()
    {
        cellSize = Mathf.Max(0.1f, cellSize);
        if (groundCollider == null) groundCollider = GetComponent<Collider>();
        RebuildLookup();
        RebuildTexture();
    }

    private Bounds GetGroundBounds()
    {
        Collider ground = GroundCollider;
        return ground != null ? ground.bounds : new Bounds(transform.position, new Vector3(400f, 1f, 250f));
    }

    private void RebuildLookup()
    {
        lookup.Clear();
        if (paintedCells == null) paintedCells = new List<SurfaceCell>();
        foreach (SurfaceCell cell in paintedCells)
        {
            if (cell == null || cell.type == SurfaceType.None) continue;
            lookup[new Vector2Int(cell.x, cell.z)] = cell;
        }
    }

    public void RefreshSurfaceMap()
    {
        RebuildLookup();
        RebuildTexture();
    }

    public SurfaceType GetSurface(Vector2Int cell)
    {
        return lookup.TryGetValue(cell, out SurfaceCell data) ? data.type : SurfaceType.None;
    }

    public void SetSurface(Vector2Int cell, SurfaceType type)
    {
        if (!lookup.TryGetValue(cell, out SurfaceCell data))
        {
            if (type == SurfaceType.None) return;
            data = new SurfaceCell { x = cell.x, z = cell.y, type = type };
            paintedCells.Add(data);
            lookup.Add(cell, data);
        }
        else if (type == SurfaceType.None)
        {
            paintedCells.Remove(data);
            lookup.Remove(cell);
        }
        else
        {
            data.type = type;
        }

        UpdateTexturePixel(cell, type);
    }

    public void ClearRegionCells(Vector2Int start, int width, int height)
    {
        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                Vector2Int cell = start + new Vector2Int(x, z);
                if (!lookup.TryGetValue(cell, out SurfaceCell data)) continue;
                lookup.Remove(cell);
                paintedCells.Remove(data);
            }
        }
        RebuildTexture();
    }

    public void ClearAll()
    {
        paintedCells.Clear();
        lookup.Clear();
        if (surfaceTexture != null)
        {
            Color32[] pixels = new Color32[textureWidth * textureHeight];
            surfaceTexture.SetPixels32(pixels);
            surfaceTexture.Apply(false, false);
            BindTexture();
        }
    }

    public void GetPaintedCells(List<Vector2Int> cells, List<SurfaceType> types)
    {
        cells.Clear();
        types.Clear();
        foreach (KeyValuePair<Vector2Int, SurfaceCell> pair in lookup)
        {
            cells.Add(pair.Key);
            types.Add(pair.Value.type);
        }
    }

    private void RebuildTexture()
    {
        Bounds bounds = GetGroundBounds();
        textureOrigin = new Vector2(bounds.min.x, bounds.min.z);
        textureSize = new Vector2(Mathf.Max(0.01f, bounds.size.x), Mathf.Max(0.01f, bounds.size.z));
        textureWidth = Mathf.Clamp(Mathf.CeilToInt(textureSize.x / CellSize), 1, 2048);
        textureHeight = Mathf.Clamp(Mathf.CeilToInt(textureSize.y / CellSize), 1, 2048);

        ReleaseTexture();
        surfaceTexture = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false, false)
        {
            name = "World Ground Painted Surface Map",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };

        Color32[] pixels = new Color32[textureWidth * textureHeight];
        foreach (KeyValuePair<Vector2Int, SurfaceCell> pair in lookup)
        {
            int x = pair.Key.x;
            int z = pair.Key.y;
            if (x < 0 || z < 0 || x >= textureWidth || z >= textureHeight) continue;
            pixels[z * textureWidth + x] = EncodeSurface(pair.Value.type);
        }
        surfaceTexture.SetPixels32(pixels);
        surfaceTexture.Apply(false, false);
        BindTexture();
    }

    private void UpdateTexturePixel(Vector2Int cell, SurfaceType type)
    {
        if (surfaceTexture == null)
        {
            RebuildTexture();
            return;
        }
        if (cell.x < 0 || cell.y < 0 || cell.x >= textureWidth || cell.y >= textureHeight) return;
        surfaceTexture.SetPixel(cell.x, cell.y, EncodeSurface(type));
        surfaceTexture.Apply(false, false);
        BindTexture();
    }

    private void BindTexture()
    {
        if (surfaceTexture == null) return;
        Shader.SetGlobalTexture("_WorldSurfaceMap", surfaceTexture);
        Shader.SetGlobalVector("_WorldSurfaceOrigin", new Vector4(textureOrigin.x, textureOrigin.y, 0f, 0f));
        Shader.SetGlobalVector("_WorldSurfaceSize", new Vector4(textureSize.x, textureSize.y, 0f, 0f));
        Shader.SetGlobalFloat("_WorldSurfaceMapEnabled", 1f);
    }

    private void ClearGlobalBinding()
    {
        Shader.SetGlobalFloat("_WorldSurfaceMapEnabled", 0f);
    }

    private void ReleaseTexture()
    {
        if (surfaceTexture == null) return;
        if (Application.isPlaying) Destroy(surfaceTexture);
        else DestroyImmediate(surfaceTexture);
        surfaceTexture = null;
    }

    private static Color32 EncodeSurface(SurfaceType type)
    {
        switch (type)
        {
            case SurfaceType.Grass: return new Color32(82, 125, 48, 235);
            case SurfaceType.Soil: return new Color32(119, 78, 43, 245);
            case SurfaceType.Sand: return new Color32(190, 163, 111, 245);
            case SurfaceType.Stone: return new Color32(112, 111, 105, 245);
            case SurfaceType.Mud: return new Color32(72, 58, 43, 245);
            case SurfaceType.Path: return new Color32(145, 104, 65, 250);
            default: return new Color32(0, 0, 0, 0);
        }
    }
}
