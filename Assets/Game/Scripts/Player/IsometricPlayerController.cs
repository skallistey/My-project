using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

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
    [SerializeField, Min(0.05f)] private float stoppingDistance = 0.12f;

    [Header("Pathfinding")]
    [SerializeField, Min(0.2f)] private float gridCellSize = 0.5f;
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
    private Vector3 keyboardMoveDirection;
    private int waypointIndex;
    private float groundY;
    private Vector3 gridOrigin;
    private int gridWidth;
    private int gridDepth;
    private PathNode[,] grid;
    private readonly Collider[] overlapBuffer = new Collider[24];

    private sealed class PathNode
    {
        public Vector3 position;
        public bool walkable;
        public bool closed;
        public float gCost;
        public float hCost;
        public PathNode parent;
        public float FCost => gCost + hCost;
    }

    private static readonly Vector2Int[] Neighbours =
    {
        new Vector2Int(1, 0), new Vector2Int(-1, 0),
        new Vector2Int(0, 1), new Vector2Int(0, -1),
        new Vector2Int(1, 1), new Vector2Int(1, -1),
        new Vector2Int(-1, 1), new Vector2Int(-1, -1)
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
            groundY = groundCollider.bounds.max.y;
        else
            Debug.LogError("IsometricPlayerController: Ground collider was not found. Add a collider to the object named 'Ground'.", this);

        if (gameCamera == null)
            Debug.LogError("IsometricPlayerController: Main Camera was not found. Tag the gameplay camera as MainCamera.", this);

        CreateRouteLine();
    }

    private void Update()
    {
        HandleKeyboardInput();

        // Keyboard movement takes priority while a WASD key is held.
        if (keyboardMoveDirection.sqrMagnitude < 0.001f)
            HandleMouseClick();

        MoveAlongPath();
        UpdateRouteLine();
    }

    private void HandleKeyboardInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            keyboardMoveDirection = Vector3.zero;
            return;
        }

        Vector2 input = Vector2.zero;
        if (keyboard.wKey.isPressed) input.y += 1f;
        if (keyboard.sKey.isPressed) input.y -= 1f;
        if (keyboard.dKey.isPressed) input.x += 1f;
        if (keyboard.aKey.isPressed) input.x -= 1f;

        if (input.sqrMagnitude < 0.001f)
        {
            keyboardMoveDirection = Vector3.zero;
            return;
        }

        Vector3 forward = gameCamera != null ? gameCamera.transform.forward : Vector3.forward;
        Vector3 right = gameCamera != null ? gameCamera.transform.right : Vector3.right;
        forward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
        right = Vector3.ProjectOnPlane(right, Vector3.up).normalized;

        keyboardMoveDirection = (forward * input.y + right * input.x).normalized;
        waypoints.Clear();
        waypointIndex = 0;
    }

    private void HandleMouseClick()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame ||
            gameCamera == null || groundCollider == null)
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
        BuildGrid();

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
        for (int i = 0; i < foundPath.Count; i++)
        {
            Vector3 point = foundPath[i].position;
            point.y = transform.position.y;
            waypoints.Add(point);
        }

        return waypoints.Count > 0;
    }

    private void BuildGrid()
    {
        Bounds bounds = groundCollider.bounds;
        groundY = bounds.max.y;
        gridWidth = Mathf.Max(1, Mathf.FloorToInt(bounds.size.x / gridCellSize));
        gridDepth = Mathf.Max(1, Mathf.FloorToInt(bounds.size.z / gridCellSize));
        gridOrigin = new Vector3(
            bounds.min.x + gridCellSize * 0.5f,
            groundY,
            bounds.min.z + gridCellSize * 0.5f);

        grid = new PathNode[gridWidth, gridDepth];

        for (int x = 0; x < gridWidth; x++)
        {
            for (int z = 0; z < gridDepth; z++)
            {
                Vector3 position = gridOrigin + new Vector3(x * gridCellSize, 0f, z * gridCellSize);
                position.y = groundY + 0.5f;
                grid[x, z] = new PathNode
                {
                    position = position,
                    walkable = IsPositionWalkable(position),
                    gCost = float.PositiveInfinity
                };
            }
        }
    }

    private bool IsPositionWalkable(Vector3 position)
    {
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
        for (int x = 0; x < gridWidth; x++)
        for (int z = 0; z < gridDepth; z++)
        {
            PathNode node = grid[x, z];
            node.closed = false;
            node.parent = null;
            node.gCost = float.PositiveInfinity;
            node.hCost = 0f;
        }

        PathNode startNode = grid[start.x, start.y];
        PathNode goalNode = grid[goal.x, goal.y];
        startNode.gCost = 0f;
        startNode.hCost = Heuristic(start, goal);

        List<PathNode> open = new List<PathNode> { startNode };

        while (open.Count > 0)
        {
            int bestIndex = 0;
            for (int i = 1; i < open.Count; i++)
                if (open[i].FCost < open[bestIndex].FCost)
                    bestIndex = i;

            PathNode current = open[bestIndex];
            open.RemoveAt(bestIndex);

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
                if (!next.walkable || next.closed)
                    continue;

                bool diagonal = direction.x != 0 && direction.y != 0;
                if (diagonal &&
                    (!grid[currentGrid.x + direction.x, currentGrid.y].walkable ||
                     !grid[currentGrid.x, currentGrid.y + direction.y].walkable))
                    continue;

                float newCost = current.gCost + (diagonal ? 1.41421356f : 1f);
                if (newCost >= next.gCost)
                    continue;

                next.parent = current;
                next.gCost = newCost;
                next.hCost = Heuristic(nextGrid, goal);

                if (!open.Contains(next))
                    open.Add(next);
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
        for (int radius = 1; radius < Mathf.Max(gridWidth, gridDepth); radius++)
        {
            for (int x = -radius; x <= radius; x++)
            for (int z = -radius; z <= radius; z++)
            {
                if (Mathf.Abs(x) != radius && Mathf.Abs(z) != radius)
                    continue;

                Vector2Int candidate = origin + new Vector2Int(x, z);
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
        Vector3 horizontalVelocity = Vector3.zero;

        if (keyboardMoveDirection.sqrMagnitude > 0.001f)
        {
            horizontalVelocity = keyboardMoveDirection * moveSpeed;
            Quaternion targetRotation = Quaternion.LookRotation(keyboardMoveDirection, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime);
        }
        else if (waypointIndex < waypoints.Count)
        {
            Vector3 target = waypoints[waypointIndex];
            Vector3 direction = Vector3.ProjectOnPlane(target - transform.position, Vector3.up);
            if (direction.magnitude <= stoppingDistance)
            {
                waypointIndex++;
            }
            else
            {
                direction.Normalize();
                horizontalVelocity = direction * moveSpeed;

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
        Vector3 velocity = horizontalVelocity;
        velocity.y = verticalVelocity;
        characterController.Move(velocity * Time.deltaTime);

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
        int dx = Mathf.Abs(a.x - b.x);
        int dz = Mathf.Abs(a.y - b.y);
        int diagonal = Mathf.Min(dx, dz);
        return diagonal * 1.41421356f + Mathf.Abs(dx - dz);
    }

    private void OnDestroy()
    {
        if (routeMaterial != null)
            Destroy(routeMaterial);
    }
}
