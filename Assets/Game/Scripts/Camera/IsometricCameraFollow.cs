using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Фиксированная изометрическая камера. Не следует за игроком и не вращается.
/// При смене псевдосцены переносится к её центру; внутри участка перемещается только стрелками.
/// Один шаг колеса мыши изменяет Orthographic Size ровно на 1 метр.
/// </summary>
[RequireComponent(typeof(Camera))]
public sealed class IsometricCameraFollow : MonoBehaviour
{
    [Header("Zoom")]
    [SerializeField, Min(1f)] private float orthographicSize = 12f;
    [SerializeField, Min(1f)] private float minZoom = 5f;
    [SerializeField, Min(1f)] private float maxZoom = 24f;

    [Header("Camera movement")]
    [SerializeField, Min(0.1f)] private float panSpeed = 12f;

    [Header("Pseudo-scenes")]
    [SerializeField, Min(1f)] private float pseudoSceneSize = 50f;
    [SerializeField] private Transform player;
    [SerializeField] private Collider worldGround;

    private Camera controlledCamera;
    private WorldMapOverlay mapOverlay;
    private Vector3 cameraOffsetFromRegionCenter;
    private Vector2Int currentRegion;
    private bool regionInitialized;

    public Vector2Int CurrentRegion => currentRegion;
    public int RegionColumns => worldGround != null ? Mathf.CeilToInt(worldGround.bounds.size.x / pseudoSceneSize) : 0;
    public int RegionRows => worldGround != null ? Mathf.CeilToInt(worldGround.bounds.size.z / pseudoSceneSize) : 0;

    private void Awake()
    {
        controlledCamera = GetComponent<Camera>();
        controlledCamera.orthographic = true;
        controlledCamera.orthographicSize = Mathf.Clamp(orthographicSize, minZoom, maxZoom);

        mapOverlay = GetComponent<WorldMapOverlay>();
        if (mapOverlay == null)
            mapOverlay = gameObject.AddComponent<WorldMapOverlay>();
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        if (worldGround == null)
        {
            GameObject groundObject = GameObject.Find("World Ground");
            if (groundObject != null)
                worldGround = groundObject.GetComponent<Collider>();
        }

        if (player == null || worldGround == null)
        {
            Debug.LogWarning("IsometricCameraFollow: player or World Ground was not found; pseudo-scene camera controls are disabled.", this);
            return;
        }

        cameraOffsetFromRegionCenter = transform.position - GetGroundLookPoint();
        MoveToPlayerRegion(true);
        mapOverlay.Initialize(player, worldGround, this, pseudoSceneSize);
    }

    private void Update()
    {
        if (controlledCamera == null)
            return;

        ReadZoomInput();
        ReadPanInput();

        // Камера переносится только при пересечении игроком границы псевдосцены.
        if (player != null && worldGround != null)
            MoveToPlayerRegion(false);
    }

    private void ReadZoomInput()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null)
            return;

        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) < 0.01f)
            return;

        // Windows обычно передаёт 120 единиц на один щелчок колеса.
        // Малые значения также считаются одним шагом для устройств с другим масштабом.
        int steps = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(scroll) / 120f));
        float direction = Mathf.Sign(scroll);
        controlledCamera.orthographicSize = Mathf.Clamp(
            controlledCamera.orthographicSize - direction * steps,
            minZoom,
            maxZoom);
    }

    private void ReadPanInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || worldGround == null || !regionInitialized)
            return;

        float horizontal = (keyboard.rightArrowKey.isPressed ? 1f : 0f)
                         - (keyboard.leftArrowKey.isPressed ? 1f : 0f);
        float vertical = (keyboard.upArrowKey.isPressed ? 1f : 0f)
                       - (keyboard.downArrowKey.isPressed ? 1f : 0f);
        Vector2 input = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);
        if (input.sqrMagnitude < 0.001f)
            return;

        Vector3 screenRight = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
        Vector3 screenUp = Vector3.ProjectOnPlane(transform.up, Vector3.up).normalized;
        Vector3 movement = (screenRight * input.x + screenUp * input.y)
                         * panSpeed * Mathf.Max(0.5f, controlledCamera.orthographicSize / 12f)
                         * Time.unscaledDeltaTime;

        Vector3 lookPoint = GetGroundLookPoint();
        Vector3 target = lookPoint + movement;
        target = ClampLookPointToCurrentRegion(target);
        transform.position += target - lookPoint;
    }

    private Vector3 ClampLookPointToCurrentRegion(Vector3 target)
    {
        Bounds bounds = worldGround.bounds;
        float minX = bounds.min.x + currentRegion.x * pseudoSceneSize;
        float minZ = bounds.min.z + currentRegion.y * pseudoSceneSize;
        float maxX = Mathf.Min(minX + pseudoSceneSize, bounds.max.x);
        float maxZ = Mathf.Min(minZ + pseudoSceneSize, bounds.max.z);

        float halfHeight = controlledCamera.orthographicSize;
        float halfWidth = halfHeight * controlledCamera.aspect;
        Vector3 right = transform.right;
        Vector3 up = transform.up;
        float extentX = Mathf.Abs(right.x) * halfWidth + Mathf.Abs(up.x) * halfHeight;
        float extentZ = Mathf.Abs(right.z) * halfWidth + Mathf.Abs(up.z) * halfHeight;

        target.x = ClampWithViewport(target.x, minX, maxX, extentX);
        target.z = ClampWithViewport(target.z, minZ, maxZ, extentZ);
        return target;
    }

    private static float ClampWithViewport(float value, float min, float max, float extent)
    {
        float low = min + extent;
        float high = max - extent;
        return low > high ? (min + max) * 0.5f : Mathf.Clamp(value, low, high);
    }

    private Vector3 GetGroundLookPoint()
    {
        Vector3 forward = transform.forward;
        if (Mathf.Abs(forward.y) < 0.001f)
            return new Vector3(transform.position.x, worldGround.bounds.max.y, transform.position.z);

        float distance = (worldGround.bounds.max.y - transform.position.y) / forward.y;
        return transform.position + forward * distance;
    }

    private void MoveToPlayerRegion(bool force)
    {
        Bounds bounds = worldGround.bounds;
        Vector2Int region = new Vector2Int(
            Mathf.Clamp(Mathf.FloorToInt((player.position.x - bounds.min.x) / pseudoSceneSize), 0,
                Mathf.Max(0, Mathf.CeilToInt(bounds.size.x / pseudoSceneSize) - 1)),
            Mathf.Clamp(Mathf.FloorToInt((player.position.z - bounds.min.z) / pseudoSceneSize), 0,
                Mathf.Max(0, Mathf.CeilToInt(bounds.size.z / pseudoSceneSize) - 1)));

        if (!force && regionInitialized && region == currentRegion)
            return;

        currentRegion = region;
        regionInitialized = true;

        float regionMinX = bounds.min.x + region.x * pseudoSceneSize;
        float regionMinZ = bounds.min.z + region.y * pseudoSceneSize;
        float regionWidth = Mathf.Min(pseudoSceneSize, bounds.max.x - regionMinX);
        float regionDepth = Mathf.Min(pseudoSceneSize, bounds.max.z - regionMinZ);
        Vector3 regionCenter = new Vector3(
            regionMinX + regionWidth * 0.5f,
            GetGroundLookPoint().y,
            regionMinZ + regionDepth * 0.5f);

        Vector3 cameraPosition = regionCenter + cameraOffsetFromRegionCenter;
        cameraPosition.y = transform.position.y;
        transform.position = cameraPosition;
    }

    /// <summary>Пересчитывает участок и переносит камеру после подтверждённого прохода.</summary>
    public void RefreshAfterPassage()
    {
        if (player == null || worldGround == null)
            return;

        MoveToPlayerRegion(true);
    }

    private void OnValidate()
    {
        pseudoSceneSize = Mathf.Max(1f, pseudoSceneSize);
        minZoom = Mathf.Max(1f, minZoom);
        maxZoom = Mathf.Max(minZoom, maxZoom);
        orthographicSize = Mathf.Clamp(orthographicSize, minZoom, maxZoom);
        panSpeed = Mathf.Max(0.1f, panSpeed);

        if (controlledCamera == null)
            controlledCamera = GetComponent<Camera>();
        if (controlledCamera != null)
        {
            controlledCamera.orthographic = true;
            controlledCamera.orthographicSize = orthographicSize;
        }
    }
}
