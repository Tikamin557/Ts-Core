# 📖 Modder Guide

This guide explains how to use the public features provided by **T's Core** in Content Patcher.

<a id="top"></a>

## Guide Index

- 📄 [Relationship Services](ModderGuide_RelationshipServices.md)
- 📄 [Location Services](ModderGuide_LocationServices.md)
- 📄 [Warp Services](ModderGuide_WarpServices.md)
- 📄 [Map Properties](ModderGuide_MapProperties.md)
- 📄 [Building Services](ModderGuide_BuildingServices.md)
- 📄 [BigCraftable Extension](ModderGuide_BigCraftableExtension.md)
- 📄 [Custom Objects](ModderGuide_CustomObjects.md)
- 📄 [Dialogue System](ModderGuide_DialogueSystem.md)
- 📄 [Migration System](ModderGuide_MigrationSystem.md)
- 📄 [Notification System](ModderGuide_NotificationSystem.md)
- 📄 [Content Patcher Integration](ModderGuide_ContentPatcherIntegration.md)
- 📄 [Position Picker](ModderGuide_PositionPicker.md)
- ✅ **Other Features** *(Current Page)*

← [Back to README](../README.md)

← [Back to Modder Guide](ModderGuide.md)

---

# Other Features

This page covers additional T's Core features which don't currently require a separate guide.

These features can be used by Content Patcher packs without requiring custom C# code.

---

## Contents

- [Tile Actions](#tile-actions)
  - [TsCore_Sleep](#tscore_sleep)
  - [TsCore_Sleep Remove](#tscore_sleep-remove)
- [Game State Queries](#game-state-queries)
  - [TsCore_LOCATION_CATEGORY](#tscore_location_category)
- [TsCoreTimeChanged](#tscoretimechanged)
- [IgnoreMissingLocationWarnings](#ignoremissinglocationwarnings)
- [Compatibility and Game Fixes](#compatibility-and-game-fixes)
- [Notes](#notes)

---

# Tile Actions

T's Core provides custom Tile Actions which can be used anywhere Stardew Valley Tile Actions are supported.

They can also be used with the `TileAction` property of T's Core BigCraftable Extension.

---

## TsCore_Sleep

`TsCore_Sleep` allows the player to use the target Big Craftable as a sleeping location.

Example with BigCraftable Extension:

```json
{
    "TileAction": "TsCore_Sleep"
}
```

When the player interacts with the Big Craftable, T's Core performs the normal sleep checks and displays the sleep confirmation dialogue.

If the player chooses to sleep, the current location is used as a temporary sleeping location for that night.

In addition, T's Core remembers the sleeping location for future pass-outs.

This sleeping location is preserved when the game is saved and reloaded.

For example:

```text
Sleep using TsCore_Sleep
        ↓
Wake up at that location
        ↓
Later pass out outside at 2:00 AM
        ↓
Wake up at the previously used TsCore_Sleep location
```

The saved sleeping location identifies the Big Craftable using:

```text
Location
    +
Anchor position
    +
Big Craftable type
```

The Big Craftable type is identified by its Qualified Item ID.

If the Big Craftable is removed or moved to another position, the saved position is no longer considered a valid sleeping location.

If the same type of Big Craftable is later placed again at the same position, the sleeping location becomes valid again.

Using `TsCore_Sleep` at another Big Craftable replaces the previously remembered T's Core sleeping location.

> **Note:** Stardew Valley's normal restrictions for determining whether a location can be used as a wake-up location still apply.

---

## TsCore_Sleep Remove

`TsCore_Sleep Remove` works similarly to `TsCore_Sleep`, but is intended for disposable or single-use sleeping objects.

Example:

```json
{
    "TileAction": "TsCore_Sleep Remove"
}
```

The player can interact with the Big Craftable and sleep there normally.

After sleeping, the Big Craftable used for the action is removed.

Unlike `TsCore_Sleep`, this action doesn't preserve the Big Craftable as a persistent sleeping location.

Using `TsCore_Sleep Remove` also clears any previously remembered T's Core sleeping location.

This makes it useful for objects such as:

```text
Single-use sleeping bags
Temporary camps
Disposable sleeping objects
```

---

### TsCore_Sleep Comparison

| Action | Sleeps at the target location | Object removed after sleeping | Sleeping location remembered |
|--------|-------------------------------|-------------------------------|------------------------------|
| `TsCore_Sleep` | Yes | No | Yes |
| `TsCore_Sleep Remove` | Yes | Yes | No |

Both actions use Stardew Valley's normal sleep checks and sleep confirmation dialogue.

---

# Game State Queries

T's Core provides custom Game State Queries which can be used anywhere compatible Game State Query conditions are supported.

They can also be used with properties such as BigCraftable Extension's:

```text
Condition
PlacementCondition
```

---

## TsCore_LOCATION_CATEGORY

`TsCore_LOCATION_CATEGORY` checks whether a location belongs to a T's Core location category.

The format is:

```text
TsCore_LOCATION_CATEGORY <Location> <Category>
```

The location argument uses Stardew Valley's standard Game State Query location argument format.

For example:

```text
TsCore_LOCATION_CATEGORY Target Dungeon
```

checks whether the target location belongs to the `Dungeon` category.

Multiple categories can be specified:

```text
TsCore_LOCATION_CATEGORY Target Category1 Category2
```

The query succeeds if the target location matches any of the specified categories.

---

### Dungeon

The following category is currently supported:

```text
Dungeon
```

`Dungeon` identifies dungeon-style locations represented by Stardew Valley's mine and volcano dungeon location types.

This includes locations such as:

```text
The Mines
Skull Cavern
Quarry Mine
Volcano Dungeon
```

For example:

```text
TsCore_LOCATION_CATEGORY Target Dungeon
```

returns true when the target location is one of these dungeon locations.

The query can also be negated using normal Game State Query syntax:

```text
!TsCore_LOCATION_CATEGORY Target Dungeon
```

This is useful when a feature should only be available outside dungeon locations.

For example, BigCraftable Extension can prevent a Big Craftable from being placed in dungeons:

```json
{
    "PlacementCondition": "!TsCore_LOCATION_CATEGORY Target Dungeon"
}
```

---

<a id="tscoretimechanged"></a>

# TsCoreTimeChanged (v2.1.2)

`TsCoreTimeChanged` is a custom Trigger for `Data/TriggerActions`. It is raised on SMAPI's `TimeChanged` event while a save is loaded (normally when the in-game clock advances by 10 minutes). It supplies the current player and Location as the trigger context. It is raised for each active player/screen, including in split-screen multiplayer; use the game's `HostOnly: true` field if an action must only run on the host.

Use the normal Trigger Action data format, including `Condition`, `Actions`, and `MarkActionApplied`. Set `MarkActionApplied` to `false` for actions which should be eligible to run again. Content Patcher's `Update: OnTimeChange` is not needed for the trigger itself: that option updates patches rather than executing Trigger Actions.

## Example: show a Dialogue once until the next time change

Register a Dialogue using `TsCore/Dialogues` and a received mail flag as a per-player marker. Define `ReturnMessage` in the Content Pack's i18n files.

```json
{
    "Action": "EditData",
    "Target": "TsCore/Dialogues",
    "Entries": {
        "Example.Mod_ReturnMessage": {
            "Text": "{{i18n:ReturnMessage}}",
            "Condition": "!PLAYER_HAS_MAIL Current Example.Mod_ReturnMessage_Shown Received",
            "AfterActions": [
                "AddMail Current Example.Mod_ReturnMessage_Shown Received"
            ]
        }
    }
}
```

Set the following Back-layer tile property on the tiles that should display the message:

```text
TouchAction = TsCoreDialogue Example.Mod_ReturnMessage
```

When the Dialogue closes, `AfterActions` adds the received mail flag (no actual letter is delivered). If the flag is already present, the `Condition` fails and no Dialogue appears because no `FailText` is set. For details, see [Dialogue System](ModderGuide_DialogueSystem.md).

Register a reset action in `Data/TriggerActions`:

```json
{
    "Action": "EditData",
    "Target": "Data/TriggerActions",
    "Entries": {
        "Example.Mod_ReturnMessage_Reset": {
            "Id": "Example.Mod_ReturnMessage_Reset",
            "Trigger": "DayStarted TsCoreTimeChanged",
            "Condition": "PLAYER_HAS_MAIL Current Example.Mod_ReturnMessage_Shown Received",
            "Actions": [
                "RemoveMail Current Example.Mod_ReturnMessage_Shown Received"
            ],
            "MarkActionApplied": false
        }
    }
}
```

The reset removes the flag on the next in-game time change. `DayStarted` also clears a flag that may have persisted into the next day. This is not a real-time cooldown or a guarantee of a full ten in-game minutes after the Dialogue closes. The player can see the message again after the next trigger runs. Replace the example IDs with unique IDs belonging to your Content Pack.

---

<a id="ignoremissinglocationwarnings"></a>

# IgnoreMissingLocationWarnings (v2.1.2)

When a Location stored in an existing save no longer exists and the game cannot migrate it to another Location, Stardew Valley normally logs `Ignored unknown location '...' in save data.` as a warning. For intentionally retired Locations (such as temporary event maps), use `TsCore/IgnoreMissingLocationWarnings` to change only that specific warning to a T's Core TRACE log.

```json
{
    "Action": "EditData",
    "Target": "TsCore/IgnoreMissingLocationWarnings",
    "Entries": {
        "Custom_ExampleMod_OldEventMap": true
    }
}
```

The Data Asset is a dictionary of internal Location names (`string`) to Boolean values (`bool`). Use the exact saved Location name (`NameOrUniqueName`, case-sensitive); do not use a map asset path or translated name. Multiple entries are supported. `true` changes the matching warning to TRACE, while `false` or an unregistered name preserves the original WARN. No partial matches or wildcards are supported.

Example TRACE message (additional details from the original warning, if any, are retained):

```text
[T's Core] Ignored retired location 'Custom_ExampleMod_OldEventMap' in save data.
```

This is normally hidden from the SMAPI console but retained in the log file. It does not alter the save-loading, Location migration, or saving logic. Existing Locations load normally, and `FormerLocationNames` migrations are unaffected. If the configuration cannot be read or the warning patch is incompatible with the game code, the original warning behavior is preserved.

> **Important:** Only register intentionally retired Locations whose saved data is no longer needed. This is not a way to restore a missing Location or recover its items. Do not use it to hide unexpected missing-Location warnings from installation problems. Register the entry early enough for save loading (for example, an unconditional `EditData` patch).

---

<a id="compatibility-and-game-fixes"></a>

# Compatibility and Game Fixes

T's Core also includes a number of internal compatibility and game-behavior fixes used by T's Mods.

These fixes don't provide a separate public API. They automatically correct specific FarmHouse, map, weather, and spouse-room behaviors when applicable.

## FarmHouse Warp Fix

When entering a FarmHouse through a custom warp instead of the normal front entrance, Stardew Valley may reset the player to the FarmHouse entrance position while initializing the location.

T's Core preserves the intended custom warp destination in this case. Normal front-door warps and cellar-to-FarmHouse warps continue to use Stardew Valley's normal behavior.

## Rain Totem Location Context Fix

Stardew Valley locations can use `RainTotemAffectsContext` to redirect a Rain Totem's effect to another Location Context.

T's Core corrects cases where a non-default target context would otherwise not receive the expected rain for the following day.

## Cellar Entrance Fix

In some cases, rebuilding or reloading a FarmHouse map can remove the cellar entrance or its warp state.

For upgraded FarmHouses with a cellar, T's Core reapplies Stardew Valley's normal cellar tiles, cellar warps, and related floor state when needed. In v1.9.1, this refresh is also requested when the FarmHouse map asset is invalidated, so the cellar entrance can be restored after Content Patcher or other map reloads rebuild the FarmHouse map.

## Spouse Room Tile Fix

Stardew Valley's FarmHouse renovation processing can overwrite a custom Front-layer tile near the spouse-room area with a vanilla tile.

T's Core can preserve the existing custom tile when the map is not using the vanilla tile state at that position.

This fix is controlled by the **Spouse Room Tile Fix** option in T's Core's configuration. Depending on the FarmHouse mod being used, this option may not be necessary.

## Custom Spouse Room Window Fix

Custom spouse-room maps loaded through Content Patcher can use the normal `indoor` window tiles, but the spouse-room map override process may assign them a different TileSheet ID. This can prevent Stardew Valley from creating or maintaining the normal `DayTiles`, `NightTiles`, and `WindowLight` behavior for those windows.

T's Core allows those spouse-room window tiles to use Stardew Valley's normal day/night window handling. It also restores the nighttime tile state if a custom spouse room is reloaded while it is already night or raining.

## Mod Name Tooltip and Better Crafting Compatibility (v2.1.2)

Fixed a load-order-dependent Harmony patch conflict in Better Crafting's recipe tooltips when Mod Name Tooltip and T's Core are both installed. The ingredient-free recipe display is unchanged. No changes to Content Pack definitions or mod load order are required. See [Ingredient-Free Recipes](ModderGuide_IngredientFreeRecipes.md).

## PublicAccessTV Compatibility (v2.1.2)

Fixed an issue where PublicAccessTV's additional channels could be missing from the TV channel selection menu. When PublicAccessTV is installed, T's Core applies its custom TV interaction patch at `GameLaunched` instead of during initial mod loading. Without PublicAccessTV, the previous patch timing is retained. No Content Pack changes are required. See [Custom Furniture](ModderGuide_CustomFurniture.md).

---

## Chat box position fix (v2.1.5)

Fixed the vanilla chat box appearing too high on screen when loading a save with the game zoom below 100%. The fix checks the position once per screen during HUD rendering after loading and uses the game's standard position recalculation only when needed. It avoids custom chat box implementations and requires no configuration.

## Normal warp and fish tank fixes (v2.1.5)

See [Warp Services](ModderGuide_WarpServices.md) for the normal warp fade fix and [Custom Furniture](ModderGuide_CustomFurniture.md) for PreciseFurniture compatibility.

## Warp transitions and festival entry (v2.2.0)

Fixed custom warps getting stuck on a black screen when a destination event starts or when festival admission prevents the warp. See [Warp Services](ModderGuide_WarpServices.md#warp-festival-and-arrival-events) for the current behavior, including early cancellation before warp effects.

## Ultra Smooth compatibility (v2.2.1)

Updated BigCraftable Extension texture culling compatibility for the rendering changes in Ultra Smooth 2.9.22, while retaining support for its legacy object draw loop. See [BigCraftable Extension](ModderGuide_BigCraftableExtension.md#ultra-smooth-compatibility).

## Notes

T's Core Tile Actions can be used with BigCraftable Extension:

```json
{
    "TileAction": "TsCore_Sleep"
}
```

or:

```json
{
    "TileAction": "TsCore_Sleep Remove"
}
```

`TsCore_Sleep` remembers the most recently used persistent T's Core sleeping location.

`TsCore_Sleep Remove` doesn't preserve a sleeping location and clears a previously remembered T's Core sleeping location.

The identity of a persistent T's Core sleeping location is based on:

```text
Location + Anchor position + Big Craftable type
```

It doesn't identify an individual physical object instance.

T's Core Game State Queries can be used with standard Game State Query syntax, including negation:

```text
!TsCore_LOCATION_CATEGORY Target Dungeon
```

The currently supported T's Core location category is:

```text
Dungeon
```

Additional Tile Actions, Game State Queries, and other smaller public features may be documented on this page in future versions of T's Core.

---

## Modder Guide

- ← [Polyamory Sweet Rooms Integration](ModderGuide_PolyamorySweetRoomsIntegration.md)
- ↑ [Guide Index](#top)
- → *(End of Guide)*

← [Back to README](../README.md)

← [Back to Modder Guide](ModderGuide.md)

## Event and furniture compatibility (v2.1.6)

See [Event Commands](ModderGuide_EventCommands.md) for event-ending warp cleanup and screen/music transitions, and [Custom Furniture](ModderGuide_CustomFurniture.md) for PreciseFurniture and Weapons on Display compatibility.
