# T's Core

> **This mod is primarily intended for other mods.**
> Most players only need to install it when it is required by another mod.

A shared library and framework for Stardew Valley SMAPI mods, with support for both PC and Android.

It provides reusable APIs, Content Patcher integration, custom actions, data-driven systems, migration support, and development tools that other mods can use to improve compatibility and reduce duplicated code.

T's Core also includes optional convenience features for players, including a customizable Shortcut Panel for quick access to frequently used functions, key inputs, and mod settings directly from the game screen.

---

> [!IMPORTANT]
> **🚧 Work in Progress**
>
> The documentation and guides are currently being written and expanded. Additional examples, API references, and tutorials will be added over time.

---

## ✨ Features

- Customizable Shortcut Panel with optional free positioning and CJB Cheats Menu warp shortcuts for quick access to frequently used functions, key inputs, and mod settings
  - Supports mouse controls on PC and touch-friendly controls on Android
  - Register and execute SMAPI console commands directly from the panel
- Android support, including Android-specific controls and an in-game SMAPI console
- Terrain Features management menu (Reset, Clear, and Generate) with selectable targets and map scope
  - Content Pack GMCM operation buttons with multiple locations and targets, confirmation, and localized location names
- Relationship services and support for third-party marriage APIs
- Location tracking and location-related services
- Warp Actions and reusable Warp Providers
  - Event-ending warp actions with screen and music transition handling
  - Optional StopMusic during normal warp transitions
  - Festival admission checks before warp effects, and safe transition handling when an event starts at the destination
  - Tile property-based warp destinations using `TsCoreWarpPoint`
  - Instant touch-triggered warp actions with the `TsCoreInstantTouchWarp` map property
- Post Renovation Patch system for applying map patches after FarmHouse renovations and other runtime map changes
- Custom Map Properties for additional location behavior
  - Timed exits with optional dialogue and sound
  - Greenhouse-compatible custom locations with configurable fruit tree floor types, including `All`
  - Secret Woods visual effects and music for custom maps
  - Mounted warps into indoor maps and customizable water surface colors
  - Looping map music with rain option; indoor and tile-specific footsteps; player-following lights; tile-specific water colors; placement exceptions and debris sinking prevention
  - Dynamic map music switching based on the game's location-specific music conditions (`TsCoreDynamicMusic`)
  - Transfer Chests for scheduled deliveries to a farmhouse
  - Seasonal terrain visuals independent of greenhouse growing conditions
  - Fruit tree growth checks that can ignore debris, and per-map fruit tree ground textures
  - FarmHouse-style ambient lighting for custom locations
  - Out-of-bounds foreground masking using `TsCoreOutOfBoundsMask`
- Location-specific tilesheet texture overrides (`TsCore/MapTilesheetOverrides`)
- Building Services for adding custom settings and visual features to buildings, including HumanDoor touch entry, flooring-aware Draw Layers, building skin textures, and per-building animation timing
- BigCraftable Extension for adding custom interactions, collision sizes, placement conditions, textures, animations, effects, lights, and other optional behavior to BigCraftables
  - Texture culling compatibility with Ultra Smooth, including its updated rendering method in 2.9.22
- Additional Tile Actions and Game State Queries for custom gameplay behavior and conditions
- Dialogue System for creating data-driven dialogues with conditions, responses, actions, and dialogue chaining
  - Compact, portrait-free NPC dialogue pages with instant text display on PC, using `%TsCoreCompactDialogue%`
- Migration System for updating Building Type IDs and Furniture Item IDs stored in existing save data
- Custom Furniture (`TsCore/CustomFurniture`) with TV and fish tank customization, rotation and texture variants, previews, menu labels, descriptions, and per-tile interactions
  - Compatibility with PreciseFurniture placement and Weapons on Display furniture actions and held-item positioning
- Custom Fish Areas (`TsCore/CustomFishAreas`) for animated fish and decorations on normal and temporary event maps, with exclusions, shadows, distribution options, item conditions, and drawing layer control
- Quick Trash (default: Tab) to discard cursor-held items from the normal inventory menu
- Customizable Notification System and Notification Themes
- `tsCoreChangeMapTile` event command for temporary tile changes (including animated tiles), with automatic restoration after the event
- `TsCoreEventZoom` for temporary event-only game zoom and `TsCoreMoveActors` for simultaneous relative movement of event actors
- Content Patcher tokens and integration
  - `ModConfig` token to read other installed mods' configuration values (with Content Patcher ConfigSchema default fallback)
  - Extended Content Pack reload tools for development, including optional translation file reloading
  - Conditional GMCM field visibility based on installed mods
  - Visual Position Picker buttons for Content Pack GMCM settings, with `BeforeField` and `AfterField` placement
  - Position Picker touch controls on Android and return to the originating GMCM page after confirmation or cancellation
  - GMCM translations refreshed when the game language changes
- Custom Flooring (`TsCore/CustomFlooring`) with selectable texture variants, optional preview UI, random textures, animations, and sounds
- Custom Recipe Pages (`TsCore/CustomRecipePages`) for crafting/cooking recipes, including Better Crafting integration
- Custom Object spawning and additional drops (`TsCore/CustomObjectSpawns`, `TsCore/CustomObjectDrops`), with weighted choices, limits, and seasonal weeds
  - Daily or one-time spawning of breakable Objects, forage, mine-style barrels/crates, storage chests and treasure chests, with configurable contents and decorative layer handling
  - Configurable daily, weekly, seasonal or weekday resets, spawning on walkable water tiles, weighted treasure rewards, and unopened treasure chest lights
  - BigCraftable equipment and 2×2 resource clump spawning, with optional removal/explosion protection for equipment and chests
- `TsCoreTimeChanged` trigger for actions on in-game time changes
- Selective conversion of missing-location warnings to TRACE for intentionally retired Locations (`TsCore/IgnoreMissingLocationWarnings`)
- Ingredient-free crafting and cooking recipes with optional ingredient-section text or hiding
- Custom Data Assets for registering definitions through Content Patcher
- Mod Conflict Warnings for detecting incompatible installed mod combinations at startup
- Polyamory Sweet Rooms integration with configurable spouse room presets for supported mods
  - Supported Content Packs can add a button to their own GMCM which opens the Spouse Room Setup screen, with `BeforeField` and `AfterField` placement
  - The Spouse Room Setup screen returns to the originating GMCM page after saving or cancellation
- Compatibility and game-behavior fixes for FarmHouse warps, cellar restoration, Rain Totem location contexts, and custom spouse rooms
- Common utilities shared between T's Mods

---

## 📦 Installation

1. Install [SMAPI](https://www.nexusmods.com/stardewvalley/mods/2400).
2. Install [Content Patcher](https://www.nexusmods.com/stardewvalley/mods/1915).
3. Download the latest version of T's Core.
4. Extract it into your `Mods` folder.

> **Players:** You only need to install T's Core if another mod lists it as a requirement. T's Core supports both PC and Android.

---

## 🛠 For Mod Authors

If you want to integrate your mod with T's Core, please see the **[Modder Guide](docs/ModderGuide.md)**.

T's Core can be used from C# mods and Content Patcher mods depending on the feature. Many features can be configured directly through Content Patcher without writing C# code.

The Modder Guide covers:

- Relationship Services
- Location Services
- Warp Services, custom Warp Providers, tile property-based warp destinations, and Instant Touch Warp
- [Event Commands](docs/ModderGuide_EventCommands.md), including `tsCoreChangeMapTile`, event-ending warps, `TsCoreEventZoom`, and `TsCoreMoveActors`
- Post Renovation Patch system
- Map Properties, including [TsCoreDynamicMusic](docs/ModderGuide_MapProperties.md#tscoredynamicmusic)
- [Transfer Chests](docs/ModderGuide_TransferChests.md)
- [Map Tilesheet Overrides](docs/ModderGuide_MapTilesheetOverrides.md)
- Building Services and custom Building Providers
- BigCraftable Extension
- Custom Flooring
- Custom Recipe Pages
- [Custom Objects — Spawns and Drops](docs/ModderGuide_CustomObjects.md)
- [TsCoreTimeChanged](docs/ModderGuide_OtherFeatures.md#tscoretimechanged)
- [Ignore Missing Location Warnings](docs/ModderGuide_OtherFeatures.md#ignoremissinglocationwarnings)
- Ingredient-Free Recipes
- Dialogue System, including [TsCoreCompactDialogue](docs/ModderGuide_DialogueSystem.md#tscorecompactdialogue) for NPC dialogue
- [Custom Furniture](docs/ModderGuide_CustomFurniture.md), including TVs, fish tanks, and appearance variants
- [Custom Fish Areas](docs/ModderGuide_CustomFishAreas.md), including temporary event maps, exclusions, item conditions, shadow settings, and drawing layers
- [Migration System](docs/ModderGuide_MigrationSystem.md), including furniture and fish tank migration with contents
- Notification System and custom Notification Themes
- Content Patcher Integration and Tokens, including `ModConfig`
- Position Picker for visual coordinate selection from Content Pack GMCM settings
- Terrain Features management menu and Content Pack GMCM operation buttons
- Mod Conflict Warnings for detecting incompatible mod combinations
- Shortcut Panel configuration and CJB Cheats Menu warp shortcuts
- Polyamory Sweet Rooms spouse room presets
- Other Features, including custom Tile Actions and Game State Queries
- Debug and reload commands

T's Core provides custom Data Assets which allow Content Patcher packs to register Warp Providers, Building Providers, BigCraftable Extensions, Dialogues, Notification Themes, migration definitions, Post Renovation Patches, and Polyamory Sweet Rooms spouse room presets, as well as Mod Conflict Warnings, without writing C# code. Custom Object spawn/drop definitions and retired Location warning settings can also be registered through Content Patcher.
Custom fish area definitions can be registered through `TsCore/CustomFishAreas`. Location-specific tilesheet overrides use `TsCore/MapTilesheetOverrides`.

The BigCraftable Extension system can add configurable interactions, collision sizes, placement conditions, custom textures and animations, effects, lights, wobble effects, interaction conditions, required items, and other optional behavior to BigCraftables.

See the **[BigCraftable Extension Guide](docs/ModderGuide_BigCraftableExtension.md)** for details.

New in v2.2.2: [TsCoreDynamicMusic](docs/ModderGuide_MapProperties.md#tscoredynamicmusic) for in-place location music switching on time changes, and [TsCoreCompactDialogue](docs/ModderGuide_DialogueSystem.md#tscorecompactdialogue) for page-by-page compact NPC dialogue on PC (portrait-free, auto-sized, instant text).

New in v2.2.1: Updated [BigCraftable Extension](docs/ModderGuide_BigCraftableExtension.md#ultra-smooth-compatibility) texture culling compatibility for Ultra Smooth 2.9.22.

New in v2.2.0: [Warp Services](docs/ModderGuide_WarpServices.md#warp-festival-and-arrival-events) fixes for festival admission and destination events, preventing warp blackouts from remaining active when the game refuses or defers entry or starts a new event.

New in v2.1.8: [Transfer Chests](docs/ModderGuide_TransferChests.md), [Map Tilesheet Overrides](docs/ModderGuide_MapTilesheetOverrides.md), expanded [Map Properties](docs/ModderGuide_MapProperties.md), scheduled resets and weighted treasure rewards in [Custom Objects](docs/ModderGuide_CustomObjects.md), StopMusic in [Warp Services](docs/ModderGuide_WarpServices.md), console command shortcuts and the `tsRLD` reload alias.

New in v2.1.7: [Custom Fish Areas](docs/ModderGuide_CustomFishAreas.md#drawlayer) adds `DrawLayer` to draw aquatic scenery behind or in front of characters and event actors.

New in v2.1.6: [Custom Fish Areas](docs/ModderGuide_CustomFishAreas.md) for decorative aquatic environments; [Event Commands](docs/ModderGuide_EventCommands.md) for event-ending warps, temporary zoom, and moving multiple actors. [Custom Furniture](docs/ModderGuide_CustomFurniture.md) improves PreciseFurniture tile interaction and Weapons on Display compatibility.

New in v2.1.5: [Custom Objects](docs/ModderGuide_CustomObjects.md) adds BigCraftable equipment, large resource clumps and `PreventRemoval` protection; [Map Properties](docs/ModderGuide_MapProperties.md) adds fruit tree debris and ground texture settings; [Content Patcher Integration](docs/ModderGuide_ContentPatcherIntegration.md#i18n-cp-reload) adds translation reloading. Also fixed PreciseFurniture fish tank compatibility, normal warp fades, and the chat box position after loading a save at a zoom below 100%.

New in v2.1.4: Expanded [Custom Objects](docs/ModderGuide_CustomObjects.md) with forage, mine-style breakable barrels/crates, storage and treasure chests, one-time spawning, decorative layer exclusions, and optional end-of-day forage cleanup.

New in v2.1.3: Fixed [Position Picker](docs/ModderGuide_PositionPicker.md) buttons not responding correctly when multiple pickers are displayed on a GMCM page.

New in v2.1.2: [Custom Objects](docs/ModderGuide_CustomObjects.md) for daily breakable Object spawning and additional drops; [TsCoreTimeChanged](docs/ModderGuide_OtherFeatures.md#tscoretimechanged); [IgnoreMissingLocationWarnings](docs/ModderGuide_OtherFeatures.md#ignoremissinglocationwarnings); compatibility fixes for Mod Name Tooltip with Better Crafting, and PublicAccessTV.

New in v2.1.1: [Map Properties](docs/ModderGuide_MapProperties.md) for Secret Woods effects and music, mounted indoor warps, water colors, seasonal terrain visuals, and all-type fruit tree planting; [Terrain Features Management](docs/ModderGuide_TerrainFeatures.md) GMCM operation buttons with localized location names.

New in v2.1.0: Expanded [Custom Furniture](docs/ModderGuide_CustomFurniture.md) with fish tanks, independent texture variants, notifications, preview textures, menu icon fitting, labels, and configurable reset controls. [Migration System](docs/ModderGuide_MigrationSystem.md) supports multiple old IDs and fish tank contents.

New in v2.0.7: [Custom Furniture](docs/ModderGuide_CustomFurniture.md), furniture ID migration through [Migration System](docs/ModderGuide_MigrationSystem.md), and Quick Trash (Tab by default, configurable in GMCM; available only in the normal inventory menu).

New in v2.0.0: Instant Touch Warp ([Warp Services](docs/ModderGuide_WarpServices.md)), the [tsCoreChangeMapTile event command](docs/ModderGuide_EventCommands.md), and the [ModConfig token](docs/ModderGuide_ContentPatcherIntegration.md).

New in v1.9.9: [Custom Flooring](docs/ModderGuide_CustomFlooring.md), [Custom Recipe Pages](docs/ModderGuide_CustomRecipePages.md), and [Ingredient-Free Recipes](docs/ModderGuide_IngredientFreeRecipes.md). Each has a separate setup guide for Content Patcher authors.

The Dialogue System can create custom map dialogues with conditions, player responses, Trigger Actions, dialogue chaining, automatic closing, and Audio Cues.

See the **[Dialogue System Guide](docs/ModderGuide_DialogueSystem.md)** for details.

Custom Map Properties can also add location-specific behavior without C# code, including Timed Exit properties, greenhouse-compatible custom locations through `TsCoreGreenhouse`, FarmHouse-style ambient lighting through `TsCoreAmbientLight`, and the `TsCoreOutOfBoundsMask` foreground mask.

See the **[Map Properties Guide](docs/ModderGuide_MapProperties.md)** for details.

Warp Services also support tile property-based destinations using `TsCoreWarpPoint`, allowing warp destinations to be located by a custom key instead of relying on fixed coordinates.

The Post Renovation Patch system allows map patches to be applied after FarmHouse renovations and other runtime map changes, for cases where normal Content Patcher map edits would otherwise be overwritten.

Supported mods can also provide spouse room presets for Polyamory Sweet Rooms, allowing players to configure character assignments through T's Core. Content Packs can optionally add a button to their own GMCM through `TsCore/PsrRoomPresetButtons` to open the same setup screen.

Additional Content Patcher integration features include extended Content Pack reloading for development and conditional GMCM field visibility based on installed mods.

See the **[Content Patcher Integration Guide](docs/ModderGuide_ContentPatcherIntegration.md)** for details.

Content Packs can also register visual coordinate pickers through `TsCore/PositionPickers`. These add a GMCM button which lets the player choose X/Y coordinates directly on the target map.

See the **[Position Picker Guide](docs/ModderGuide_PositionPicker.md)** for details.

The **Terrain Features** menu provides Reset, Clear, and Generate operations for selected terrain features and objects. Open it using the configurable key (default `L`) or the Shortcut Panel.

Content Packs can register their own GMCM operation buttons through `TsCore/TerrainFeaturesButtons`, independently of the player menu keybind or Shortcut Panel.

See the **[Terrain Features Guide](docs/ModderGuide_TerrainFeatures.md)** for details.

Content Packs can register incompatible mod groups using `TsCore/ModConflictWarnings`, with warnings in the SMAPI console and on the title screen.

See the **[Mod Conflict Warnings Guide](docs/ModderGuide_ModConflictWarnings.md)** for details.

For the movable Shortcut Panel, CJB Cheats Menu warp shortcuts, icon customization, and Symbol Color settings, see the **[Shortcut Panel Guide](docs/ModderGuide_ShortcutPanel.md)**.

T's Core also provides additional Tile Actions and Game State Queries, including custom sleeping actions and location category checks.

T's Core also includes several internal compatibility and game-behavior fixes used by T's Mods, including fixes for custom FarmHouse warp destinations (including passable Buildings-layer tiles and warp-point detection after loading saves from custom locations), cellar restoration after map rebuilds, Rain Totem location contexts, custom tiles near spouse rooms, and day/night window behavior in custom spouse rooms.

See the **[Other Features Guide](docs/ModderGuide_OtherFeatures.md)** for details.

---

## 💬 Feedback & Bug Reports

Suggestions, feedback, and feature requests can be posted on the **[Nexus Mods Posts page](https://www.nexusmods.com/stardewvalley/mods/50043?tab=posts)**.

Bug reports can be submitted on the **[Nexus Mods Bugs page](https://www.nexusmods.com/stardewvalley/mods/50043?tab=bugs)**.

When reporting a bug, please include:

- SMAPI log
- T's Core version
- Stardew Valley version
- Steps to reproduce the issue

---

## 🔗 Links

- [Nexus Mods - T's Core](https://www.nexusmods.com/stardewvalley/mods/50043)
- [All Mods by Tikamin557](https://www.nexusmods.com/profile/tikamin557/mods)


### Decoratable Cellar (v2.0.2) and Initial Casks (v2.0.3)

T's Core can enable wallpaper and flooring customization in Cellar locations, including additional material sets. See the [Decoratable Cellar Guide](docs/ModderGuide_DecoratableCellar.md).

From v2.0.3, the `TsCoreInitialCasks` map property also controls initial cask and cask-filled chest placement in Cellars. See the [Map Properties Guide](docs/ModderGuide_MapProperties.md#initial-casks-v203).

## New in v2.0.6

- Shortcut Panel icons can now be customized through Content Patcher using `Load` or `EditImage` (22 built-in icon assets).
- Added a Symbol Color setting in GMCM to make arrows and move handles visible on dark UI themes while preserving normal text colors.

See the [Shortcut Panel Guide](docs/ModderGuide_ShortcutPanel.md) for details.

## New in v2.0.5

- `TsCoreAlwaysFront` layers now render in front of players, but behind overlapping mature fruit-tree canopies and farm buildings.
- Fixed split-screen warp issues, improved normal warp transitions, and fixed a map-loading exception.

See the [Map Properties Guide](docs/ModderGuide_MapProperties.md) for details.

## New in v2.0.4

- Decoratable Greenhouse: wallpaper and flooring customization using `TsCoreDecoratableGreenhouse`.
- Greenhouse fruit trees: `None` support in `TsCoreGreenhouse`, rectangular `TsCoreNoFruitTree` exclusions, and `TsCoreFruitTreeGround` ground graphic control.
- Multiple `TsCoreAlwaysFront` map layers with numeric suffixes.
- Shortcut Panel is disabled by default for new installations (existing saved settings are preserved).

See the [Map Properties Guide](docs/ModderGuide_MapProperties.md) and [Shortcut Panel Guide](docs/ModderGuide_ShortcutPanel.md).
