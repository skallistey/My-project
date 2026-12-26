using UnityEngine;

[RequireComponent(typeof(Collider))]
public sealed class LocationTransition : MonoBehaviour
{
    [SerializeField] private string targetSceneName;
    [SerializeField] private string targetSpawnId = "Entry";

    private void Reset()
    {
        Collider trigger = GetComponent<Collider>();
        if (trigger != null)
            trigger.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (string.IsNullOrWhiteSpace(targetSceneName) || string.IsNullOrWhiteSpace(targetSpawnId))
        {
            Debug.LogError("LocationTransition requires both a target scene name and a target spawn ID.", this);
            return;
        }

        SceneLoader.LoadLocation(targetSceneName, targetSpawnId);
    }
}
