using UnityEngine;

public sealed class LocationSpawnPoint : MonoBehaviour
{
    [SerializeField] private string spawnId = "Entry";
    [SerializeField] private Transform spawnTransform;

    public string SpawnId => spawnId;
    public Transform SpawnTransform => spawnTransform != null ? spawnTransform : transform;

    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(spawnId))
            spawnId = "Entry";
    }
}
