# Development Roadmap — My-project

- **Status:** Initial proposal
- **Version:** 0.1
- **Last updated:** 2026-12-24

This roadmap is organized around playable milestones, not calendar estimates. A milestone is complete only after it works in the Unity scene and passes its acceptance checks.

## Milestone 0 — Project foundation

**Goal:** A reliable isometric farm scene.

- [x] Create a separate isometric prototype scene.
- [x] Implement mouse point-and-click movement.
- [x] Implement A* pathfinding and obstacle avoidance.
- [x] Fix camera and ground references in the prototype scene.
- [x] Make the orthographic camera fixed rather than player-following.
- [ ] Verify current camera and movement changes in the local Unity Editor.
- [ ] Establish dedicated farm scene and reusable scene setup.

**Acceptance:** Player can move by clicking walkable ground; camera remains fixed; obstacles are respected; original Starter Assets scene remains unchanged.

## Milestone 1 — Interaction foundation

**Goal:** The player can select and interact with world objects.

- [ ] Shared interactable contract.
- [ ] Mouse target selection and feedback.
- [ ] Interaction range and movement-to-interact.
- [ ] Contextual action feedback.
- [ ] Separate ground, obstacle and interactable layers.

**Acceptance:** Clicking an object selects the correct target and offers only valid actions. The player can approach it using point-and-click movement.

## Milestone 2 — First farm plots

**Goal:** Establish a farm area with persistent plot states.

- [ ] Plot prefab and stable plot ID.
- [ ] Plot selection.
- [ ] Prepare / clear plot action.
- [ ] Plot state model.
- [ ] Visual feedback for plot condition.

**Acceptance:** Multiple plots can be selected independently and their state changes correctly.

## Milestone 3 — Planting and crop growth

**Goal:** Complete the first plant-to-harvest cycle.

- [ ] Crop definition data asset.
- [ ] Seed item.
- [ ] Planting action and validation.
- [ ] Multiple visible growth stages.
- [ ] Centralized growth/time simulation.
- [ ] Harvest-ready feedback.

**Acceptance:** Player plants a seed, sees it grow through stages and can identify when it is ready to harvest.

## Milestone 4 — Harvest and inventory

**Goal:** Harvested goods become useful items.

- [ ] Item definitions and stable IDs.
- [ ] Inventory data model.
- [ ] Stack behavior.
- [ ] Harvest output.
- [ ] Inventory UI.
- [ ] Save/load of inventory and planted crops.

**Acceptance:** Harvesting adds the correct items; inventory survives a save/reload cycle.

## Milestone 5 — Crop care and weeds

**Goal:** Add meaningful farm maintenance.

- [ ] Watering / care action.
- [ ] Crop condition feedback.
- [ ] One weed type.
- [ ] Weed appearance rules.
- [ ] Weed removal action.
- [ ] Defined and visible crop effects.

**Acceptance:** Player can identify a weed problem, remove it and observe the defined gameplay effect.

## Milestone 6 — Processing

**Goal:** Turn harvested crops into processed products.

- [ ] Recipe definitions.
- [ ] First processing station.
- [ ] Input validation and consumption.
- [ ] Processing job state.
- [ ] Output collection.
- [ ] Save/load processing state.

**Acceptance:** A valid recipe consumes its inputs exactly once and produces the configured output, including across save/reload.

## Milestone 7 — Quests and orders

**Goal:** Give the player clear goals and rewards.

- [ ] Quest definitions.
- [ ] Objective tracking from gameplay events.
- [ ] Quest journal UI.
- [ ] Delivery / turn-in interaction.
- [ ] Rewards.
- [ ] Save/load quest progress.

**Acceptance:** A quest tracks real gameplay progress, can be completed and rewards are granted exactly once.

## Milestone 8 — Pests and treatments

**Goal:** Add a readable crop threat and response.

- [ ] First pest type.
- [ ] Infestation conditions.
- [ ] Visual warning.
- [ ] One treatment method.
- [ ] Defined effects on crop outcome.
- [ ] Save/load infestation state.

**Acceptance:** Player can recognize, treat and verify the outcome of an infestation.

## Milestone 9 — Economy and expansion

**Goal:** Connect production to farm progression.

- [ ] Selling workflow.
- [ ] Currency transactions.
- [ ] Seed/supply purchasing.
- [ ] Basic farm upgrades.
- [ ] Additional crop and recipe content.
- [ ] Unlock conditions.

**Acceptance:** Sales, purchases and rewards update balances and inventories consistently; progression unlocks correctly.

## Milestone 10 — Content and polish

**Goal:** Turn the prototype into a cohesive game experience.

- [ ] Final art direction and asset style.
- [ ] Animations and VFX.
- [ ] Audio feedback and ambience.
- [ ] UI polish and usability.
- [ ] Tutorial / onboarding.
- [ ] Balance pass.
- [ ] Performance profiling.
- [ ] Full save/load regression test.

## Prioritization rules

1. Complete one end-to-end loop before creating many crops or buildings.
2. Prefer systems that support multiple content entries over one-off scripts.
3. Add pests, seasons, livestock and other secondary systems only after the crop lifecycle is reliable.
4. Do not hardcode economy or growth balance values in multiple scripts.
5. Do not mark work complete without a Play Mode test.
6. Keep all development changes on `ai-development`; do not merge into `main` unless explicitly requested.

## Current next step

Verify the latest fixed-camera and point-and-click prototype locally. Then implement the shared interaction foundation, followed by one interactive farm plot. Avoid starting the full crop catalog or complex economy before the first plot interaction works.
