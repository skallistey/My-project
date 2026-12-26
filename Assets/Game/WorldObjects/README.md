# Farming world-object atlas workflow

The source PNG atlases remain in `Assets/Downloads`. They are source material and are not modified by the importer.

## Import and slice

1. Open **Tools → Farming Assets → Atlas Importer & Prefab Generator**.
2. Select an atlas from `Assets/Downloads` (or use **Найти атласы**).
3. Click **Настроить импорт**. Unity configures it as Sprite / Multiple, 100 pixels per unit, no mipmaps, and uncompressed.
4. Click **Открыть Sprite Editor**.
5. Slice the atlas into individual object rectangles. Use Automatic only if the source has transparent gaps; for a sheet with a painted/opaque background, draw rectangles manually so background regions and neighboring objects are not included.
6. Give each slice a clear, stable name (for example `Ground_Bed_Dry`, `Fence_Wood_Short`, `Rock_Boulder_Large`, `Building_Cottage_Small`). Set pivots at the visual ground contact point / bottom center where appropriate. Click Apply.
7. Return to the generator and click **Создать Prefab для каждого Sprite**.

## Output

Prefabs are created under `Assets/Game/Art/WorldObjects/Prefabs/<AtlasName>/`. Each prefab contains a SpriteRenderer and FarmWorldObject marker. Colliders and gameplay behaviours are intentionally not guessed or added automatically; configure them according to the object's actual footprint and interaction rules.

The generator can be run again after updating the slices. It creates unique prefab names rather than overwriting existing prefabs.
