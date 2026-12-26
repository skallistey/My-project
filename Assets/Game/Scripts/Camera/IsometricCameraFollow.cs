using UnityEngine;

/// <summary>
/// Неподвижная ортографическая камера для изометрического прототипа.
/// Положение и направление камеры задаются Transform в сцене и не меняются во время игры.
/// </summary>
[RequireComponent(typeof(Camera))]
public sealed class IsometricCameraFollow : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float orthographicSize = 12f;

    private Camera controlledCamera;

    private void Awake()
    {
        controlledCamera = GetComponent<Camera>();
        controlledCamera.orthographic = true;
        controlledCamera.orthographicSize = orthographicSize;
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
