# T's Core Modder Guide

Welcome to the T's Core developer documentation.

T's Core is a shared library and framework for Stardew Valley SMAPI mods. It provides reusable APIs, Content Patcher integration, custom actions, data-driven systems, migration support, and development tools to simplify mod development and improve compatibility between mods.

---

## 📚 Table of Contents

- [Getting Started](#-getting-started)
- [Using T's Core from C#](#-using-ts-core-from-c)
- [Available Systems](#-available-systems)
- [Using T's Core with Content Patcher](#-using-ts-core-with-content-patcher)
- [Debug Commands](#-debug-commands)
- [API Stability](#-api-stability)
- [Detailed Documentation](#-detailed-documentation)

← [Back to README](../README.md)

---

# 🚀 Getting Started

## Installing T's Core

Add T's Core as a dependency in your `manifest.json`.

```json
"Dependencies": [
  {
    "UniqueID": "Tikamin557.TsCore",
    "IsRequired": true
  }
]
```

If your mod can run without T's Core, use:

```json
"IsRequired": false
```

instead.

---

# 💻 Using T's Core from C#

T's Core can be used by SMAPI C# mods through its documented public APIs.

C# mods can also register their own actions with the T's Core Shortcut Panel, allowing players to access those functions directly from the in-game panel.

> **Important**
>
> Do not rely on internal classes, internal fields, or undocumented behavior.
> Internal implementations may change without notice.

---

# 🧩 Available Systems

T's Core currently provides the following systems.

| System | Description |
|---------|-------------|
| Relationship Services | Provides relationship and partner information, including support for compatible marriage mods. |
| Location Services | Provides player location information and related features. |
| Warp Services | Provides Warp Actions and reusable Warp Providers. |
| Event Commands | Temporary tile changes, event-ending warp actions, event-only zoom, and simultaneous actor movement. |
| Map Properties | Custom location behavior, including dynamic music, music loops, footsteps, player lights, water colors and placement controls. |
| Transfer Chests | Scheduled cargo delivery to a farmhouse. |
| Map Tilesheet Overrides | Location-specific tilesheet image replacement. |
| Building Services | Adds custom settings and visual features to buildings. |
| BigCraftable Extension | BigCraftable Extensions registered through `TsCore/BigCraftableExtension` can add configurable interactions, collision sizes, placement conditions, textures, animations, effects, lights, and other optional behavior to BigCraftables. |
| Decoratable Cellar | Wallpaper and flooring customization for Cellar locations using map and tile properties. |
| Custom Flooring | Configurable flooring variants, textures, previews, sounds, and randomization through `TsCore/CustomFlooring`. |
| Custom Recipe Pages | Dedicated crafting/cooking recipe pages through `TsCore/CustomRecipePages`, with Better Crafting support. |
| Custom Objects | Daily or one-time spawning of breakable Objects, forage, barrels/crates, storage and treasure chests, BigCraftable equipment and large resource clumps through `TsCore/CustomObjectSpawns`, with scheduled resets, water spawning and weighted treasure rewards, and extra drops for supported breakable Objects through `TsCore/CustomObjectDrops`. |
| Ignore Missing Location Warnings | Changes explicitly registered retired Location warnings to TRACE. |
| Custom Triggers | `TsCoreTimeChanged` for time-change Trigger Actions. |
| Ingredient-Free Recipes | Crafting/cooking recipes without ingredients, with configurable ingredient-area presentation. |
| Dialogue System | Adds data-driven custom dialogues with conditions, responses, actions, dialogue chaining, and a separate compact NPC dialogue presentation tag. |
| Custom Furniture | Extends `Data/Furniture` through `TsCore/CustomFurniture` with TV and fish tank features, rotation and texture variants, previews, menu labels, descriptions, and tile interactions. |
| Custom Fish Areas | `TsCore/CustomFishAreas` renders fish and aquarium decorations on normal and temporary event maps without placing furniture, with optional drawing layer control (v2.1.7). |
| Migration System | Migrates Building Type IDs and Furniture Item IDs, including fish tanks with contents. |
| Notification System | Provides customizable on-screen notifications and Notification Themes. |
| Content Patcher Integration | Provides additional Content Patcher development and configuration features. |
| Position Picker | Lets Content Packs add GMCM buttons for selecting X/Y coordinates directly on a map. |
| Terrain Features Management | Player menu and Content Pack GMCM buttons for Reset, Clear, and Generate operations on selected locations and features. |
| Mod Conflict Warnings | Detects incompatible combinations of loaded mods and displays startup warnings. |
| Post Renovation Patch | Applies data-driven map patches after FarmHouse renovations and other runtime FarmHouse layout changes. |
| Polyamory Sweet Rooms Integration | Allows supported Farmhouse mods to provide configurable spouse room presets for Polyamory Sweet Rooms. |
| Other Features | Provides additional Tile Actions and Game State Queries, including custom sleeping actions and location category checks. |
| Content Patcher Tokens | Provides custom tokens for use with Content Patcher. |
| Shortcut Panel | Provides a customizable in-game shortcut panel, optional free positioning, CJB Cheats Menu warp shortcuts, customizable icon assets, console command shortcuts, a symbol color setting, and a public API for C# mods. |
| Shared Utilities | Provides common functionality shared between T's Mods. |

See the [Detailed Documentation](#-detailed-documentation) section for individual guides.

---

New in v2.0.0: [Instant Touch Warp](ModderGuide_WarpServices.md), the [ModConfig token](ModderGuide_ContentPatcherIntegration.md), and the [tsCoreChangeMapTile event command](ModderGuide_EventCommands.md).

# 📦 Using T's Core with Content Patcher

Many T's Core features can be used directly from Content Patcher without writing C# code.

Content Patcher Content Packs can use T's Core custom actions, Game State Queries, map properties, integrations, and custom Data Assets.

Custom definitions can be registered for:

- Building Providers
- Warp Providers
- Notification Themes
- Migration definitions
- BigCraftable Extensions
- Custom Flooring definitions
- Custom Recipe Pages definitions
- Custom Object spawn and drop definitions (`TsCore/CustomObjectSpawns`, `TsCore/CustomObjectDrops`)
- Custom Fish Area definitions (`TsCore/CustomFishAreas`)
- Map tilesheet override definitions (`TsCore/MapTilesheetOverrides`)
- Retired Location warning definitions (`TsCore/IgnoreMissingLocationWarnings`)
- Ingredient-free recipe markers in crafting/cooking data
- Dialogues
- Post Renovation Patches
- Polyamory Sweet Rooms spouse room presets
- Position Picker definitions
- Mod Conflict Warning definitions
- Polyamory Sweet Rooms GMCM buttons
- Terrain Features management GMCM buttons (`TsCore/TerrainFeaturesButtons`)

BigCraftable Extensions registered through `TsCore/BigCraftableExtension` can add configurable interactions, collision sizes, textures, animations, effects, lights, and other optional behavior to BigCraftables.

Dialogues registered through `TsCore/Dialogues` can be displayed from map Tile Actions and Touch Actions using `TsCoreDialogue`.

`TsCoreTimeChanged` can be used in `Data/TriggerActions` to run actions whenever the in-game time changes. See [Other Features](ModderGuide_OtherFeatures.md#tscoretimechanged).

T's Core also provides custom Tile Actions and Game State Queries for additional gameplay behavior and conditions. These smaller features are documented in the **[Other Features Guide](ModderGuide_OtherFeatures.md)**.

T's Core also provides additional Content Patcher features such as custom tokens, extended Content Pack reloading for development, conditional GMCM field visibility based on installed mods, and visual Position Picker buttons for X/Y settings.

Each system has its own setup and available options. See the corresponding guide in the [Detailed Documentation](#-detailed-documentation) section for details and examples.

---

# 🛠 Debug Commands

T's Core provides several commands for inspecting and testing its systems during development.

## Token Commands

| Command | Description |
|---------|-------------|
| `tscore_tokens` | Prints all available token values. |
| `tscore_tokens_relationship` | Prints relationship-related tokens. |
| `tscore_tokens_location` | Prints location-related tokens. |

## Debug Commands

| Command | Description |
|---------|-------------|
| `tscore_debug_warp` | Prints all registered Warp Providers. |
| `tscore_debug_buildings` | Prints all registered Building Providers. |
| `tscore_debug_buildings <ID>` | Prints detailed information for the specified Building Provider. |
| `tscore_debug_farmbuildings` | Prints buildings currently placed on the main farm. |
| `tscore_debug_dialogue` | Prints all registered Dialogues. |
| `tscore_debug_dialogue <ID>` | Displays the specified Dialogue for testing. |
| `tscore_debug_notification_themes` | Prints all available Notification Themes. |
| `tscore_debug_notification <ID>` | Displays a test notification. |
| `tscore_debug_notification_trigger` | Tests notification Trigger Actions. |

## Content Patcher Reload

```text
tscore_cp_reload <ContentPackId>
```

This development command reloads the specified Content Patcher Content Pack and refreshes supported Content Patcher data without restarting the game.

This includes support for changes to T's Core custom Data Assets, ConfigSchema, Config Tokens, GMCM settings, and DynamicTokens.

Starting in v2.1.5, `tscore_i18n_cp_reload <ContentPackId>` also reloads translation files.

Starting in v2.1.8, `tsRLD <ContentPackId>` is an equivalent shorter alias.

For details, see the **[Content Patcher Integration Guide](ModderGuide_ContentPatcherIntegration.md)**.

---

# 🔒 API Stability

T's Core is under active development.

Public APIs and documented features are intended to remain compatible whenever possible, but new functionality and optional properties may be added over time.

When developing against T's Core:

- Use documented public APIs.
- Avoid relying on internal implementations.
- Keep your required T's Core version up to date.
- Test your mod after updating T's Core.

---

# 📖 Detailed Documentation

For detailed setup, properties, examples, and usage instructions, see the individual guides:

- [Relationship Services](ModderGuide_RelationshipServices.md)
- [Location Services](ModderGuide_LocationServices.md)
- [Event Commands](ModderGuide_EventCommands.md)
- [Warp Services](ModderGuide_WarpServices.md)
- [Map Properties](ModderGuide_MapProperties.md)
  - [TsCoreDynamicMusic](ModderGuide_MapProperties.md#tscoredynamicmusic)
- [Transfer Chests](ModderGuide_TransferChests.md)
- [Map Tilesheet Overrides](ModderGuide_MapTilesheetOverrides.md)
- [Building Services](ModderGuide_BuildingServices.md)
- [BigCraftable Extension](ModderGuide_BigCraftableExtension.md)
- [Decoratable Cellar](ModderGuide_DecoratableCellar.md)
- [Initial Casks (Map Properties)](ModderGuide_MapProperties.md#initial-casks-v203)
- [Custom Flooring](ModderGuide_CustomFlooring.md)
- [Custom Recipe Pages](ModderGuide_CustomRecipePages.md)
- [Custom Objects — Spawns and Drops](ModderGuide_CustomObjects.md)
- [TsCoreTimeChanged](ModderGuide_OtherFeatures.md#tscoretimechanged)
- [Ignore Missing Location Warnings](ModderGuide_OtherFeatures.md#ignoremissinglocationwarnings)
- [Ingredient-Free Recipes](ModderGuide_IngredientFreeRecipes.md)
- [Dialogue System](ModderGuide_DialogueSystem.md)
  - [TsCoreCompactDialogue](ModderGuide_DialogueSystem.md#tscorecompactdialogue)
- [Custom Furniture](ModderGuide_CustomFurniture.md)
- [Custom Fish Areas](ModderGuide_CustomFishAreas.md)
- [Migration System](ModderGuide_MigrationSystem.md)
- [Notification System](ModderGuide_NotificationSystem.md)
- [Content Patcher Integration](ModderGuide_ContentPatcherIntegration.md)
- [Position Picker](ModderGuide_PositionPicker.md)
- [Terrain Features Management](ModderGuide_TerrainFeatures.md)
- [Mod Conflict Warnings](ModderGuide_ModConflictWarnings.md)
- [Shortcut Panel](ModderGuide_ShortcutPanel.md)
- [Post Renovation Patch](ModderGuide_PostRenovationPatch.md)
- [Polyamory Sweet Rooms Integration](ModderGuide_PolyamorySweetRoomsIntegration.md)
- [Other Features](ModderGuide_OtherFeatures.md)

← [Back to README](../README.md)

## What changed in v2.0.7

- Added [Custom Furniture](ModderGuide_CustomFurniture.md) (`TsCore/CustomFurniture`) with TV screen areas, fit modes, rotation variants, descriptions, and per-tile interactions.
- Extended [Migration System](ModderGuide_MigrationSystem.md#furniture-migration-v207) with Furniture Item ID migrations.
- Added Quick Trash for cursor-held items in the normal inventory menu (default: Tab; configurable in GMCM).
- Fixed multiplayer guest save/load errors related to BigCraftable sleep persistence.

## What changed in v2.0.6

- Shortcut Panel: exposes 22 built-in icon assets for customization through Content Patcher `Load` and `EditImage`.
- Added the GMCM Symbol Color option for dark UI themes without overriding normal text colors.

See [Shortcut Panel](ModderGuide_ShortcutPanel.md) for details.

## What changed in v2.0.5

- `TsCoreAlwaysFront`: draws in front of players, but behind overlapping mature fruit-tree canopies and farm buildings.
- Fixed split-screen warp issues, improved normal warp transitions, and fixed a map-loading exception.

See [Map Properties](ModderGuide_MapProperties.md) for details.

## What changed in v2.0.4

- `TsCoreDecoratableGreenhouse`: greenhouse wallpaper and flooring customization
- `TsCoreGreenhouse`: support for `None` (Back tiles without a `Type`)
- `TsCoreNoFruitTree`: rectangular fruit-tree planting exclusions
- `TsCoreFruitTreeGround`: fruit-tree ground graphic control
- `TsCoreAlwaysFront`: multiple numbered layers
- Shortcut Panel: disabled by default on new installations

See [Map Properties](ModderGuide_MapProperties.md) and [Shortcut Panel](ModderGuide_ShortcutPanel.md) for details.

## What changed in v2.1.0

- [Custom Furniture](ModderGuide_CustomFurniture.md): fish tanks, texture variants, notifications, preview textures, FitInMenu, MenuLabel, reset controls, and wider descriptions.
- [Migration System](ModderGuide_MigrationSystem.md): comma-separated old IDs and fish tank migration with contents.
- Fixed furniture variant copying, Better Crafting recipe page buttons within the game menu, and wallpaper/flooring restoration when loading directly inside a decoratable greenhouse or cellar.

## What changed in v2.1.1

- [Map Properties](ModderGuide_MapProperties.md): added `TsCoreSecretWoodsEffects` (visual effects), `TsCoreSecretWoodsMusic` (music), `TsCoreAllowHorseWarp` (mounted indoor warps), `TsCoreWaterColor` (wave color and opacity), and `TsCoreSeasonalTerrainFeatures` (seasonal terrain visuals without changing growing conditions).
- `TsCoreGreenhouse` now accepts `All` to allow every ground tile type for fruit tree planting.
- [Terrain Features Management](ModderGuide_TerrainFeatures.md): `TsCore/TerrainFeaturesButtons` adds Content Pack GMCM buttons for multiple locations and targets, with confirmation and localized location display names.

## What changed in v2.1.2

- Added [Custom Objects — Spawns and Drops](ModderGuide_CustomObjects.md): `TsCore/CustomObjectSpawns` for daily spawning of breakable Objects with weighted amounts, areas, tile types and limits; `TsCore/CustomObjectDrops` for weighted extra item drops on destruction. Both use supported individual and group names; seasonal weeds are supported.
- Added [TsCoreTimeChanged](ModderGuide_OtherFeatures.md#tscoretimechanged), a custom trigger for in-game time changes.
- Added [IgnoreMissingLocationWarnings](ModderGuide_OtherFeatures.md#ignoremissinglocationwarnings), changing explicitly registered retired Location warnings to TRACE without altering save-loading behavior.
- Fixed the load-order-dependent Mod Name Tooltip and Better Crafting tooltip patch conflict, and the missing PublicAccessTV channels issue. See [Compatibility and Game Fixes](ModderGuide_OtherFeatures.md#compatibility-and-game-fixes).

## What changed in v2.1.3

- [Position Picker](ModderGuide_PositionPicker.md): fixed unresponsive buttons when multiple pickers are displayed on a GMCM page. Each button now tracks its own click area and definition, excluding clipped portions outside the scrollable view.

## What changed in v2.1.4

- [Custom Objects — Spawns and Drops](ModderGuide_CustomObjects.md): expanded `TsCore/CustomObjectSpawns` with forage, breakable barrels/crates, storage chests and treasure chests with predefined contents.
- Added `ForageItemId`, `RemoveForageAtDayEnd`, and `IgnoreFrontLayers`.
- Added `ContainerDrops` for barrel/crate contents, `ChestContents` for chest contents, and `CanBreakAfterOpen` for optional treasure chest destruction after claiming the reward.
- Added `SpawnOnce` for one-time spawning per definition.

## What changed in v2.1.5

- [Custom Objects](ModderGuide_CustomObjects.md): added BigCraftable equipment and large resource clump spawning (`Boulder`, `Stump`, `HollowLog`, `Meteorite`), plus `PreventRemoval` protection and synchronization for existing equipment and chests.
- [Map Properties](ModderGuide_MapProperties.md): added `TsCoreFruitTreeIgnoreDebris` to ignore weeds, stones and twigs during fruit tree growth checks, and `TsCoreFruitTreeGroundTexture` to customize the ground texture.
- [Content Patcher Integration](ModderGuide_ContentPatcherIntegration.md#i18n-cp-reload): added the `tscore_i18n_cp_reload` command to reload translation files as well as the Content Pack.
- [Custom Furniture](ModderGuide_CustomFurniture.md): fixed fish tank `FishArea` compatibility with PreciseFurniture's pixel-level movement.
- [Warp Services](ModderGuide_WarpServices.md): normal warps with zero blackout duration now use the vanilla fade.
- [Other Features](ModderGuide_OtherFeatures.md#compatibility-and-game-fixes): fixed the chat box position when loading a save below 100% game zoom.

## What changed in v2.1.6

- [Event Commands](ModderGuide_EventCommands.md): `end TsCoreWarp`, `end TsCoreMagicWarp`, and `end TsCoreMagicWarp_Simple` support normal completion and event skipping, with blackout and destination music transitions.
- Added `TsCoreEventZoom` for temporary event-only zoom and `TsCoreMoveActors` for simultaneous relative movement of existing event actors.
- Added [Custom Fish Areas](ModderGuide_CustomFishAreas.md) (`TsCore/CustomFishAreas`) for normal and temporary event maps, including tile-based regions, exclusions, individual item conditions, distribution of bottom-dwelling creatures and decorations, shadow modes, and shadow areas.
- [Custom Furniture](ModderGuide_CustomFurniture.md): fixed tile Action and Interaction detection with PreciseFurniture and improved custom furniture Action and Table/ItemOffset compatibility with Weapons on Display.

## What changed in v2.1.7

- [Custom Fish Areas](ModderGuide_CustomFishAreas.md#drawlayer): added `DrawLayer` to control whether each area is drawn behind or in front of characters and event actors, while preserving the previous drawing order by default.

## What changed in v2.1.8

- [Transfer Chests](ModderGuide_TransferChests.md): scheduled item delivery to a farmhouse, receiving chests and Lost and Found fallback.
- [Map Tilesheet Overrides](ModderGuide_MapTilesheetOverrides.md): location-specific tilesheet textures.
- [Map Properties](ModderGuide_MapProperties.md): looping music with rain option, indoor and custom tile footsteps, following player lights, tile water colors, NoFurniture exceptions and debris sinking prevention.
- [Custom Objects](ModderGuide_CustomObjects.md): scheduled resets, walkable water spawning, weighted treasure rewards and unopened lights.
- [Warp Services](ModderGuide_WarpServices.md): optional `StopMusic` suffix.
- [Shortcut Panel](ModderGuide_ShortcutPanel.md): console command shortcuts and a customizable icon.
- [Content Patcher Integration](ModderGuide_ContentPatcherIntegration.md#i18n-cp-reload): `tsRLD` alias for translation and pack reloading.

Use `"MinimumVersion": "2.1.8"` in the T's Core dependency of Content Packs using these features.

## What changed in v2.2.0

- [Warp Services](ModderGuide_WarpServices.md#warp-festival-and-arrival-events): cancel warps to festival locations before admission opens, prior to starting warp effects; release warp blackout when the game denies or defers a warp or a destination event begins. No new action arguments are required.

## What changed in v2.2.1

- [BigCraftable Extension](ModderGuide_BigCraftableExtension.md#ultra-smooth-compatibility): updated texture culling compatibility for Ultra Smooth 2.9.22 while retaining legacy support.

## What changed in v2.2.2

- [TsCoreDynamicMusic](ModderGuide_MapProperties.md#tscoredynamicmusic): new map property for reevaluating location-specific background music on in-game time changes without reentering the map.
- [TsCoreCompactDialogue](ModderGuide_DialogueSystem.md#tscorecompactdialogue): new NPC dialogue tag for compact, portrait-free Message-style pages with instant text display on PC. Normal and compact pages can be combined in a single conversation.

Content Packs using either new feature should specify T's Core v2.2.2 or later in their dependency:

```json
{
  "UniqueID": "Tikamin557.TsCore",
  "MinimumVersion": "2.2.2",
  "IsRequired": true
}
```
