# Canonical Character Rig

## Locked design
- One shared 20-bone hierarchy for male and female characters.
- No separate skeletons, body-shape profiles, or age variants.
- Hair, beard, clothing, and held items are visual attachments using the same bone names.
- Held tools attach to `RightHandSocket` or `LeftHandSocket`; back and head attachments use their matching sockets.

## Create the reference hierarchy
1. In Unity, create or select an empty GameObject where the reference rig should live.
2. Run **My Project → Characters → Create Canonical Reference Rig**.
3. The tool creates `CharacterReferenceRig` with the canonical 20-bone names and parent relationships.
4. Use this hierarchy as the single naming and parenting authority when preparing male and female sprite rigs.

The builder is deliberately non-destructive outside its own `CharacterReferenceRig` child. If that child already exists, it asks before replacing it.

## Important distinction
The reference hierarchy is not yet a finished deforming SpriteSkin. Each artwork sprite still needs its own mesh geometry, bone bindings, bind poses, and weights in Unity's Skinning Editor. The skeleton hierarchy and names are shared; the mesh and weights belong to each sprite.

## Previous experimental work
The earlier directional-sheet bone authoring and manual mesh experiments are retained in the project for reference. They are not the new source of truth for the character skeleton. Do not delete them until the canonical rig has been checked in Unity and the old assets are no longer needed.

## Current scope
- Male / Female base artwork.
- Skin tone and tan tint.
- Eye color.
- Hair color and several hairstyles.
- Beard for male characters.
- Modular clothing.
- Tools and held props attached to hand sockets.
