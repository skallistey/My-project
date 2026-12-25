# Character Sprite Rigging — first pass

This workflow authors a shared starter skeleton for the four male directional sprites.

## 1. Generate the starter hierarchy

1. Select the original 2x2 PNG texture in the Unity Project window.
2. Run **My Project → Characters → Create Starter Bones For Directional Sheet**.
3. Confirm the operation. It adds the same 20 bone names and parent relationships to all four slices.
4. The generator reads each slice rectangle and pivot, converts normalized anatomical landmarks into pixel-space parent-local bone positions, and uses slightly adjusted landmarks for profile views. These remain a proportion-based starting template, not final art placement.

The generator refuses to overwrite any slice that already contains bones. This protects manual rig work.

## 2. Fit the bones to the artwork

1. Open the texture in **Sprite Editor**.
2. Switch to **Skinning Editor**.
3. Select each directional Sprite and inspect the generated skeleton. The template assumes the character fills roughly the same vertical range in each slice; if your artwork has different margins or proportions, adjust the joints to the visible anatomy.
4. Move each joint to the corresponding anatomical pivot. Keep the names and parent relationships unchanged between directions.
5. Adjust bone lengths and orientation to match the silhouette. Side views may need overlapping near/far limbs.

The required names match the runtime visual hierarchy: Root, Body, Spine, Chest, Neck, Head, both arm/forearm/hand chains, both leg/foot chains, and the four sockets.

## 3. Geometry and weights

After positioning bones:

1. Generate or edit the character mesh geometry so it follows the silhouette.
2. Generate initial weights, then paint/refine them manually.
3. Check shoulders, elbows, hips, knees, neck, and the waist for unwanted stretching or detached-looking parts.
4. Apply changes and reimport the texture.
5. Select each Sprite sub-asset and run **My Project → Characters → Audit Selected Skinned Sprite**.
6. Select the original texture and run **My Project → Characters → Audit Directional Character Sheet**.

A passing metadata audit is not proof of good deformation. Test representative bone rotations in Skinning Editor before creating animation clips.

## Important limitation

The starter generator writes bone metadata only. It does not generate mesh geometry, skin weights, bind poses by hand, animation clips, or a SpriteSkin component. The art must be fitted and weighted in Unity's Skinning Editor.
