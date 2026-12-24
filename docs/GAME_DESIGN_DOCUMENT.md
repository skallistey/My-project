# Game Design Document — Farm Game

- **Project:** My-project
- **Document status:** Initial design baseline
- **Version:** 0.1
- **Last updated:** 2026-12-24
- **Engine:** Unity 6 (6000.6.11f1)
- **Rendering:** URP 17.6.0
- **Perspective:** Isometric 2.5D
- **Input:** Mouse-only point-and-click

> This document separates confirmed direction from proposed mechanics and decisions that still require approval. Values such as crop timings, prices, quantities and progression thresholds are intentionally not fixed yet.

## 1. High concept

An isometric farming and homestead-management game. The player develops a farm, prepares plots, plants and grows crops, protects them from weeds and pests, harvests produce, processes it into more valuable goods, fulfills quests and gradually expands the farm.

The central experience is a satisfying, readable cycle of planning, caring, harvesting and improving. The farm should feel alive: plants visibly change as they grow, neglected plots develop problems, and the player's choices influence yield, quality and income.

## 2. Design pillars

1. **Understandable interaction.** The world is operated through the mouse. The player clicks the ground to move and interacts with objects through clear contextual actions.
2. **Visible growth and feedback.** Every important crop state and farm problem should be communicated visually, not only through text or hidden statistics.
3. **Meaningful care.** Planting is the beginning, not the end. Watering, weeds, pests and timing can affect the result.
4. **A useful harvest.** Produce has several destinations: storage, sale, processing and quest delivery.
5. **Steady farm development.** New crops, tools, processing options, land and quest opportunities expand the player's choices.
6. **Fair, legible systems.** Rules, costs, risks and rewards should be understandable and consistent.

## 3. Genre and presentation

- Primary genre: farming / life simulation.
- Secondary elements: light management, crafting/processing, quests and exploration (scope to be decided).
- Camera: fixed isometric orthographic view for the current prototype. It does not follow the player.
- Movement: point-and-click. Keyboard movement (including WASD) is not part of the agreed control scheme.
- Visual target: readable 2.5D/isometric world. Final art direction, level of realism and animation style remain open.

## 4. Core gameplay loop

1. Inspect the farm and decide what needs attention.
2. Prepare a plot: clear it, remove weeds if necessary and make it ready for planting.
3. Select a crop and plant seeds.
4. Care for growing plants. Water and other care actions depend on the crop and its needs.
5. Monitor weeds, pests and plant condition.
6. Harvest when the crop is ready.
7. Sort the harvest: store it, sell it, process it or reserve it for a quest.
8. Earn money, resources, reputation or other rewards.
9. Improve tools, unlock content and expand the farm.
10. Repeat with more complex crops, production chains and goals.

## 5. Farm plots and soil

### 5.1 Plot states (proposed baseline)

A plot should have an explicit state, for example:
- Untilled / uncleared
- Prepared
- Planted
- Growing
- Ready to harvest
- Withered / failed (if crop rules permit this)

Weeds and pest infestation should be represented as separate conditions or overlays where practical, rather than multiplying every possible plot state into a large enum.

### 5.2 Plot interactions

Potential actions:
- Clear debris or weeds
- Till / prepare soil
- Plant selected seed
- Water
- Apply an appropriate treatment
- Harvest
- Inspect crop and plot information

Actions should only be offered when valid for the selected plot. The interface should explain why an action is unavailable.

### 5.3 Soil properties — open design

Possible properties include fertility, moisture and quality. They should only be added if they create understandable decisions and do not turn routine farming into excessive micromanagement.

## 6. Crops and growth

Each crop definition should describe:
- Unique identifier and display name
- Seed item and harvested item
- Growth stages and their visual representations
- Growth duration or stage durations
- Water / care requirements, if used
- Harvest conditions
- Yield range and quality rules, when designed
- Season or environment restrictions, if seasons are introduced
- Possible weed / pest interactions
- Processing recipes that accept the harvest

Growth should be data-driven so new crops can be added without writing a bespoke gameplay script for each one.

### 6.1 Growth stages (generic proposal)

Seed planted → sprout → young plant → mature plant → harvest-ready.

The number and appearance of stages may differ by crop. The game should communicate readiness clearly.

### 6.2 Time progression — decision required

Decide whether growth advances:
- In real time while the game is running;
- In discrete in-game time (hours/days);
- Or through a hybrid system.

The game must save growth progress and restore it consistently after loading. Offline growth should not be assumed until explicitly designed.

## 7. Weeds

Weeds are a farm-maintenance challenge, not merely decoration.

Possible rules:
- Weeds can appear on empty or planted plots.
- If ignored, they may compete with crops or increase maintenance.
- The player removes them using an appropriate interaction/tool.
- Weed pressure and removal should be visible and predictable.

Exact spread rate, penalties, tool requirements and whether weeds can damage crops are open decisions.

## 8. Pests and plant diseases

Pests create a second layer of crop care. Different pest types may affect different crops or growth stages.

Potential system:
- Infestation appears on affected plants or plots.
- Visual cues help identify the problem.
- The player identifies the issue and selects a suitable response.
- Treatment has a cost (time, item, money or trade-off).
- Untreated infestation may reduce yield, quality or destroy a crop, depending on final balance.

Do not introduce many pest types at once. Start with one clearly readable pest and one countermeasure, then expand.

Diseases, beneficial insects, prevention and organic/chemical treatment are possible later features, not confirmed requirements.

## 9. Harvest and crop quality

Harvesting should be a clear interaction available when a crop reaches its harvest-ready condition.

Potential yield modifiers:
- Crop type and growth stage
- Care performed during growth
- Weed or pest damage
- Soil condition, if implemented
- Harvest timing, if the game supports it

Quality tiers (for example, ordinary / good / excellent) are a possible extension. They should only be introduced when the player can understand how to influence quality.

Harvest output should enter the inventory or a suitable nearby storage destination according to a consistent rule.

## 10. Inventory, storage and items

The player needs an inventory for seeds, tools, harvested goods, processed goods and quest items.

Item definitions should be data-driven and include:
- Stable ID
- Display name and icon
- Item category
- Stack rules and maximum stack size
- Description
- Sell value or other economy data when applicable
- Tags used by recipes and quests

Storage capacity, stack limits, weight limits and container management are open design decisions. Avoid imposing unnecessary inventory friction before the core loop is enjoyable.

## 11. Processing and production

Processing turns raw harvest into products with additional uses or value.

Potential examples:
- Grain → flour
- Fruit → juice or preserves
- Milk → cheese (if livestock is added)
- Vegetables → pickles or other preserved goods

These are examples only; the actual product list is not yet approved.

Each recipe should define:
- Input item(s) and quantities
- Output item(s) and quantities
- Required station or building
- Processing duration, if any
- Optional fuel or extra resource
- Unlock condition, if any

Processing stations should be interactive world objects. The player should be able to see what is required, what will be produced and whether the recipe can currently run.

## 12. Economy and trade

The economy connects farming, processing, quests and expansion.

Potential money sources:
- Selling raw produce
- Selling processed products
- Completing orders and quests

Potential expenses:
- Seeds and supplies
- Tools and upgrades
- Processing inputs
- Land and building improvements
- Pest / weed treatments

Prices, market fluctuations, recurring costs, shop access and selling workflow are not yet defined. The economy should reward planning and processing without making raw-crop sales useless.

## 13. Quests and orders

Quests provide short- and long-term goals.

Potential quest categories:
- Deliver a specified quantity of a crop.
- Deliver processed goods.
- Prepare or improve part of the farm.
- Remove weeds or resolve an infestation.
- Reach a farming milestone.
- Fulfill recurring orders.

A quest definition should include:
- ID and title
- Description and objective(s)
- Required item / action / quantity
- Progress state
- Reward
- Availability and completion conditions

Quest objectives should update from actual gameplay events; they should not rely on fragile UI-only counters.

## 14. Progression and expansion

Possible progression layers:
- More crop varieties
- Better tools and more efficient actions
- Additional plots and land
- New processing stations
- More complex recipes
- New quest types and customers
- Cosmetic and functional farm improvements

The progression structure, unlock currency, land layout and any skill system remain open decisions.

## 15. World and characters

The farm is the core location. Nearby settlement, shops, customers, quest-givers, neighbors and exploration areas may support the farm loop.

The number of locations, NPC schedules, relationships, dialogue depth, story and narrative tone have not yet been specified. They should not be treated as implemented or committed features.

## 16. User interface and interaction

Principles:
- Mouse-first interaction throughout.
- Left-click on walkable ground issues a movement destination.
- Clicking an interactive object selects or interacts with it according to context.
- Show clear selection feedback and interaction range.
- Provide contextual actions for plots, crops, stations and NPCs.
- Show crop stage, readiness and visible problems without requiring repeated menu navigation.
- Inventory, quest journal, recipes and farm status should be readable and consistent.
- Do not require WASD for movement.

Exact controls for camera, selection modifiers, drag operations, hotbars and menus are open decisions.

## 17. Audio and atmosphere

Audio should reinforce planting, watering, harvesting, processing, weather and ambient farm life. The repository currently contains placeholder audio assets; final sound direction and music are not defined.

## 18. Accessibility and usability

- Important crop conditions should use both visual and textual/icon feedback, not color alone.
- Actions should provide immediate feedback.
- Avoid tiny click targets.
- Allow players to understand why an action failed.
- Consider adjustable text/UI scale and audio volume.
- Save feedback and error states should be clear.

## 19. Scope boundaries

### Confirmed direction
- Farming game.
- Isometric 2.5D presentation.
- Fixed orthographic camera in the current prototype.
- Mouse-only point-and-click movement.
- Farm plots, planting, crop growth, harvesting, weeds, pests, crop processing and quests are part of the intended game.

### Not yet specified
- Story, setting, world size and characters.
- Single-player / multiplayer.
- Seasons, weather and day/night rules.
- Livestock, fishing, mining and combat.
- Exact crop and pest catalog.
- Economy values, growth timings and quest rewards.
- Save-slot strategy and platform targets.
- Final art direction and audio direction.

These must remain decisions, not assumptions.

## 20. First playable target

A first meaningful farming slice should prove the core loop before adding large content volumes:

1. Fixed isometric camera and mouse-only point-and-click movement.
2. A small farm area with several clearly selectable plots.
3. One crop with multiple visible growth stages.
4. Planting and harvesting.
5. A simple watering / care action.
6. One weed type with a removal action.
7. Inventory that receives seeds and harvested produce.
8. One simple processing recipe and station.
9. One delivery quest with visible progress and reward.
10. Save and load of the farm state.

Pests can be added after the crop/plot lifecycle is reliable, or included as the next vertical-slice milestone if the core loop is stable.

## 21. Acceptance principles

A feature is not complete merely because a script exists. It should:
- Work in the intended scene in Play Mode.
- Have valid scene and prefab references.
- Handle invalid actions safely.
- Show understandable feedback.
- Save and restore persistent state where applicable.
- Be testable without manually editing hidden runtime data.
- Avoid breaking the existing Starter Assets scene.

## 22. Open design decisions

The following decisions should be resolved with the project owner before detailed balancing:
1. What is the setting and tone: cozy/relaxing, realistic, stylized, or a mix?
2. Does the game use in-game days, continuous time or another growth clock?
3. Are seasons and weather part of the core game?
4. Is the farm a fixed map or expandable land?
5. Is there livestock, or is the first version crop-focused?
6. Is the game single-player?
7. How are goods sold: direct shipping, shop, market stall or NPC orders?
8. How deep should processing chains become?
9. What should pests and weeds do mechanically?
10. What is the intended balance between relaxing play and management challenge?
