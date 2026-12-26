using UnityEngine;

/// <summary>
/// The single authoritative player spawn point. If no SpawnPoint is authored in
/// the scene, it is created at the center of Ground Tile X0 Z4.
/// </summary>
[DisallowMultipleComponent]
public sealed class PlayerSpawnPoint : MonoBehaviour
{
    private const int InitialRegionX = 0;
    private const int InitialRegionZ = 4;
    private const float DefaultRegionSize = 50f;
    private const string GroundObjectName = "World Ground";

    public static void EnsurePlayerAtSpawn(Transform player)
    {
        if (player == null)
            return;

        PlayerSpawnPoint spawnPoint = FindAnyObjectByType<PlayerSpawnPoint>();
        if (spawnPoint == null)
        {
            GameObject existing = GameObject.Find("SpawnPoint");
            GameObject spawnObject = existing != null ? existing : new GameObject("SpawnPoint");
            spawnPoint = spawnObject.GetComponent<PlayerSpawnPoint>();
            if (spawnPoint == null)
                spawnPoint = spawnObject.AddComponent<PlayerSpawnPoint>();

            if (existing == null)
                spawnPoint.PlaceAtInitialTileCenter();
        }

        IsometricPlayerController controller = player.GetComponent<IsometricPlayerController>();
        if (controller != null)
        {
            controller.TeleportTo(spawnPoint.transform.position, spawnPoint.transform.rotation);
            return;
        }

        CharacterController characterController = player.GetComponent<CharacterController>();
        bool wasEnabled = characterController != null && characterController.enabled;
        if (wasEnabled)
            characterController.enabled = false;

        player.SetPositionAndRotation(spawnPoint.transform.position, spawnPoint.transform.rotation);

        if (wasEnabled)
            characterController.enabled = true;
    }

    private void PlaceAtInitialTileCenter()
    {
        GameObject groundObject = GameObject.Find(GroundObjectName);
        Collider ground = groundObject != null ? groundObject.GetComponent<Collider>() : null;
        if (ground == null)
        {
            Debug.LogError("PlayerSpawnPoint: не найден World Ground с Collider; SpawnPoint не удалось разместить.");
            return;
        }

        PseudoSceneGroundPartition partition = groundObject.GetComponent<PseudoSceneGroundPartition>();
        float regionSize = partition != null ? partition.RegionSize : DefaultRegionSize;
        Bounds bounds = ground.bounds;
        int regionCountZ = Mathf.Max(1, Mathf.CeilToInt(bounds.size.z / regionSize));
        if (InitialRegionZ >= regionCountZ)
        {
            Debug.LogError($"PlayerSpawnPoint: участок X{InitialRegionX} Z{InitialRegionZ} находится за пределами World Ground.");
            return;
        }

        float minX = bounds.min.x + InitialRegionX * regionSize;
        float minZ = bounds.min.z + InitialRegionZ * regionSize;
        float width = Mathf.Min(regionSize, bounds.max.x - minX);
        float depth = Mathf.Min(regionSize, bounds.max.z - minZ);

        transform.SetPositionAndRotation(
            new Vector3(minX + width * 0.5f, bounds.max.y + 1f, minZ + depth * 0.5f),
            Quaternion.identity);
    }
}
