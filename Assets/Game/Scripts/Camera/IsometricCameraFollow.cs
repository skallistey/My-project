using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Фиксированная изометрическая камера: не следует за персонажем и не вращается.
/// Переносится только при переходе в соседнюю квадратную псевдолокацию.
/// Колесо мыши управляет исключительно приближением и отдалением.
/// </summary>
[RequireComponent(typeof(Camera))]
public sealed class IsometricCameraFollow : MonoBehaviour
{
    [Header("Zoom")]
    [SerializeField, Min(0.1f)] private float orthographicSize = 12f;
    [SerializeField, Min(0.001f)] private float zoomSensitivity = 0.02f;
    [SerializeField, Min(1f)] private float minZoom = 5f;
    [SerializeField, Min(1f)] private float maxZoom = 24f;

    [Header("Pseudo-scene transitions")]
    [SerializeField, Min(1f)] private float pseudoSceneSize = 50f;
    [SerializeField] private Transform player;
    [SerializeField] private Collider worldGround;

    private Camera controlledCamera;
    private Vector3 cameraOffsetFromRegionCenter;
    private Vector2Int currentRegion;
    private bool regionInitialized;

    private void Awake()
    {
        controlledCamera = GetComponent<Camera>();
        controlledCamera.orthographic = true;
        controlledCamera.orthographicSize = Mathf.Clamp(orthographicSize, minZoom, maxZoom);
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
            Debug.LogWarning("IsometricCameraFollow: player or World Ground was not found; pseudo-scene camera transitions are disabled.", this);
            return;
        }

        cameraOffsetFromRegionCenter = transform.position - GetGroundLookPoint();
        MoveToPlayerRegion(true);
    }

    private void Update()
    {
        if (controlledCamera == null)
            return;

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                controlledCamera.orthographicSize = Mathf.Clamp(
                    controlledCamera.orthographicSize - scroll * zoomSensitivity,
                    minZoom,
                    maxZoom);
            }
        }

        // Проверка границ не является слежением: внутри участка камера неподвижна.
        if (player != null && worldGround != null)
            MoveToPlayerRegion(false);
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

    private void OnValidate()
    {
        pseudoSceneSize = Mathf.Max(1f, pseudoSceneSize);
        minZoom = Mathf.Max(1f, minZoom);
        maxZoom = Mathf.Max(minZoom, maxZoom);
        orthographicSize = Mathf.Clamp(orthographicSize, minZoom, maxZoom);

        if (controlledCamera == null)
            controlledCamera = GetComponent<Camera>();
        if (controlledCamera != null)
        {
            controlledCamera.orthographic = true;
            controlledCamera.orthographicSize = orthographicSize;
        }
    }
}
