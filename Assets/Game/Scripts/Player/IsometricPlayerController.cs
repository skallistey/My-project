using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

/// <summary>
/// Управление персонажем по принципу point-and-click:
/// щелчок по земле задаёт цель, A* строит путь вокруг препятствий,
/// а LineRenderer показывает маршрут на поверхности.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public sealed class IsometricPlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera gameCamera;
    [SerializeField] private Collider groundCollider;

    [Header("Movement")]
    [SerializeField, Min(0.1f)] private float moveSpeed = 4f;
    [SerializeField, Min(0f)] private float rotationSpeed = 720f;
    [SerializeField] private float gravity = -20f;

    [Header("Pathfinding")]
    private float gridCellSize = 0.5f; // Runtime value is synchronized with WorldGrid.CellSize.
    private const int MaxNavigationCells = 120000;
    [SerializeField, Min(0.05f)] private float obstacleCheckRadius = 0.55f;
    [SerializeField] private LayerMask obstacleLayers = ~0;

    [Header("Route Visual")]
    [SerializeField] private Color routeColor = new Color(0.25f, 0.95f, 0.55f, 1f);
    [SerializeField, Min(0.01f)] private float routeWidth = 0.09f;
    [SerializeField] private float routeHeightOffset = 0.07f;

    private CharacterController characterController;
    private readonly List<Vector3> waypoints = new List<Vector3>();
    private LineRenderer routeLine;
    private Material routeMaterial;
    private float verticalVelocity;
    private int waypointIndex;
    private float groundY;
    private Vector3 gridOrigin;
    private int gridWidth;
    private int gridDepth;
    private PathNode[,] grid;
    private WorldGrid worldGrid;
    private readonly Collider[] overlapBuffer = new Collider[24];
    private bool gridReady;
    private int searchVersion;

    private sealed class PathNode
    {
        public Vector3 position;
        public bool walkable;
        public bool closed;
        public float gCost;
        public float hCost;
        public PathNode parent;
        public int searchId;
        public int heapIndex = -1;
        public float FCost => gCost + hCost;
    }


    private sealed class PathNodeHeap
    {
        private readonly List<PathNode> items;

        public PathNodeHeap(int capacity)
        {
            items = new List<PathNode>(capacity);
        }

        public int Count => items.Count;

        public void Add(PathNode node)
        {
            node.heapIndex = items.Count;
            items.Add(node);
            SortUp(node);
        }

        public PathNode RemoveFirst()
        {
            PathNode first = items[0];
            int lastIndex = items.Count - 1;
            PathNode last = items[lastIndex];
            items.RemoveAt(lastIndex);
            first.heapIndex = -1;

            if (items.Count > 0)
            {
                items[0] = last;
                last.heapIndex = 0;
                SortDown(last);
            }

            return first;
        }

        public void Update(PathNode node)
        {
            SortUp(node);
        }

        private void SortUp(PathNode node)
        {
            while (node.heapIndex > 0)
            {
                int parentIndex = (node.heapIndex - 1) / 2;
                PathNode parent = items[parentIndex];
                if (Compare(parent, node) <= 0)
                    break;

                Swap(node, parent);
            }
        }

        private void SortDown(PathNode node)
        {
            while (true)
            {
                int left = node.heapIndex * 2 + 1;
                int right = left + 1;
                int smallest = node.heapIndex;

                if (left < items.Count && Compare(items[left], items[smallest]) < 0)
                    smallest = left;
                if (right < items.Count && Compare(items[right], items[smallest]) < 0)
                    smallest = right;
                if (smallest == node.heapIndex)
                    break;

                Swap(node, items[smallest]);
            }
        }

        private void Swap(PathNode a, PathNode b)
        {
            items[a.heapIndex] = b;
            items[b.heapIndex] = a;
            int index = a.heapIndex;
            a.heapIndex = b.heapIndex;
            b.heapIndex = index;
        }

        private static int Compare(PathNode a, PathNode b)
        {
            int cost = a.FCost.CompareTo(b.FCost);
            return cost != 0 ? cost : a.hCost.CompareTo(b.hCost);
        }
    }

    private void PrepareNodeForSearch(PathNode node)
    {
        if (node.searchId == searchVersion)
            return;

        node.searchId = searchVersion;
        node.closed = false;
        node.parent = null;
        node.gCost = float.PositiveInfinity;
        node.hCost = 0f;
        node.heapIndex = -1;
    }

    // Four-way movement only: no diagonal neighbours are ever considered.
    private static readonly Vector2Int[] Neighbours =
    {
        Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down
    };

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();

        if (gameCamera == null)
            gameCamera = Camera.main;

        // Older saved scenes may not contain the newer serialized references.
        // Resolve them by scene object so the controller still works after upgrades.
        if (groundCollider == null)
        {
            GameObject groundObject = GameObject.Find("Ground");
            if (groundObject != null)
                groundCollider = groundObject.GetComponent<Collider>();
        }

        if (groundCollider != null)
        {
            groundY = groundCollider.bounds.max.y;
            worldGrid = groundCollider.GetComponent<WorldGrid>();
            if (worldGrid == null)
                worldGrid = groundCollider.GetComponentInParent<WorldGrid>();

        }
        else
            Debug.LogError("IsometricPlayerController: Ground collider was not found. Add a collider to the object named 'Ground'.", this);

        if (gameCamera == null)
            Debug.LogError("IsometricPlayerController: Main Camera was not found. Tag the gameplay camera as MainCamera.", this);

        CreateRouteLine();
    }

    private void Start()
    {
        StartCoroutine(PrepareNavigationGrid());
    }

    private IEnumerator PrepareNavigationGrid()
    {
        if (groundCollider != null)
            yield return BuildGrid();

        gridReady = grid != null;
        SceneLoader.ReportWorldPreparation(1f);
        SceneLoader.NotifyWorldReady();
    }

    public void CancelMovement()
    {
        waypoints.Clear();
        waypointIndex = 0;
        if (routeLine != null)
            routeLine.positionCount = 0;
    }

    public void TeleportTo(Vector3 position, Quaternion rotation)
    {
        CancelMovement();

        bool controllerWasEnabled = characterController != null && characterController.enabled;
        if (controllerWasEnabled)
            characterController.enabled = false;

        transform.SetPositionAndRotation(position, rotation);

        if (controllerWasEnabled)
            characterController.enabled = true;

        verticalVelocity = -2f;
    }

    private void Update()
    {
        // Time.timeScale does not stop Update or input polling. Explicitly freeze
        // all player-side input, movement and route rendering while the pause UI is open.
        if (!gridReady || PauseMenuController.IsPaused || Time.timeScale <= 0f)
            return;

        HandleMouseClick();

        MoveAlongPath();
        UpdateRouteLine();
    }

    private void HandleMouseClick()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame ||
            gameCamera == null || groundCollider == null)
            return;

        // Do not interpret clicks on any UI element as world movement commands.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        Ray ray = gameCamera.ScreenPointToRay(mouse.position.ReadValue());
        if (!groundCollider.Raycast(ray, out RaycastHit hit, 500f))
            return;

        if (TryBuildPath(hit.point))
        {
            waypointIndex = 0;
            UpdateRouteLine();
        }
    }

    private bool TryBuildPath(Vector3 destination)
    {
        if (!gridReady)
            return false;

        if (gridWidth == 0 || gridDepth == 0)
            return false;

        Vector2Int start = WorldToGrid(transform.position);
        Vector2Int goal = WorldToGrid(destination);

        if (!IsInsideGrid(start) || !IsInsideGrid(goal))
            return false;

        if (!grid[start.x, start.y].walkable)
        {
            if (!FindNearestWalkable(start, out start))
                return false;
        }

        if (!grid[goal.x, goal.y].walkable)
        {
            if (!FindNearestWalkable(goal, out goal))
                return false;
        }

        List<PathNode> foundPath = FindPath(start, goal);
        if (foundPath == null || foundPath.Count == 0)
            return false;

        waypoints.Clear();

        // First align with the start cell along X, then along Z. This prevents
        // an off-centre starting position from introducing a diagonal segment.
        Vector3 firstCell = foundPath[0].position;
        waypoints.Add(new Vector3(firstCell.x, transform.position.y, transform.position.z));
        for (int i = 0; i < foundPath.Count; i++)
        {
            Vector3 point = foundPath[i].position;
            point.y = transform.position.y;
            waypoints.Add(point);
        }

        return waypoints.Count > 0;
    }

    private IEnumerator BuildGrid()
    {
        Bounds bounds = groundCollider.bounds;
        if (worldGrid == null)
        {
            worldGrid = groundCollider.GetComponent<WorldGrid>();
            if (worldGrid == null)
                worldGrid = groundCollider.GetComponentInParent<WorldGrid>();
        }

        // Navigation nodes must use exactly the same cell dimensions as
        // the visible/editable WorldGrid. The scene previously serialized 2 m
        // navigation cells while the displayed grid used 1 m cells.
        gridCellSize = worldGrid != null ? worldGrid.CellSize : 0.5f;

        groundY = bounds.max.y;
        gridWidth = Mathf.Max(1, Mathf.FloorToInt(bounds.size.x / gridCellSize));
        gridDepth = Mathf.Max(1, Mathf.FloorToInt(bounds.size.z / gridCellSize));
        gridOrigin = new Vector3(
            bounds.min.x + gridCellSize * 0.5f,
            groundY,
            bounds.min.z + gridCellSize * 0.5f);

        long totalCellCount = (long)gridWidth * gridDepth;
        if (totalCellCount > MaxNavigationCells)
        {
            Debug.LogError($"Navigation grid for this location is too large ({totalCellCount:N0} cells). Split the ground into smaller locations or increase the navigation cell size. Maximum: {MaxNavigationCells:N0}.", this);
            grid = null;
            gridWidth = 0;
            gridDepth = 0;
            SceneLoader.ReportWorldPreparation(1f);
            yield break;
        }

        grid = new PathNode[gridWidth, gridDepth];
        int totalCells = (int)totalCellCount;
        int processedCells = 0;
        const int cellsPerFrame = 192;

        for (int x = 0; x < gridWidth; x++)
        {
            for (int z = 0; z < gridDepth; z++)
            {
                Vector3 position = worldGrid != null
                    ? worldGrid.CellCenter(new Vector2Int(x, z))
                    : gridOrigin + new Vector3(x * gridCellSize, 0f, z * gridCellSize);
                position.y = groundY + 0.5f;
                grid[x, z] = new PathNode
                {
                    position = position,
                    walkable = IsPositionWalkable(position, new Vector2Int(x, z)),
                    gCost = float.PositiveInfinity
                };

                processedCells++;
                if (processedCells % cellsPerFrame == 0)
                {
                    SceneLoader.ReportWorldPreparation((float)processedCells / totalCells);
                    yield return null;
                }
            }
        }

        SceneLoader.ReportWorldPreparation(1f);
    }

    private bool IsPositionWalkable(Vector3 position, Vector2Int cell)
    {
        if (worldGrid != null && worldGrid.TryGetTraversalOverride(worldGrid.WorldToCell(position), out bool overridden))
            return overridden;

        int count = Physics.OverlapSphereNonAlloc(
            position,
            obstacleCheckRadius,
            overlapBuffer,
            obstacleLayers,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Collider hit = overlapBuffer[i];
            if (hit == null || hit == groundCollider ||
                hit.transform == transform || hit.transform.IsChildOf(transform))
                continue;

            return false;
        }

        return true;
    }

    private List<PathNode> FindPath(Vector2Int start, Vector2Int goal)
    {
        searchVersion++;
        if (searchVersion <= 0)
        {
            searchVersion = 1;
            for (int x = 0; x < gridWidth; x++)
            for (int z = 0; z < gridDepth; z++)
                grid[x, z].searchId = 0;
        }

        PathNode startNode = grid[start.x, start.y];
        PathNode goalNode = grid[goal.x, goal.y];
        PrepareNodeForSearch(startNode);
        PrepareNodeForSearch(goalNode);
        startNode.gCost = 0f;
        startNode.hCost = Heuristic(start, goal);

        PathNodeHeap open = new PathNodeHeap(Mathf.Min(gridWidth * gridDepth, 256));
        open.Add(startNode);

        while (open.Count > 0)
        {
            PathNode current = open.RemoveFirst();

            if (current == goalNode)
                return ReconstructPath(goalNode);

            current.closed = true;
            Vector2Int currentGrid = WorldToGrid(current.position);

            foreach (Vector2Int direction in Neighbours)
            {
                Vector2Int nextGrid = currentGrid + direction;
                if (!IsInsideGrid(nextGrid))
                    continue;

                PathNode next = grid[nextGrid.x, nextGrid.y];
                if (!next.walkable)
                    continue;

                PrepareNodeForSearch(next);
                if (next.closed)
                    continue;

                const float newCostStep = 1f;
                float newCost = current.gCost + newCostStep;
                if (newCost >= next.gCost)
                    continue;

                next.parent = current;
                next.gCost = newCost;
                next.hCost = Heuristic(nextGrid, goal);

                if (next.heapIndex < 0)
                    open.Add(next);
                else
                    open.Update(next);
            }
        }

        return null;
    }

    private List<PathNode> ReconstructPath(PathNode endNode)
    {
        List<PathNode> result = new List<PathNode>();
        PathNode current = endNode;

        while (current != null)
        {
            result.Add(current);
            current = current.parent;
        }

        result.Reverse();
        return result;
    }

    private bool FindNearestWalkable(Vector2Int origin, out Vector2Int result)
    {
        // Search Manhattan rings so even fallback cell selection follows the
        // same four-direction rules as the actual path.
        for (int radius = 1; radius < gridWidth + gridDepth; radius++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                int z = radius - Mathf.Abs(x);
                Vector2Int candidate = origin + new Vector2Int(x, z);
                if (IsInsideGrid(candidate) && grid[candidate.x, candidate.y].walkable)
                {
                    result = candidate;
                    return true;
                }

                if (z == 0)
                    continue;

                candidate = origin + new Vector2Int(x, -z);
                if (IsInsideGrid(candidate) && grid[candidate.x, candidate.y].walkable)
                {
                    result = candidate;
                    return true;
                }
            }
        }

        result = default;
        return false;
    }

    private void MoveAlongPath()
    {
        Vector3 horizontalDelta = Vector3.zero;
        Vector3 direction = Vector3.zero;
        const float waypointTolerance = 0.01f;

        if (waypointIndex < waypoints.Count)
        {
            Vector3 target = waypoints[waypointIndex];
            Vector3 position = transform.position;

            // CharacterController can leave a tiny residual distance that is
            // smaller than MinMoveDistance. Snap only that sub-centimetre-scale
            // remainder so the route cannot stall between two cell centres.
            if (Mathf.Abs(target.x - position.x) <= waypointTolerance)
            {
                position.x = target.x;
                transform.position = position;
            }
            if (Mathf.Abs(target.z - position.z) <= waypointTolerance)
            {
                position.z = target.z;
                transform.position = position;
            }

            float deltaX = target.x - transform.position.x;
            float deltaZ = target.z - transform.position.z;
            float remainingDistance = 0f;

            // Every segment is strictly cardinal. Finish the X coordinate
            // first, then Z; never combine both axes into one movement step.
            if (Mathf.Abs(deltaX) > waypointTolerance)
            {
                direction = Vector3.right * Mathf.Sign(deltaX);
                remainingDistance = Mathf.Abs(deltaX);
            }
            else if (Mathf.Abs(deltaZ) > waypointTolerance)
            {
                direction = Vector3.forward * Mathf.Sign(deltaZ);
                remainingDistance = Mathf.Abs(deltaZ);
            }
            else
            {
                waypointIndex++;
            }

            if (direction.sqrMagnitude > 0f)
            {
                float stepDistance = Mathf.Min(moveSpeed * Time.deltaTime, remainingDistance);
                horizontalDelta = direction * stepDistance;

                Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    targetRotation,
                    rotationSpeed * Time.deltaTime);
            }
        }

        if (characterController.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        verticalVelocity += gravity * Time.deltaTime;
        Vector3 movement = horizontalDelta;
        movement.y = verticalVelocity * Time.deltaTime;
        characterController.Move(movement);

        // Re-check after collision resolution. A tiny remaining offset is
        // corrected before advancing, while larger blocked offsets are kept.
        if (waypointIndex < waypoints.Count)
        {
            Vector3 target = waypoints[waypointIndex];
            Vector3 position = transform.position;
            bool reachedX = Mathf.Abs(target.x - position.x) <= waypointTolerance;
            bool reachedZ = Mathf.Abs(target.z - position.z) <= waypointTolerance;

            if (reachedX)
                position.x = target.x;
            if (reachedZ)
                position.z = target.z;
            if (reachedX || reachedZ)
                transform.position = position;

            if (reachedX && reachedZ)
                waypointIndex++;
        }

        if (waypointIndex >= waypoints.Count && waypoints.Count > 0)
        {
            waypoints.Clear();
            waypointIndex = 0;
        }
    }

    private void CreateRouteLine()
    {
        GameObject routeObject = new GameObject("Movement Route");
        routeLine = routeObject.AddComponent<LineRenderer>();
        routeLine.useWorldSpace = true;
        routeLine.alignment = LineAlignment.View;
        routeLine.textureMode = LineTextureMode.Stretch;
        routeLine.widthMultiplier = routeWidth;
        routeLine.numCapVertices = 4;
        routeLine.numCornerVertices = 2;
        routeLine.positionCount = 0;

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        routeMaterial = new Material(shader);
        if (routeMaterial.HasProperty("_BaseColor"))
            routeMaterial.SetColor("_BaseColor", routeColor);
        else if (routeMaterial.HasProperty("_Color"))
            routeMaterial.SetColor("_Color", routeColor);

        routeLine.material = routeMaterial;
        routeLine.startColor = routeColor;
        routeLine.endColor = routeColor;
    }

    private void UpdateRouteLine()
    {
        if (routeLine == null)
            return;

        routeLine.widthMultiplier = routeWidth;
        routeLine.startColor = routeColor;
        routeLine.endColor = routeColor;

        if (waypoints.Count == 0 || waypointIndex >= waypoints.Count)
        {
            routeLine.positionCount = 0;
            return;
        }

        int remaining = waypoints.Count - waypointIndex;
        routeLine.positionCount = remaining + 1;
        routeLine.SetPosition(0, new Vector3(transform.position.x, groundY + routeHeightOffset, transform.position.z));

        for (int i = 0; i < remaining; i++)
        {
            Vector3 point = waypoints[waypointIndex + i];
            point.y = groundY + routeHeightOffset;
            routeLine.SetPosition(i + 1, point);
        }
    }

    private Vector2Int WorldToGrid(Vector3 worldPosition)
    {
        // Share the exact world-to-cell conversion with the visible grid.
        if (worldGrid != null)
            return worldGrid.WorldToCell(worldPosition);

        Vector3 gridMinimum = gridOrigin - new Vector3(gridCellSize * 0.5f, 0f, gridCellSize * 0.5f);
        return new Vector2Int(
            Mathf.FloorToInt((worldPosition.x - gridMinimum.x) / gridCellSize),
            Mathf.FloorToInt((worldPosition.z - gridMinimum.z) / gridCellSize));
    }

    private bool IsInsideGrid(Vector2Int point)
    {
        return point.x >= 0 && point.y >= 0 && point.x < gridWidth && point.y < gridDepth;
    }

    private static float Heuristic(Vector2Int a, Vector2Int b)
    {
        // Manhattan distance is admissible for four-direction movement.
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    private void OnDestroy()
    {
        if (routeMaterial != null)
            Destroy(routeMaterial);
    }
}
