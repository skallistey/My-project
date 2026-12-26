using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Мини-карта текущей псевдосцены и общая карта мира по клавише M.
/// Отрисовка через IMGUI не требует отдельной Canvas-сцены или префабов UI.
/// </summary>
public sealed class WorldMapOverlay : MonoBehaviour
{
    [SerializeField] private Key toggleMapKey = Key.M;
    [SerializeField] private Vector2 minimapSize = new Vector2(190f, 190f);
    [SerializeField] private float mapMargin = 18f;

    private Transform player;
    private Collider worldGround;
    private IsometricCameraFollow cameraController;
    private float regionSize = 50f;
    private bool fullMapVisible;

    private static readonly Color PanelColor = new Color(0.035f, 0.045f, 0.06f, 0.88f);
    private static readonly Color CellColor = new Color(0.12f, 0.17f, 0.21f, 0.9f);
    private static readonly Color CurrentCellColor = new Color(0.2f, 0.48f, 0.32f, 0.95f);
    private static readonly Color GridColor = new Color(0.75f, 0.85f, 0.9f, 0.95f);
    private static readonly Color PlayerColor = new Color(1f, 0.82f, 0.18f, 1f);

    public void Initialize(Transform playerTransform, Collider ground, IsometricCameraFollow controller, float pseudoSceneSize)
    {
        player = playerTransform;
        worldGround = ground;
        cameraController = controller;
        regionSize = Mathf.Max(1f, pseudoSceneSize);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard[toggleMapKey].wasPressedThisFrame)
            fullMapVisible = !fullMapVisible;
    }

    private void OnGUI()
    {
        if (player == null || worldGround == null || cameraController == null)
            return;

        if (fullMapVisible)
            DrawFullMap();
        else
            DrawMinimap();
    }

    private void DrawMinimap()
    {
        Vector2Int region = cameraController.CurrentRegion;
        int columns = cameraController.RegionColumns;
        int rows = cameraController.RegionRows;
        float width = minimapSize.x;
        float height = minimapSize.y;
        Rect panel = new Rect(Screen.width - width - mapMargin, mapMargin, width, height + 42f);

        DrawRect(panel, PanelColor);
        GUI.Label(new Rect(panel.x + 10f, panel.y + 7f, width - 20f, 20f),
            $"УЧАСТОК  X {region.x + 1}/{columns}   Z {region.y + 1}/{rows}", GetLabelStyle(12, TextAnchor.MiddleCenter));

        Rect map = new Rect(panel.x + 12f, panel.y + 34f, width - 24f, height);
        DrawRect(map, CellColor);
        DrawBorder(map, GridColor, 2f);
        DrawPlayerMarker(map, region);
        GUI.Label(new Rect(panel.x + 8f, panel.y + height + 34f, width - 16f, 18f),
            "M — большая карта", GetLabelStyle(10, TextAnchor.MiddleCenter));
    }

    private void DrawFullMap()
    {
        DrawRect(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.78f));

        Bounds bounds = worldGround.bounds;
        int columns = Mathf.Max(1, Mathf.CeilToInt(bounds.size.x / regionSize));
        int rows = Mathf.Max(1, Mathf.CeilToInt(bounds.size.z / regionSize));
        float availableWidth = Mathf.Min(Screen.width - 100f, 1000f);
        float availableHeight = Mathf.Min(Screen.height - 150f, 650f);
        float aspect = bounds.size.x / Mathf.Max(0.01f, bounds.size.z);
        float mapWidth = Mathf.Min(availableWidth, availableHeight * aspect);
        float mapHeight = mapWidth / aspect;
        if (mapHeight > availableHeight)
        {
            mapHeight = availableHeight;
            mapWidth = mapHeight * aspect;
        }

        Rect map = new Rect((Screen.width - mapWidth) * 0.5f, (Screen.height - mapHeight) * 0.5f + 20f, mapWidth, mapHeight);
        GUI.Label(new Rect(0f, 24f, Screen.width, 34f), "КАРТА МИРА  —  M: закрыть",
            GetLabelStyle(22, TextAnchor.MiddleCenter));

        Vector2Int current = cameraController.CurrentRegion;
        for (int z = 0; z < rows; z++)
        {
            for (int x = 0; x < columns; x++)
            {
                float cellWidth = map.width / columns;
                float cellHeight = map.height / rows;
                Rect cell = new Rect(map.x + x * cellWidth, map.y + (rows - 1 - z) * cellHeight, cellWidth, cellHeight);
                DrawRect(cell, current.x == x && current.y == z ? CurrentCellColor : CellColor);
                DrawBorder(cell, GridColor, 2f);
                GUI.Label(cell, $"X{x + 1} / Z{z + 1}", GetLabelStyle(13, TextAnchor.MiddleCenter));
            }
        }

        Vector2Int playerRegion = GetPlayerRegion();
        Vector2 playerPoint = WorldToMap(player.position, bounds, map);
        DrawCircle(playerPoint, Mathf.Clamp(map.width / columns * 0.12f, 5f, 11f), PlayerColor);
        GUI.Label(new Rect(map.x, map.yMax + 12f, map.width, 26f),
            $"Персонаж: участок X {playerRegion.x + 1}/{columns}, Z {playerRegion.y + 1}/{rows}",
            GetLabelStyle(14, TextAnchor.MiddleCenter));
    }

    private Vector2Int GetPlayerRegion()
    {
        Bounds bounds = worldGround.bounds;
        int columns = Mathf.Max(1, Mathf.CeilToInt(bounds.size.x / regionSize));
        int rows = Mathf.Max(1, Mathf.CeilToInt(bounds.size.z / regionSize));
        return new Vector2Int(
            Mathf.Clamp(Mathf.FloorToInt((player.position.x - bounds.min.x) / regionSize), 0, columns - 1),
            Mathf.Clamp(Mathf.FloorToInt((player.position.z - bounds.min.z) / regionSize), 0, rows - 1));
    }

    private static Vector2 WorldToMap(Vector3 position, Bounds bounds, Rect map)
    {
        float x = Mathf.InverseLerp(bounds.min.x, bounds.max.x, position.x);
        float z = Mathf.InverseLerp(bounds.min.z, bounds.max.z, position.z);
        return new Vector2(map.x + x * map.width, map.yMax - z * map.height);
    }

    private void DrawPlayerMarker(Rect map, Vector2Int region)
    {
        float x = Mathf.InverseLerp(worldGround.bounds.min.x + region.x * regionSize,
            Mathf.Min(worldGround.bounds.min.x + (region.x + 1) * regionSize, worldGround.bounds.max.x), player.position.x);
        float z = Mathf.InverseLerp(worldGround.bounds.min.z + region.y * regionSize,
            Mathf.Min(worldGround.bounds.min.z + (region.y + 1) * regionSize, worldGround.bounds.max.z), player.position.z);
        DrawCircle(new Vector2(map.x + x * map.width, map.yMax - z * map.height), 5f, PlayerColor);
    }

    private static GUIStyle GetLabelStyle(int fontSize, TextAnchor alignment)
    {
        return new GUIStyle(GUI.skin.label)
        {
            fontSize = fontSize,
            alignment = alignment,
            normal = { textColor = Color.white },
            fontStyle = FontStyle.Bold
        };
    }

    private static void DrawRect(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private static void DrawBorder(Rect rect, Color color, float thickness)
    {
        DrawRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
        DrawRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
        DrawRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
        DrawRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
    }

    private static void DrawCircle(Vector2 center, float radius, Color color)
    {
        DrawRect(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f), color);
        DrawRect(new Rect(center.x - radius * 0.55f, center.y - radius * 0.55f, radius * 1.1f, radius * 1.1f), color);
    }
}
