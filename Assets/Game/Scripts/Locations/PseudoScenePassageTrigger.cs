using UnityEngine;

/// <summary>Runtime trigger для одного направления через двусторонний проход.</summary>
[DisallowMultipleComponent]
public sealed class PseudoScenePassageTrigger : MonoBehaviour
{
    private PseudoSceneTransitionSystem owner;
    private Vector3 destinationPosition;
    private Quaternion destinationRotation;
    private string displayName;

    public Vector3 DestinationPosition => destinationPosition;
    public Quaternion DestinationRotation => destinationRotation;
    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? "Проход" : displayName;

    public void Initialize(PseudoSceneTransitionSystem transitionSystem, Vector3 destination,
        Quaternion rotation, string label)
    {
        owner = transitionSystem;
        destinationPosition = destination;
        destinationRotation = rotation;
        displayName = label;
    }

    private void OnTriggerEnter(Collider other)
    {
        IsometricPlayerController player = other.GetComponent<IsometricPlayerController>();
        if (player != null && owner != null)
            owner.OnPassageEntered(this);
    }

    private void OnTriggerExit(Collider other)
    {
        IsometricPlayerController player = other.GetComponent<IsometricPlayerController>();
        if (player != null && owner != null)
            owner.OnPassageExited(this);
    }
}
