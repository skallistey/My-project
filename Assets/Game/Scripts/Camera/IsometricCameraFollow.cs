using UnityEngine;

/// <summary>
/// Фиксированная ортографическая камера для изометрического прототипа.
/// Установите этот компонент на Camera и назначьте Target в Inspector.
/// </summary>
[RequireComponent(typeof(Camera))]
public sealed class IsometricCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(10f, 10f, -10f);
    [SerializeField] private Vector3 lookAtOffset = new Vector3(0f, 1f, 0f);
    [SerializeField, Min(0f)] private float followSmoothTime = 0.12f;
    [SerializeField, Min(0.1f)] private float orthographicSize = 8f;

    private Camera controlledCamera;
    private Vector3 followVelocity;

    private void Awake()
    {
        controlledCamera = GetComponent<Camera>();
        controlledCamera.orthographic = true;
        controlledCamera.orthographicSize = orthographicSize;
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 desiredPosition = target.position + offset;
        transform.position = followSmoothTime <= 0f
            ? desiredPosition
            : Vector3.SmoothDamp(
                transform.position,
                desiredPosition,
                ref followVelocity,
                followSmoothTime);

        transform.rotation = Quaternion.LookRotation(
            target.position + lookAtOffset - transform.position,
            Vector3.up);
    }

    private void OnValidate()
    {
        if (controlledCamera == null)
            controlledCamera = GetComponent<Camera>();

        if (controlledCamera != null)
        {
            controlledCamera.orthographic = true;
            controlledCamera.orthographicSize = orthographicSize;
        }
    }
}
