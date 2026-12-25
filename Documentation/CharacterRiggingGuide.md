# Character Sprite Rigging — canonical first pass

This workflow keeps one 20-bone hierarchy for male and female characters. The current male 2x2 sheet already contains four directional Sprite slices, matching bone topology, and mesh geometry. Its vertex weights were empty, so the next operation is to create provisional weights without replacing the existing mesh or bones.

## 1. Check the four directional slices

1. Select the original 2x2 PNG texture in the Unity Project window.
2. Run **My Project → Characters → Audit Directional Character Sheet**.
3. Confirm that all four slices exist and share the same 20 bone names and parent relationships.
4. If the audit reports errors, stop and fix the rig metadata before generating weights.

## 2. Generate provisional weights

1. Keep the original male 2x2 PNG selected.
2. Run **My Project → Characters → Generate Provisional Weights For Male Directions**.
3. Read the confirmation carefully and choose **Generate Weights** only if the sheet has no existing non-zero weights.
4. The tool assigns up to four normalized influences per mesh vertex using distance to the existing bone segments. It skips attachment sockets and does not change SpriteBone positions, mesh vertices, triangle indices, or edges.
5. The generator refuses to run if any of the four slices already contains non-zero weights. This protects manual weight painting from accidental replacement.

These are starter weights, not final production weights. The distance-based method is a practical first pass and may blend across nearby limbs or torso areas in ways that need correction.

## 3. Inspect and refine in Skinning Editor

1. Open the texture's **Sprite Editor → Skinning Editor**.
2. Inspect all four directions in the Weight view. Confirm that the mesh has visible bone influence and that weights are normalized.
3. Use Preview Pose to test shoulders, elbows, wrists, hips, knees, ankles, neck, and waist.
4. Correct unwanted stretching, detached-looking joints, and influence leaking between near/far limbs with the Weight Brush / Weight Slider.
5. Save the Sprite Editor changes.

Do not delete or replace the existing bone layout or mesh while refining weights. Keep the same bone names and parent relationships for every direction.

## 4. Run the audits

1. Select each Sprite sub-asset and run **My Project → Characters → Audit Selected Skinned Sprite**.
2. Select the original texture and run **My Project → Characters → Audit Directional Character Sheet**.
3. Treat passing audits as structural checks only. The final acceptance test is a visual deformation check in Skinning Editor and then in a scene with Sprite Skin.

## Previous calibration tools

The older **Create Starter Bones For Directional Sheet** and **Configure Starter Bone Offsets** commands remain available for legacy experiments. They are not required for the current male sheet, which already has its canonical bone metadata. Do not run the old generator over the current sheet unless intentionally replacing its bone placement after backing up the asset.

## Important limitations

The provisional weight generator does not create new mesh geometry, change bone placement, generate animation clips, or add a SpriteSkin component to a scene object. Female artwork must use the same canonical 20 bone names and parent relationships, but its own mesh and weights will be authored separately.
