# Shared Sprite Character System

## Direction
The game uses smooth, hand-painted 2D sprites for character visuals. Runtime movement, world coordinates, collision and navigation remain independent from the visual rig.

## One shared rig
- One canonical 20-bone hierarchy for both male and female skins.
- One shared set of skeletal motion: idle, walk and run; work is an additional upper-body motion.
- Skin parts are SpriteSkin-compatible artwork bound to the canonical bones.
- Clothes, hair, beard and body variants use the same bone names, hierarchy and compatible bind poses.
- Tools use the dedicated `Tool` appearance slot and attach to `RightHandSocket`; accessories and headwear use the chest/head attachment points.\n- `CharacterAppearanceData.toolId` stores a stable tool ID just like hair and clothing IDs.
- Do not create a separate skeleton or animation controller for each skin.

## Smooth visual style
- Hand-painted / softly shaded illustration, not pixel art.
- Transparent PNG artwork with clean antialiased edges.
- Consistent proportions, camera angle, light direction, scale and anchor points across layers.
- Use high-resolution source artwork for smooth camera zoom; downsample through Unity import settings rather than drawing pixel art.
- Walk loops should have contact, passing, down and up poses, with feet planted during contact.

## Directional artwork
Prepare four directional skin variants: South, West, East and North. Each directional variant uses the same canonical skeleton and animation timing. Direction changes select corresponding directional artwork; they do not create another rig.
For modular skins, every layer needs matching directional artwork and frame timing. A missing optional layer must not affect the base animation.

## Runtime driver
CharacterSpriteAnimationDriver supplies a lightweight procedural first-pass idle/walk/run/work motion on the canonical Transform bones. It is a rig preview and fallback. Final production motion should be authored as shared Unity 2D Animation clips against the same hierarchy and reused by all compatible skins.
The driver does not move the gameplay Player or replace navigation. It only animates CharacterVisualRoot.

## Skin composition
Use stable, language-independent IDs in CharacterAppearanceData and CharacterAppearanceCatalog. Keep body, face, eyes, hair, beard, clothing, shoes, accessories and tools as separate visual slots. Male/female differences belong to selected artwork and allowed options, not separate code or skeletons.

## Import and authoring checklist
1. Import each directional base body as Sprite (2D and UI), Mesh Type Tight, Filter Mode Bilinear, Compression None or a visually lossless setting.
2. Open Sprite Editor > Skinning Editor; bind the sprite mesh to the canonical 20 bones and generate/refine weights. Keep bone names and parent relationships identical in every direction and every skinned clothing layer.
3. Validate weights around shoulders, elbows, hips, knees, neck and waist. Avoid influences across opposite limbs.
4. Reuse the same bone hierarchy and bind-pose convention for clothing and hair layers.
5. Attach hand tools to RightHandSocket or LeftHandSocket; use BackSocket and HeadSocket for other attachments.
6. Test all four directions with idle and walk before adding more outfits.
7. Keep unrelated 3D environment/prototype assets until each corresponding scene has a sprite replacement. The unused `Creative_Characters_FREE` character pack has been removed because it was only a reference/test package and is not used by the sprite system.

## Current implementation notes\n- The runtime hierarchy and appearance slots are a functional foundation, but they are not the finished artwork pipeline.\n- Current slot renderers are attached to bone transforms. Production clothing that must bend around elbows, knees and the torso still needs SpriteSkin meshes with authored bone weights and compatible bind poses.\n- No finished male/female art pack or production walk-cycle sprite sheets are included yet.\n\n## First milestone
A single polished male base skin with four directions, smooth idle and walk, plus one interchangeable hair layer and one tool attachment. Female base artwork and the full wardrobe follow on the same rig.
