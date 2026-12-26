# Character Sprite Production Specification

This is the production contract for the first reusable character skin. It is intentionally independent from any single male/female design.

## Art direction
- Soft, polished, hand-painted cartoon illustration.
- Smooth antialiased contours, gentle painted shading and restrained texture.
- Not pixel art, not photorealistic, not 3D renders.
- Consistent orthographic/isometric game presentation: four authored facings (South, West, East, North).
- Transparent PNG; no floor, shadow blob, labels, grid, perspective camera or background.
- Keep the complete character inside the canvas with consistent scale and foot baseline.

## Master canvas
- Reference character height: 2 Unity units.
- Work at 1024 x 1024 per directional sprite as a starting source resolution.
- Feet baseline and character center must match in all directions.
- Sprite pivot: bottom-center at the ground contact point.
- Export each direction as its own PNG/Sprite asset. Do not pack four facings into a single texture if each facing needs independent SpriteSkin metadata.

## Shared skeleton
Every skinned base body and deforming clothing layer uses exactly these bone names and hierarchy:
1. Root
2. Body -> Root
3. Spine -> Body
4. Chest -> Spine
5. Neck -> Chest
6. Head -> Neck
7. LeftArm -> Chest -> LeftForearm -> LeftHand
8. RightArm -> Chest -> RightForearm -> RightHand
9. LeftLeg -> Body -> LeftFoot
10. RightLeg -> Body -> RightFoot
11. RightHandSocket -> RightHand
12. LeftHandSocket -> LeftHand
13. BackSocket -> Chest
14. HeadSocket -> Head

The full hierarchy contains 20 transforms. Do not rename, reorder semantically, or insert skin-specific replacement bones. SpriteSkin bone metadata must use the same names. All directional variants use compatible bind-pose conventions.

## Modular layers
- Base body: skin silhouette, arms, legs, neck and head.
- Face details: eyes, eyebrows, nose and mouth; can be rigid head-attached sprites if they do not need deformation.
- Hair and beard: separate layers; head-attached or skinned if they cross bending areas.
- Shirt, jacket, trousers and dress: skinned layers with authored mesh geometry, weights and bind poses.
- Shoes: foot-attached sprites or skinned layers if deformation is needed.
- Hat, glasses and small accessories: rigid socket/head-attached sprites.
- Hand tools: rigid sprites attached to RightHandSocket or LeftHandSocket.
- Back accessories: BackSocket.
- Every optional layer may be absent without breaking the base body.

## Directional artwork contract
Each catalog option may define South, West, East and North sprites. If a direction is not provided, the generic sprite field is used as a fallback. Keep matching scale, pivot, bone names, layer order and visual style across all four directions.

## First animation target
The shared 20-bone rig is animated once, independently from the skin:
- Idle: subtle breathing and small natural posture shifts.
- Walk: contact, down, passing and up phases; feet should not slide during contact.
- Run: faster cadence and larger arm/leg swing.
- Work: planted legs and a repeated upper-body/tool action.
- Use the same motion data for male and female skins.

For a smooth walk, author a reusable 2D Animation clip on the shared hierarchy. Do not create a separate clip for every outfit. The procedural runtime driver is only a preview/fallback until authored clips are connected.

## Unity import and validation
1. Import as Sprite (2D and UI), Bilinear filtering, no lossy compression for master artwork.
2. In Sprite Editor > Skinning Editor, create the canonical 20 bones and mesh geometry.
3. Generate weights, then manually refine shoulders, elbows, hips, knees, neck and waist.
4. Generate bind poses and save the sprite.
5. Run My Project > Characters > Audit Selected Skinned Sprite.
6. Test the sprite with the shared visual rig at Idle, Walk and Run.
7. Repeat for each direction and each deforming clothing layer.
8. Rigid layers can omit bone metadata and attach to their designated socket.

## Scope guard
Do not delete unrelated 3D environment, terrain, prototype or starter assets until their scene references are identified and their sprite replacements are implemented. Only the unused Creative_Characters_FREE test package has been removed so far.
