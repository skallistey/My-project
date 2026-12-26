using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Управляет настраиваемыми двусторонними переходами между участками мира.
/// Физические и визуальные границы участков отключены; переходы задаются списком в Inspector.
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

    [Header("World")]
    [SerializeField] private Collider worldGround;
    [SerializeField] private IsometricPlayerController playerController;
    [SerializeField] private IsometricCameraFollow cameraController;
    [SerializeField] private WorldGrid worldGrid;
    [SerializeField, Min(1f)] private float regionSize = 50f;

    [Header("Passages")]
    [SerializeField] private List<PassageDefinition> passages = new List<PassageDefinition>();

    private Transform generatedRoot;
    private PseudoScenePassageTrigger activePassage;
    private bool activeGridPassage;
    private Vector3 activeGridDestination;
    private Vector2Int promptedPassageCell = new Vector2Int(int.MinValue, int.MinValue);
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

        BuildPassages();
        Physics.SyncTransforms();
        initialized = true;
    }

    private void Update()
    {
        if (!initialized || PauseMenuController.IsPaused || Time.timeScale <= 0f)
            return;

        if (activePassage == null)
            UpdateLinkedCellPassagePrompt();

        if (activePassage != null || activeGridPassage)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard[Key.E].wasPressedThisFrame)
                ConfirmPassage();
        }
    }

    private void UpdateLinkedCellPassagePrompt()
    {
        if (worldGrid == null || playerController == null)
        {
            activeGridPassage = false;
            return;
        }

        Vector2Int currentCell = worldGrid.WorldToCell(playerController.transform.position);

        // A linked-cell prompt is active only while the player is standing on
        // that cell. Movement is never stopped, so the player may walk around
        // on it or leave it without confirming the passage.
        if (activeGridPassage && currentCell != promptedPassageCell)
            activeGridPassage = false;

        // Suppress only the immediate re-trigger on the destination cell
        // after teleporting. Once the player leaves it, that endpoint must be
        // usable again for the reverse trip.
        if (currentCell == suppressedPassageCell)
            return;
        if (suppressedPassageCell != new Vector2Int(int.MinValue, int.MinValue))
            suppressedPassageCell = new Vector2Int(int.MinValue, int.MinValue);

        if (!worldGrid.TryGetLinkedCell(currentCell, out Vector2Int destinationCell))
            return;

        activeGridDestination = worldGrid.CellCenter(destinationCell);
        activeGridDestination.y = playerController.transform.position.y;
        promptedPassageCell = currentCell;
        activeGridPassage = true;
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
            "E — перейти", new GUIStyle(GUI.skin.label)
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

    private void BuildPassages()
    {
        Bounds bounds = worldGround.bounds;
        RegionCount = new Vector2Int(
            Mathf.Max(1, Mathf.CeilToInt(bounds.size.x / regionSize)),
            Mathf.Max(1, Mathf.CeilToInt(bounds.size.z / regionSize)));

        GameObject rootObject = new GameObject("Generated Passage Triggers");
        generatedRoot = rootObject.transform;

        foreach (PassageDefinition definition in passages)
        {
            if (!TryGetPassageGeometry(definition, bounds, out bool vertical, out float boundary,
                out float along, out bool sourceOnPositiveSide, out string validationError))
            {
                Debug.LogWarning($"PseudoSceneTransitionSystem: проход «{definition.displayName}» пропущен: {validationError}", this);
                continue;
            }

            float width = Mathf.Min(Mathf.Max(2f, definition.width), regionSize - 1f);
            CreatePassagePair(vertical, boundary, along, width, bounds.max.y,
                sourceOnPositiveSide, definition.displayName);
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

    private void OnDestroy()
    {
        if (generatedRoot != null)
            Destroy(generatedRoot.gameObject);
    }
}
