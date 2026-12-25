# Character Sprite Rigging — canonical first pass

This workflow keeps one shared 20-bone hierarchy for male and female characters. The current male 2x2 sheet already contains four directional Sprite slices, matching bone topology, and mesh geometry.

## 1. Check the four directional slices

1. Select the original 2x2 PNG texture in the Unity Project window.
2. Run **My Project → Characters → Audit Directional Character Sheet**.
3. Confirm that all four slices exist and share the same 20 bone names and parent relationships.
4. If the audit reports errors, stop and fix the rig metadata before continuing.

## 2. Generate weights in Skinning Editor

The custom provisional-weight command has been withdrawn from the menu because Unity's Sprite Editor data-provider Apply path throws a NullReferenceException on this sheet. Repeatedly running that command will not help and may leave the importer in an uncertain state.

1. Open the selected texture in **Sprite Editor** and switch to **Skinning Editor**.
2. Select the first directional sprite and use the built-in **Generate Weights** tool in the Skinning Editor.
3. Repeat for the other three directions. Do not replace the existing bones or mesh geometry.
4. Save the Sprite Editor changes.

If Unity reports an error while generating weights, stop and send the complete Console error. Do not run the withdrawn custom generator.

## 3. Inspect and refine

1. Inspect all four directions in the Weight view. Confirm that the mesh has visible bone influence and that weights are normalized.
2. Use Preview Pose to test shoulders, elbows, wrists, hips, knees, ankles, neck, and waist.
3. Correct unwanted stretching, detached-looking joints, and influence leaking between near/far limbs with the Weight Brush / Weight Slider.
4. Keep the same bone names and parent relationships for every direction.

## 4. Run the audits

1. Select each Sprite sub-asset and run **My Project → Characters → Audit Selected Skinned Sprite**.
2. Select the original texture and run **My Project → Characters → Audit Directional Character Sheet**.
3. Treat passing audits as structural checks only. The final acceptance test is a visual deformation check in Skinning Editor and then in a scene with Sprite Skin.

## Menu cleanup

The obsolete starter-bone generator, its pixel-offset calibration window, and the custom provisional-weight generator are intentionally hidden from the **My Project** menu. The current canonical bones are already present, so those authoring commands are not part of the active workflow.

## Important limitations

Weight generation does not create new mesh geometry, change bone placement, generate animation clips, or add a SpriteSkin component to a scene object. Female artwork must use the same canonical 20 bone names and parent relationships, but its own mesh and weights will be authored separately.
