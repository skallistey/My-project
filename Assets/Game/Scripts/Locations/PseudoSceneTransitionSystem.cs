using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Управляет границами псевдолокаций и настраиваемыми двусторонними проходами.
/// Все границы закрыты туманными стенами; проходы задаются списком в Inspector.
/// </summary>
[DisallowMultipleComponent]
public sealed class PseudoSceneTransitionSystem : MonoBehaviour
{
    public enum PassageDirection
    {
        East,
        West,
        North,
        South
    }

    [Serializable]
    private sealed class PassageDefinition
    {
        [Tooltip("Координаты исходного участка: X слева направо, Z снизу вверх (нумерация с нуля).")]
        public Vector2Int fromRegion;
        public PassageDirection direction = PassageDirection.East;
        [Range(0.05f, 0.95f)]
        [Tooltip("Положение прохода вдоль стороны участка, от 0 до 1.")]
        public float edgeOffset = 0.5f;
        [Min(2f)]
        public float width = 4f;
        public string displayName = "Проход";
    }

    private sealed class Opening
    {
        public float center;
        public float width;
        public float boundary;
    }

    [Header("World")]
    [SerializeField] private Collider worldGround;
    [SerializeField] private IsometricPlayerController playerController;
    [SerializeField] private IsometricCameraFollow cameraController;
    [SerializeField] private WorldGrid worldGrid;
    [SerializeField, Min(1f)] private float regionSize = 50f;

    [Header("Fog boundaries")]
    [SerializeField, Min(0.2f)] private float wallThickness = 0.8f;
    [SerializeField, Min(5f)] private float wallHeight = 36f;
    [SerializeField, Range(0.5f, 1f)] private float fogOpacity = 0.94f;
    [SerializeField] private Color fogColor = new Color(0.62f, 0.72f, 0.78f, 1f);

    [Header("Passages")]
    [SerializeField] private List<PassageDefinition> passages = new List<PassageDefinition>();

    private Transform generatedRoot;
    private Material fogMaterial;
    private PseudoScenePassageTrigger activePassage;
    private bool activeGridPassage;
    private Vector3 activeGridDestination;
    private Vector2Int suppressedPassageCell = new Vector2Int(int.MinValue, int.MinValue);
    private bool initialized;

    public Vector2Int RegionCount { get; private set; }

    private void Awake()
    {
        if (worldGround == null)
        {
            GameObject groundObject = GameObject.Find("Ground");
            if (groundObject == null)
                groundObject = GameObject.Find("World Ground");
            if (groundObject != null)
                worldGround = groundObject.GetComponent<Collider>();
        }

        if (playerController == null)
            playerController = GetComponent<IsometricPlayerController>();
        if (cameraController == null)
            cameraController = FindAnyObjectByType<IsometricCameraFollow>();
        if (worldGrid == null)
            worldGrid = FindAnyObjectByType<WorldGrid>();

        if (worldGround == null)
        {
            Debug.LogError("PseudoSceneTransitionSystem: не найден коллайдер общей поверхности мира.", this);
            enabled = false;
            return;
        }

        BuildBoundariesAndPassages();
        Physics.SyncTransforms();
        initialized = true;
    }

    private void Update()
    {
        if (!initialized || PauseMenuController.IsPaused || Time.timeScale <= 0f)
            return;

        if (activePassage == null && !activeGridPassage)
            CheckForLinkedCellPassage();

        if (activePassage != null || activeGridPassage)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard[Key.E].wasPressedThisFrame)
                ConfirmPassage();
        }
    }

    private void CheckForLinkedCellPassage()
    {
        if (worldGrid == null || playerController == null)
            return;

        Vector2Int currentCell = worldGrid.WorldToCell(playerController.transform.position);
        if (currentCell == suppressedPassageCell)
            return;

        suppressedPassageCell = new Vector2Int(int.MinValue, int.MinValue);
        if (!worldGrid.TryGetLinkedCell(currentCell, out Vector2Int destinationCell))
            return;

        activeGridDestination = worldGrid.CellCenter(destinationCell);
        activeGridDestination.y = playerController.transform.position.y;
        activeGridPassage = true;
        playerController.CancelMovement();
    }

    private void OnGUI()
    {
        if (!initialized || (activePassage == null && !activeGridPassage) || PauseMenuController.IsPaused)
            return;

        const float width = 380f;
        const float height = 58f;
        Rect panel = new Rect((Screen.width - width) * 0.5f, Screen.height - height - 34f, width, height);
        Color previous = GUI.color;
        GUI.color = new Color(0.035f, 0.05f, 0.065f, 0.9f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(panel.x + 10f, panel.y + 6f, width - 20f, 22f),
            $"ПЕРЕЙТИ: {(activePassage != null ? activePassage.DisplayName : "Связанная клетка")}", new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            });
        GUI.Label(new Rect(panel.x + 10f, panel.y + 29f, width - 20f, 20f),
            "E — подтвердить переход", new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 12,
                normal = { textColor = new Color(0.82f, 0.88f, 0.92f, 1f) }
            });
        GUI.color = previous;
    }

    public void OnPassageEntered(PseudoScenePassageTrigger passage)
    {
        if (passage == null || playerController == null)
            return;

        activePassage = passage;
        playerController.CancelMovement();
    }

    public void OnPassageExited(PseudoScenePassageTrigger passage)
    {
        if (activePassage == passage)
            activePassage = null;
    }

    private void ConfirmPassage()
    {
        if (playerController == null)
            return;

        if (activeGridPassage)
        {
            Vector2Int destinationCell = worldGrid != null ? worldGrid.WorldToCell(activeGridDestination) : default;
            activeGridPassage = false;
            suppressedPassageCell = destinationCell;
            playerController.TeleportTo(activeGridDestination, playerController.transform.rotation);
        }
        else
        {
            PseudoScenePassageTrigger passage = activePassage;
            activePassage = null;
            if (passage == null) return;
            playerController.TeleportTo(passage.DestinationPosition, passage.DestinationRotation);
        }

        Physics.SyncTransforms();
        if (cameraController != null)
            cameraController.RefreshAfterPassage();
    }

    private void BuildBoundariesAndPassages()
    {
        Bounds bounds = worldGround.bounds;
        RegionCount = new Vector2Int(
            Mathf.Max(1, Mathf.CeilToInt(bounds.size.x / regionSize)),
            Mathf.Max(1, Mathf.CeilToInt(bounds.size.z / regionSize)));

        GameObject rootObject = new GameObject("Generated Pseudo-Scene Boundaries");
        generatedRoot = rootObject.transform;

        CreateFogMaterial();
        List<Opening> verticalOpenings = new List<Opening>();
        List<Opening> horizontalOpenings = new List<Opening>();

        foreach (PassageDefinition definition in passages)
        {
            if (!TryGetPassageGeometry(definition, bounds, out bool vertical, out float boundary,
                out float along, out bool sourceOnPositiveSide, out string validationError))
            {
                Debug.LogWarning($"PseudoSceneTransitionSystem: проход «{definition.displayName}» пропущен: {validationError}", this);
                continue;
            }

            Opening opening = new Opening
            {
                center = along,
                width = Mathf.Min(Mathf.Max(2f, definition.width), regionSize - 1f),
                boundary = boundary
            };

            (vertical ? verticalOpenings : horizontalOpenings).Add(opening);
            CreatePassagePair(vertical, boundary, along, opening.width, bounds.max.y,
                sourceOnPositiveSide, definition.displayName);
        }

        // Vertical walls: both outer X edges and every internal X boundary.
        for (int boundaryIndex = 0; boundaryIndex <= RegionCount.x; boundaryIndex++)
        {
            float boundaryX = Mathf.Min(bounds.min.x + boundaryIndex * regionSize, bounds.max.x);
            for (int row = 0; row < RegionCount.y; row++)
            {
                float start = bounds.min.z + row * regionSize;
                float end = Mathf.Min(start + regionSize, bounds.max.z);
                List<Opening> matching = boundaryIndex == 0 || boundaryIndex == RegionCount.x
                    ? new List<Opening>()
                    : GetOpenings(verticalOpenings, boundaryX, start, end);
                CreateWallSegments(true, boundaryX, start, end, bounds.max.y, matching);
            }
        }

        // Horizontal walls: both outer Z edges and every internal Z boundary.
        for (int boundaryIndex = 0; boundaryIndex <= RegionCount.y; boundaryIndex++)
        {
            float boundaryZ = Mathf.Min(bounds.min.z + boundaryIndex * regionSize, bounds.max.z);
            for (int column = 0; column < RegionCount.x; column++)
            {
                float start = bounds.min.x + column * regionSize;
                float end = Mathf.Min(start + regionSize, bounds.max.x);
                List<Opening> matching = boundaryIndex == 0 || boundaryIndex == RegionCount.y
                    ? new List<Opening>()
                    : GetOpenings(horizontalOpenings, boundaryZ, start, end);
                CreateWallSegments(false, boundaryZ, start, end, bounds.max.y, matching);
            }
        }
    }

    private bool TryGetPassageGeometry(PassageDefinition definition, Bounds bounds,
        out bool vertical, out float boundary, out float along, out bool sourceOnPositiveSide,
        out string error)
    {
        vertical = true;
        boundary = 0f;
        along = 0f;
        sourceOnPositiveSide = false;
        error = null;

        if (definition == null || definition.fromRegion.x < 0 || definition.fromRegion.y < 0 ||
            definition.fromRegion.x >= RegionCount.x || definition.fromRegion.y >= RegionCount.y)
        {
            error = "исходный участок находится за пределами карты";
            return false;
        }

        float offset = Mathf.Clamp(definition.edgeOffset, 0.05f, 0.95f);
        switch (definition.direction)
        {
            case PassageDirection.East:
                if (definition.fromRegion.x + 1 >= RegionCount.x) { error = "нет соседнего участка на востоке"; return false; }
                vertical = true;
                boundary = bounds.min.x + (definition.fromRegion.x + 1) * regionSize;
                along = bounds.min.z + definition.fromRegion.y * regionSize
                    + offset * Mathf.Min(regionSize, bounds.max.z - (bounds.min.z + definition.fromRegion.y * regionSize));
                sourceOnPositiveSide = false;
                return true;

            case PassageDirection.West:
                if (definition.fromRegion.x - 1 < 0) { error = "нет соседнего участка на западе"; return false; }
                vertical = true;
                boundary = bounds.min.x + definition.fromRegion.x * regionSize;
                along = bounds.min.z + definition.fromRegion.y * regionSize
                    + offset * Mathf.Min(regionSize, bounds.max.z - (bounds.min.z + definition.fromRegion.y * regionSize));
                sourceOnPositiveSide = true;
                return true;

            case PassageDirection.North:
                if (definition.fromRegion.y + 1 >= RegionCount.y) { error = "нет соседнего участка на севере"; return false; }
                vertical = false;
                boundary = bounds.min.z + (definition.fromRegion.y + 1) * regionSize;
                along = bounds.min.x + definition.fromRegion.x * regionSize
                    + offset * Mathf.Min(regionSize, bounds.max.x - (bounds.min.x + definition.fromRegion.x * regionSize));
                sourceOnPositiveSide = false;
                return true;

            case PassageDirection.South:
                if (definition.fromRegion.y - 1 < 0) { error = "нет соседнего участка на юге"; return false; }
                vertical = false;
                boundary = bounds.min.z + definition.fromRegion.y * regionSize;
                along = bounds.min.x + definition.fromRegion.x * regionSize
                    + offset * Mathf.Min(regionSize, bounds.max.x - (bounds.min.x + definition.fromRegion.x * regionSize));
                sourceOnPositiveSide = true;
                return true;
        }

        error = "неизвестное направление";
        return false;
    }

    private static List<Opening> GetOpenings(List<Opening> all, float boundary, float start, float end)
    {
        List<Opening> result = new List<Opening>();
        for (int i = 0; i < all.Count; i++)
        {
            Opening opening = all[i];
            if (Mathf.Abs(opening.boundary - boundary) > 0.01f ||
                opening.center + opening.width * 0.5f <= start ||
                opening.center - opening.width * 0.5f >= end)
                continue;

            result.Add(opening);
        }
        result.Sort((a, b) => a.center.CompareTo(b.center));
        return result;
    }

    private void CreateWallSegments(bool vertical, float boundary, float start, float end,
        float groundY, List<Opening> openings)
    {
        float cursor = start;
        for (int i = 0; i < openings.Count; i++)
        {
            Opening opening = openings[i];
            float openingStart = Mathf.Clamp(opening.center - opening.width * 0.5f, start, end);
            float openingEnd = Mathf.Clamp(opening.center + opening.width * 0.5f, start, end);
            if (openingStart > cursor + 0.05f)
                CreateWall(vertical, boundary, cursor, openingStart, groundY);
            cursor = Mathf.Max(cursor, openingEnd);
        }

        if (cursor < end - 0.05f)
            CreateWall(vertical, boundary, cursor, end, groundY);
    }

    private void CreateWall(bool vertical, float boundary, float start, float end, float groundY)
    {
        float length = end - start;
        if (length <= 0.05f)
            return;

        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = vertical ? "Fog Boundary X" : "Fog Boundary Z";
        wall.transform.SetParent(generatedRoot, true);
        wall.transform.position = vertical
            ? new Vector3(boundary, groundY + wallHeight * 0.5f, (start + end) * 0.5f)
            : new Vector3((start + end) * 0.5f, groundY + wallHeight * 0.5f, boundary);
        wall.transform.localScale = vertical
            ? new Vector3(wallThickness, wallHeight, length)
            : new Vector3(length, wallHeight, wallThickness);

        BoxCollider collider = wall.GetComponent<BoxCollider>();
        if (collider != null)
            collider.isTrigger = false;

        MeshRenderer renderer = wall.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = fogMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

    }

    private void CreatePassagePair(bool vertical, float boundary, float along, float width,
        float groundY, bool sourceOnPositiveSide, string displayName)
    {
        CreatePassageTrigger(vertical, boundary, along, width, groundY,
            sourceOnPositiveSide, displayName);
        CreatePassageTrigger(vertical, boundary, along, width, groundY,
            !sourceOnPositiveSide, displayName);
    }

    private void CreatePassageTrigger(bool vertical, float boundary, float along, float width,
        float groundY, bool sourceOnPositiveSide, string displayName)
    {
        const float triggerDepth = 1.8f;
        const float sideOffset = 0.85f;
        const float destinationOffset = 1.65f;
        float sign = sourceOnPositiveSide ? 1f : -1f;

        Vector3 position = vertical
            ? new Vector3(boundary + sign * sideOffset, groundY + 1.5f, along)
            : new Vector3(along, groundY + 1.5f, boundary + sign * sideOffset);
        Vector3 destination = vertical
            ? new Vector3(boundary - sign * destinationOffset, groundY + 1f, along)
            : new Vector3(along, groundY + 1f, boundary - sign * destinationOffset);

        GameObject triggerObject = new GameObject($"Passage Trigger - {displayName}");
        triggerObject.transform.SetParent(generatedRoot, true);
        triggerObject.transform.position = position;

        BoxCollider triggerCollider = triggerObject.AddComponent<BoxCollider>();
        triggerCollider.isTrigger = true;
        triggerCollider.size = vertical
            ? new Vector3(triggerDepth, 3f, width * 0.82f)
            : new Vector3(width * 0.82f, 3f, triggerDepth);

        PseudoScenePassageTrigger trigger = triggerObject.AddComponent<PseudoScenePassageTrigger>();
        trigger.Initialize(this, destination, Quaternion.identity, displayName);
    }

    private void CreateFogMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        fogMaterial = new Material(shader);
        Color materialColor = fogColor;
        materialColor.a = fogOpacity;

        if (fogMaterial.HasProperty("_Surface"))
            fogMaterial.SetFloat("_Surface", 1f);
        if (fogMaterial.HasProperty("_Blend"))
            fogMaterial.SetFloat("_Blend", 0f);
        if (fogMaterial.HasProperty("_BaseColor"))
            fogMaterial.SetColor("_BaseColor", materialColor);
        else if (fogMaterial.HasProperty("_Color"))
            fogMaterial.SetColor("_Color", materialColor);
        if (fogMaterial.HasProperty("_ZWrite"))
            fogMaterial.SetFloat("_ZWrite", 0f);
        if (fogMaterial.HasProperty("_SrcBlend"))
            fogMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (fogMaterial.HasProperty("_DstBlend"))
            fogMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);

        fogMaterial.SetOverrideTag("RenderType", "Transparent");
        fogMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        fogMaterial.renderQueue = 3000;
    }

    private void OnDestroy()
    {
        if (fogMaterial != null)
            Destroy(fogMaterial);

        if (generatedRoot != null)
            Destroy(generatedRoot.gameObject);
    }
}
