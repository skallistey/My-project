# Project Localization Standard

## Required rule

Every new player-facing text must be created in all three supported languages at the same time:
- RU — Russian (the user's source language for requests);
- UK — Ukrainian;
- EN — English.

The user may describe requested content in Russian. When implementing it on the `ai-development` branch, add all three translations in the same change. A separate translation request should not be necessary.

This applies to item, plant, animal, building and resource names/descriptions; quest titles, descriptions, objectives, stages and notifications; NPC dialogue and answer choices; hints and tutorials; UI labels, buttons, settings and system messages; recipes, production and all future player-facing text.

## Keys and game data

- Give each text a stable unique key, for example `QUEST_FIRST_HARVEST_TITLE`.
- A key is a technical identifier, never a display name.
- Game logic and save data use stable entity IDs and localization keys, never translated display strings.
- Never expose raw keys such as `QUEST_FIRST_HARVEST_TITLE` to players.
- A key must keep the same meaning in every language. Do not reuse a key for a different meaning.
- Use format arguments `{0}`, `{1}`, etc. for dynamic values. Translations may reorder arguments to preserve natural grammar.

C# example:

```csharp
string title = LocalizationManager.Get("QUEST_FIRST_HARVEST_TITLE");
string progress = LocalizationManager.Get("QUEST_PROGRESS", current, total);
```

## File structure

The existing language tables remain the base tables:
- `Assets/Game/Resources/Localization/ru.json`
- `Assets/Game/Resources/Localization/uk.json`
- `Assets/Game/Resources/Localization/en.json`

Additional domain tables are stored by language:
- `Localization/ru/Quests.json`, `Dialogues.json`, `Items.json`, `Plants.json`
- matching files under `Localization/uk/` and `Localization/en/`

Each additional file uses the same `language` and `entries` JSON structure as the base tables. The base table loads first, followed by the language's domain tables. Keys must not be duplicated across files for the same language.

## Workflow for every new feature

1. Define stable entity IDs and localization keys.
2. Add Russian, Ukrainian and English values in the same change.
3. Use `LocalizationManager.Get(...)` for UI and gameplay messages instead of hard-coded display strings.
4. Pass dynamic values as arguments to `LocalizationManager.Get(key, ...)`.
5. Check that all three languages contain the same keys and parameter sets.
6. Never store translated display text as an entity, item or quest identifier.

## Missing translations

A missing key produces a Unity Console warning and a readable fallback phrase in the active language. A raw technical key must never be shown to the player. The fallback is a development safeguard, not a substitute for completing all three translations.

## Language selection

Supported language codes are `ru`, `uk` and `en`. Language preference is a user setting, not save-slot game progress. Game data must remain independent of the selected language.
