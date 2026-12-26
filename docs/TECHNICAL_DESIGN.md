# Technical Design — My-project

- **Document status:** Initial architecture proposal
- **Version:** 0.1
- **Engine:** Unity 6 (6000.6.11f1)
- **Render pipeline:** URP 17.6.0
- **Input package:** Input System 1.20.1
- **Target architecture:** Data-driven gameplay systems with clear separation between definitions, runtime state, presentation and persistence.

## 1. Current repository baseline

The repository is a Unity project. The current prototype work is in the separate isometric scene:
- `Assets/Game/Scenes/IsometricPrototype.unity`
- `Assets/Game/Scripts/Player/IsometricPlayerController.cs`
- `Assets/Game/Scripts/Camera/IsometricCameraFollow.cs`
- `Assets/Editor/CreateIsometricPrototypeScene.cs`

The Starter Assets scene `Assets/Scenes/GetStarted_Scene.unity` is not the farming scene and should remain untouched while the new prototype is developed separately.

Current prototype direction:
- Isometric 2.5D view.
- Orthographic camera fixed in world space; it does not follow the player.
- Mouse-only point-and-click movement.
- A* pathfinding around obstacles.
- Movement route visualization.
- Unity Input System is enabled in project settings.

The current prototype is a movement/environment foundation, not a completed farming system. Do not describe planting, inventory, crop growth, pests, quests or processing as implemented until the corresponding systems exist and have been tested.

## 2. Architecture principles

1. **Separate definitions from save data.** Static crop/recipe/item definitions must not be the mutable save state.
2. **Data-driven content.** Add crops, items, recipes and quests through data assets rather than bespoke code wherever practical.
3. **Explicit state transitions.** Plot and crop lifecycle changes should be validated in one place.
4. **Event-driven updates.** Harvest, planting, delivery and processing should emit domain events used by inventory, quests and UI.
5. **Presentation is not authority.** UI displays state and requests actions; it should not own gameplay rules.
6. **Persistence is versioned.** Save data needs a schema version and stable IDs.
7. **Small vertical slices.** Implement and test one complete gameplay loop before building a large framework.

## 3. Proposed folder layout

This is a target layout, not a claim that these folders already exist.

```text
Assets/
  Game/
    Art/
      Environment/
      Crops/
      Props/
      Characters/
      UI/
    Audio/
    Data/
      Crops/
      Items/
      Recipes/
      Quests/
      Tools/
    Prefabs/
      Player/
      Farm/
      Crops/
      Stations/
      UI/
    Scenes/
      Bootstrap.unity
      Farm.unity
      IsometricPrototype.unity
    Scripts/
      Core/
      Input/
      Player/
      Camera/
      Interaction/
      Farming/
      Inventory/
      Processing/
      Quests/
      Economy/
      Save/
      UI/
    Settings/
    Tests/
      EditMode/
      PlayMode/
  Editor/
Docs/
  GAME_DESIGN_DOCUMENT.md
  TECHNICAL_DESIGN.md
  ROADMAP.md
```

Avoid moving or renaming existing assets without a specific migration plan. Unity `.meta` GUIDs must be preserved.

## 4. Runtime system boundaries

### 4.1 Input and player movement
Responsibilities:
- Read mouse input through the Unity Input System.
- Convert screen position to a world ray.
- Distinguish walkable ground from interactable targets.
- Request movement to a destination.
- Preserve A* pathfinding and obstacle avoidance.
- Keep camera transform independent from player movement.

Input should produce gameplay intents (move, select, interact), not directly mutate farm state.

### 4.2 Interaction system
A shared interaction contract should allow the player to interact with plots, crops, stations, containers and NPCs.

Proposed flow:
1. Mouse selects a target.
2. Target provides available interaction options.
3. Player chooses an action or uses a context default.
4. System checks distance, state and required items/tools.
5. Action executes and emits a result/event.
6. UI displays success or a clear reason for failure.

Avoid separate incompatible click handlers on every object.

### 4.3 Farm plot system
Each plot has a stable ID and runtime state.

Possible state fields:
- Plot ID
- Plot condition / preparation state
- Crop instance ID (optional)
- Moisture and fertility (only if approved)
- Weed condition
- Pest condition
- Last simulation timestamp or tick

Plot state should not be stored only in a MonoBehaviour field if it must survive scene reloads.

### 4.4 Crop definitions and crop instances
**CropDefinition** (static data, likely ScriptableObject):
- ID
- Display name / icon
- Seed item ID
- Harvest item ID
- Growth stage definitions
- Growth duration configuration
- Care requirements
- Harvest rules
- Recipe / season tags

**CropInstance** (mutable runtime/save data):
- Instance ID
- Crop definition ID
- Plot ID
- Current growth stage / growth progress
- Care condition
- Planting time or simulation tick
- Yield/quality modifiers, if used

Do not serialize ScriptableObject references directly into JSON save data. Store stable IDs and resolve definitions on load.

### 4.5 Time and growth simulation
A central time service should provide the game clock. Crop growth, weed spread, pest progression and production timers should use the same clock model.

Do not create an independent Update timer on every crop. Centralize simulation ticks or scheduled events to avoid unnecessary per-object work.

The exact clock model (real time, game time, offline progress) is an open design decision.

### 4.6 Weeds and pests
Keep crop growth separate from hazard simulation.
- Weed system evaluates eligible plots and updates weed condition.
- Pest system tracks infestation and applies effects to compatible crops.
- Treatment actions validate item/tool requirements and update the condition.
- Visual indicators subscribe to state changes.

Start with simple deterministic rules. Avoid random hidden penalties that the player cannot diagnose.

### 4.7 Inventory and item catalog
Use a central item catalog with stable item IDs. Runtime inventory contains item stacks, not scene object references.

Suggested stack model:
- Item ID
- Quantity
- Optional quality/variant metadata

Inventory API should validate add/remove/transfer operations and return explicit success/failure results. Quest and processing systems should use this API rather than editing UI slots.

### 4.8 Processing
A processing station references available recipe definitions.
A processing job stores:
- Job ID
- Recipe ID
- Input reservation/consumption
- Start time or remaining duration
- Output state
- Station ID

The system must define when inputs are consumed and what happens if a save occurs during processing.

### 4.9 Quests
Quest definitions are static data. Quest progress is runtime/save data.

Gameplay events (e.g. crop harvested, item delivered, weed removed) update relevant objectives. Quest UI reads progress and sends accept/turn-in requests; it does not calculate progress independently.

### 4.10 Economy and shops
All purchases, sales and rewards should pass through a transaction service. This avoids currency changes being scattered across UI and item scripts.

The transaction service should validate:
- Item and quantity
- Price and currency
- Available balance / stock
- Transaction result

Economy values should live in data/configuration, not hardcoded across gameplay scripts.

### 4.11 Save/load
Save data should contain stable IDs and serializable values, not direct references to Unity objects.

Suggested top-level save sections:
- Save schema version
- Game time
- Player state and inventory
- Farm plot states
- Crop instances
- Storage contents
- Processing jobs
- Quest progress
- Economy / unlock progression

Save/load requirements:
- Validate data before applying it.
- Handle missing or renamed definitions safely.
- Support schema migration when fields change.
- Write saves safely (temporary file then replace where supported).
- Do not silently overwrite a valid save after a load error.

The actual save location, number of slots and cloud-save support remain open.

## 5. Data assets

ScriptableObjects are a suitable authoring format for static definitions:
- CropDefinition
- ItemDefinition
- RecipeDefinition
- QuestDefinition
- ToolDefinition
- ProcessingStationDefinition

Runtime state should be separate serializable classes/structs. Avoid using a ScriptableObject as the live mutable state of a crop shared by all planted instances.

## 6. Events and UI

Potential domain events:
- PlotPrepared
- SeedPlanted
- CropGrowthStageChanged
- CropReady
- CropHarvested
- WeedAppeared / WeedRemoved
- PestInfestationChanged
- ItemAdded / ItemRemoved
- ProcessingStarted / ProcessingCompleted
- QuestProgressChanged / QuestCompleted
- CurrencyChanged

Events should carry IDs and relevant quantities. UI should subscribe/unsubscribe safely and refresh from authoritative state.

## 7. Scene and camera rules

- Keep the original Starter Assets scene separate.
- Develop the farming experience in a dedicated farm scene.
- Current camera is orthographic and fixed in world space.
- Player movement must not translate or rotate the camera.
- Screen-to-world raycasts must use the active gameplay camera.
- Interactable objects and ground should use deliberate layers/masks to avoid clicks hitting unintended colliders.
- If the farm map later exceeds the visible camera area, camera movement/zoom is a separate design decision; do not silently reintroduce player-follow behavior.

## 8. Performance guidelines

The project should remain practical on modest Windows hardware.
- Prefer event-driven updates and centralized simulation over one heavy Update loop per plant.
- Avoid frequent allocations in per-frame input and movement code.
- Use pooling only when profiling demonstrates a need.
- Keep pathfinding work bounded; avoid rebuilding a large grid on every frame.
- Use simple colliders for interaction.
- Profile in a representative scene before scaling to hundreds or thousands of crops.
- Avoid adding large dependencies without a clear need.

## 9. Testing strategy

### Edit Mode
- Crop growth calculations
- Plot state transitions
- Inventory add/remove/stack behavior
- Recipe input/output validation
- Quest objective progression
- Save serialization and migration

### Play Mode
- Mouse selection and interaction
- Player movement to plots and stations
- Plant → grow → harvest flow
- Weed/pest treatment
- Processing flow
- Quest completion and rewards
- Save, exit, reload and verify state

### Manual acceptance
A feature is not complete until it works in the target scene and has been checked in Play Mode. A successful script compile alone is not sufficient.

## 10. Implementation order

Implement systems in dependency order:
1. Stable scene, camera, player movement and interaction.
2. Plot selection and plot state.
3. Crop definitions, planting and visible growth.
4. Time simulation and save/load.
5. Harvest and inventory.
6. Watering / care.
7. Weeds.
8. Processing.
9. Quests.
10. Pests and treatments.
11. Economy, shops and expansion.
12. Content scale, polish and optimization.

This order can change if a vertical-slice test reveals a dependency, but avoid building UI and content before the underlying state rules are stable.
