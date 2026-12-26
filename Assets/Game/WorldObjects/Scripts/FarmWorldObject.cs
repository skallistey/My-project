using UnityEngine;

namespace FarmGame.WorldObjects
{
    public enum WorldObjectCategory
    {
        Unclassified = 0,
        Ground = 1,
        Building = 2,
        Fence = 3,
        Nature = 4,
        Decoration = 5,
        Prop = 6,
        Tool = 7
    }

    /// <summary>
    /// Shared marker/configuration component for placeable 2D world-art prefabs.
    /// Gameplay behaviours (harvesting, building, interaction) are added separately.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FarmWorldObject : MonoBehaviour
    {
        [SerializeField] private WorldObjectCategory category = WorldObjectCategory.Unclassified;
        [SerializeField] private Vector2Int footprint = Vector2Int.one;
        [SerializeField] private bool blocksMovement;
        [SerializeField] private bool canBePlaced = true;

        public WorldObjectCategory Category => category;
        public Vector2Int Footprint => footprint;
        public bool BlocksMovement => blocksMovement;
        public bool CanBePlaced => canBePlaced;

#if UNITY_EDITOR
        public void Configure(WorldObjectCategory newCategory)
        {
            category = newCategory;
        }
#endif
    }
}
