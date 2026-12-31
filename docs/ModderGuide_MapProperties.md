# 📖 Modder Guide

This guide explains how to use the public features provided by **T's Core** in Content Patcher.

<a id="top"></a>

## Guide Index

- 📄 [Relationship Services](ModderGuide_RelationshipServices.md)
- 📄 [Location Services](ModderGuide_LocationServices.md)
- 📄 [Warp Services](ModderGuide_WarpServices.md)
- ✅ **Map Properties** *(Current Page)*
- 📄 [Building Services](ModderGuide_BuildingServices.md)
- 📄 [BigCraftable Extension](ModderGuide_BigCraftableExtension.md)
- 📄 [Custom Objects](ModderGuide_CustomObjects.md)
- 📄 [Dialogue System](ModderGuide_DialogueSystem.md)
- 📄 [Migration System](ModderGuide_MigrationSystem.md)
- 📄 [Notification System](ModderGuide_NotificationSystem.md)
- 📄 [Content Patcher Integration](ModderGuide_ContentPatcherIntegration.md)
- 📄 [Position Picker](ModderGuide_PositionPicker.md)
- 📄 [Post Renovation Patch](ModderGuide_PostRenovationPatch.md)
- 📄 [Polyamory Sweet Rooms Integration](ModderGuide_PolyamorySweetRoomsIntegration.md)
- 📄 [Other Features](ModderGuide_OtherFeatures.md)

← [Back to README](../README.md)

← [Back to Modder Guide](ModderGuide.md)

---

# Map Properties

T's Core provides custom map properties which can add additional behavior to locations without requiring any C# code.

These properties can be added directly to maps and are intended for use with Content Patcher and other map-based mods.

This guide explains the custom map properties currently supported by T's Core.

---

## Contents

- [Timed Exit](#timed-exit)
- [TsCoreGreenhouse](#tscoregreenhouse)
- [TsCoreNoFruitTree](#tscorenofruittree)
- [TsCoreFruitTreeGround](#tscorefruittreeground)
- [TsCoreFruitTreeGroundTexture](#tscorefruittreegroundtexture)
- [TsCoreFruitTreeIgnoreDebris](#tscorefruittreeignoredebris)
- [TsCoreDecoratableGreenhouse](#tscoredecoratablegreenhouse)
- [TsCoreAlwaysFront layers](#tscorealwaysfront-layers)
- [TsCoreAmbientLight](#tscoreambientlight)
- [TsCoreSecretWoodsEffects](#tscoresecretwoodseffects)
- [TsCoreSecretWoodsMusic](#tscoresecretwoodsmusic)
- [TsCoreAllowHorseWarp](#tscoreallowhorsewarp)
- [TsCoreWaterColor](#tscorewatercolor)
- [TsCoreUseTileFootstepSounds](#tscoreusetilefootstepsounds)
- [TsCoreFixedFootstepType](#tscorefixedfootsteptype)
- [TsCoreFootstepSound](#tscorefootstepsound)
- [TsCorePlayerLight](#tscoreplayerlight)
- [TsCoreLoopMusic](#tscoreloopmusic)
- [TsCoreDynamicMusic](#tscoredynamicmusic)
- [TsCoreNoFurniture](#tscorenofurniture)
- [TsCorePreventDebrisSinking](#tscorepreventdebrissinking)
- [Transfer Chests](ModderGuide_TransferChests.md)
- [Map Tilesheet Overrides](ModderGuide_MapTilesheetOverrides.md)
- [TsCoreSeasonalTerrainFeatures](#tscoreseasonalterrainfeatures)
- [TsCoreTimedExit](#tscoretimedexit)
- [TsCoreTimedExitMessage](#tscoretimedexitmessage)
- [TsCoreTimedExitSound](#tscoretimedexitsound)
- [Using Translated Messages](#using-translated-messages)
- [Examples](#examples)
- [Behavior](#behavior)
- [Error Handling](#error-handling)
- [Notes](#notes)

---

## Timed Exit

Timed Exit allows a location to automatically warp the player out at or after a specified in-game time.

It is configured using the following map properties:

| Property | Required | Description |
|----------|----------|-------------|
| `TsCoreTimedExit` | ✅ | Specifies the time and T's Core Warp Action used to exit the location. |
| `TsCoreTimedExitMessage` | ✅ | Specifies the message displayed before the warp, or disables the message. |
| `TsCoreTimedExitSound` | Optional | Specifies an audio cue played when the Timed Exit is triggered. |

Timed Exit uses the existing T's Core Warp Actions, so the destination can use:

- Warp Providers
- Location names
- Direct coordinates
- Facing directions
- Warp audio cues
- Audio repeat settings
- Blackout timing
- Audio start delays

For full information about Warp Actions and Warp Providers, see the [Warp Services](ModderGuide_WarpServices.md) guide.

---

## TsCoreTimedExit

`TsCoreTimedExit` specifies the in-game time when the Timed Exit becomes active and the Warp Action which should be performed.

### Syntax

```text
<Time> <WarpAction> <WarpAction arguments...>
```

For example:

```text
2100 TsCoreWarp Farm 64 15
```

or:

```text
2100 TsCoreMagicWarp FarmHouseFront Down
```

The first value is the in-game time.

Everything after the time uses the normal syntax of an existing T's Core Warp Action.

Supported Warp Actions:

- `TsCoreWarp`
- `TsCoreMagicWarp`
- `TsCoreMagicWarp_Simple`

Examples:

```text
2100 TsCoreWarp Farm 64 15
2100 TsCoreMagicWarp Farm 64 15
2100 TsCoreMagicWarp_Simple FarmHouseFront
2100 TsCoreMagicWarp FarmHouseFront Down wand
2100 TsCoreMagicWarp FarmHouseFront Auto wand 3 100 200 250
```

Timed Exit does not use a separate warp system.

The Warp Action is passed to the same T's Core Warp Services used by normal Tile Actions and Touch Actions.

This means that Warp Providers and optional Warp Action arguments behave the same way as described in the [Warp Services](ModderGuide_WarpServices.md) guide.

---

### Time Behavior

Timed Exit becomes active when the current in-game time is equal to or later than the configured time.

For example:

```text
2100 TsCoreWarp Farm 64 15
```

becomes active at:

```text
21:00
```

If the player is already inside the location when the configured time is reached, the Timed Exit is triggered.

If the player enters the location after the configured time, the Timed Exit is also triggered immediately.

For example, with:

```text
2100 TsCoreWarp Farm 64 15
```

the Timed Exit will trigger both when:

```text
20:50 → 21:00
```

and when the player enters the location at:

```text
22:00
```

This behavior prevents the player from avoiding the Timed Exit simply by entering the location after the configured time.

---

## TsCoreTimedExitMessage

`TsCoreTimedExitMessage` controls the message displayed when a Timed Exit is triggered.

The message is shown before the Warp Action is performed.

There are three supported formats.

---

### Direct Message

A normal value is displayed directly as dialogue.

```text
TsCoreTimedExitMessage = The facility is now closed.
```

The Warp Action is performed after the player closes the dialogue.

---

### No Message

Use:

```text
TsCoreTimedExitMessage = false
```

to disable the dialogue.

The Warp Action will be performed immediately when the Timed Exit is triggered.

The value is case-insensitive, so values such as:

```text
false
FALSE
False
```

are treated the same way.

Only the actual map property value is checked for `false`.

If a translated message happens to contain the text:

```text
false
```

it is displayed normally as dialogue.

---

### Strings/StringsFromMaps Key

If the entire value is enclosed in double quotes, T's Core treats it as a key in:

```text
Strings/StringsFromMaps
```

For example:

```text
TsCoreTimedExitMessage = "MyMod_TimedExitMessage"
```

T's Core will load:

```text
Strings/StringsFromMaps:MyMod_TimedExitMessage
```

and display the resulting text.

This format is useful for translated messages.

If the entire value is not enclosed in double quotes, it is treated as normal message text.

For example:

```text
The shop closes at "21:00".
```

is displayed directly because the entire value is not enclosed in double quotes.

---

### Dialogue Formatting

Timed Exit messages support the same basic dialogue formatting used by Stardew Valley map messages.

Use:

```text
^
```

for a line break.

Example:

```text
The facility is now closed.^Please come again tomorrow.
```

Displays approximately as:

```text
The facility is now closed.
Please come again tomorrow.
```

Use:

```text
#
```

to move to the next dialogue page.

Example:

```text
The facility is now closed.#Thank you for visiting.
```

The Warp Action is not performed when moving between pages.

It is performed only after the final dialogue is closed.

The two symbols can also be combined:

```text
The facility is now closed.^Please prepare to leave.#Thank you for visiting.
```

---

## TsCoreTimedExitSound

`TsCoreTimedExitSound` optionally plays a Stardew Valley audio cue when the Timed Exit is triggered.

Example:

```text
TsCoreTimedExitSound = crystal
```

The audio cue is played when the Timed Exit begins.

If a message is enabled, the sound is played when the message is displayed.

If:

```text
TsCoreTimedExitMessage = false
```

the sound is played immediately before the Warp Action begins.

Example:

```text
TsCoreTimedExit = 2100 TsCoreWarp Farm 64 15
TsCoreTimedExitMessage = The facility is now closed.
TsCoreTimedExitSound = crystal
```

The sequence is:

```text
Timed Exit triggered
    ↓
Play "crystal"
    ↓
Display message
    ↓
Player closes message
    ↓
Perform Warp Action
```

If no `TsCoreTimedExitSound` property is specified, no additional Timed Exit sound is played.

An empty value is also treated as no additional sound.

> **Note:** `TsCoreTimedExitSound` is separate from the audio cue configured in the Warp Action itself.
>
> This means a Timed Exit can play one sound when the exit message appears, while the Warp Action can use another sound during the actual warp.

For example:

```text
TsCoreTimedExit = 2100 TsCoreMagicWarp Farm 64 15 Auto wand
TsCoreTimedExitMessage = The facility is now closed.
TsCoreTimedExitSound = crystal
```

plays:

```text
crystal
```

when the Timed Exit is triggered, and:

```text
wand
```

as part of the Magic Warp.

---

## Using Translated Messages

For translated dialogue, add the message to:

```text
Strings/StringsFromMaps
```

using Content Patcher.

For example:

```json
{
    "Action": "EditData",
    "Target": "Strings/StringsFromMaps",
    "Entries": {
        "MyMod_TimedExitMessage": "{{i18n:MyMod_TimedExitMessage}}"
    }
}
```

Then add the corresponding entry to your Content Pack's i18n file.

Example:

```json
{
    "MyMod_TimedExitMessage": "The facility is now closed.^Please prepare to leave.#Thank you for visiting."
}
```

The map property can then reference that key:

```text
TsCoreTimedExitMessage = "MyMod_TimedExitMessage"
```

Content Patcher resolves the i18n token when editing `Strings/StringsFromMaps`, and T's Core reads the resulting translated text when the Timed Exit is triggered.

This allows the same map property to display the appropriate language for the current player.

> **Note:** Writing a Content Patcher i18n token directly into the map property is not supported.
>
> For example:
>
> ```text
> TsCoreTimedExitMessage = {{i18n:MyMod_TimedExitMessage}}
> ```
>
> will not be resolved by T's Core.
>
> Use `Strings/StringsFromMaps` as shown above instead.

---

## Examples

### Basic Timed Exit

The following properties display a message at 21:00 and warp the player to the farm after the dialogue is closed.

```text
TsCoreTimedExit = 2100 TsCoreWarp Farm 64 15
TsCoreTimedExitMessage = The facility is now closed.
```

---

### Timed Exit Without a Message

```text
TsCoreTimedExit = 2100 TsCoreWarp Farm 64 15
TsCoreTimedExitMessage = false
```

At or after 21:00, the Warp Action is performed immediately.

---

### Timed Exit With Sound

```text
TsCoreTimedExit = 2100 TsCoreWarp Farm 64 15
TsCoreTimedExitMessage = The facility is now closed.
TsCoreTimedExitSound = crystal
```

When the Timed Exit is triggered:

1. `crystal` is played.
2. The message is displayed.
3. The Warp Action is performed after the message is closed.

---

### Timed Exit With a Warp Provider

```text
TsCoreTimedExit = 2100 TsCoreMagicWarp FarmHouseFront Down
TsCoreTimedExitMessage = The facility is now closed.
TsCoreTimedExitSound = crystal
```

This uses the built-in:

```text
FarmHouseFront
```

Warp Provider instead of hardcoded destination coordinates.

---

### Timed Exit With a Translated Message

Map properties:

```text
TsCoreTimedExit = 2100 TsCoreWarp Farm 64 15
TsCoreTimedExitMessage = "MyMod_TimedExitMessage"
TsCoreTimedExitSound = crystal
```

Content Patcher:

```json
{
    "Action": "EditData",
    "Target": "Strings/StringsFromMaps",
    "Entries": {
        "MyMod_TimedExitMessage": "{{i18n:MyMod_TimedExitMessage}}"
    }
}
```

i18n:

```json
{
    "MyMod_TimedExitMessage": "The facility is now closed.^Please prepare to leave.#Thank you for visiting."
}
```

---

### Content Patcher EditMap Example

Timed Exit properties can also be added to a map using Content Patcher.

For example:

```json
{
    "Action": "EditMap",
    "Target": "Maps/Custom_MyLocation",
    "MapProperties": {
        "TsCoreTimedExit": "2100 TsCoreMagicWarp FarmHouseFront Down",
        "TsCoreTimedExitMessage": "\"MyMod_TimedExitMessage\"",
        "TsCoreTimedExitSound": "crystal"
    }
}
```

The translated text can be registered separately:

```json
{
    "Action": "EditData",
    "Target": "Strings/StringsFromMaps",
    "Entries": {
        "MyMod_TimedExitMessage": "{{i18n:MyMod_TimedExitMessage}}"
    }
}
```

---

## Behavior

Timed Exit is checked in two main situations:

- when the in-game time changes;
- when the local player enters a location.

This allows the feature to handle both players who are already inside the location and players who enter after the configured exit time.

Once a Timed Exit begins processing, T's Core waits for its dialogue to finish before performing the Warp Action.

If the message contains multiple pages separated by:

```text
#
```

the player can move through those pages normally.

The Warp Action begins only after the complete dialogue has been closed.

When:

```text
TsCoreTimedExitMessage = false
```

there is no dialogue delay and the Warp Action begins immediately.

---

## Error Handling

T's Core validates the Timed Exit properties before performing the exit.

Invalid configuration is written to the SMAPI log.

Examples include:

- missing `TsCoreTimedExitMessage`;
- empty `TsCoreTimedExitMessage`;
- invalid time values;
- unsupported Warp Actions;
- missing `Strings/StringsFromMaps` keys;
- empty translation keys;
- invalid Warp Action arguments.

For configuration errors which prevent T's Core from determining how the Timed Exit should work, the Warp Action is not performed.

For example, if:

```text
TsCoreTimedExitMessage = "MissingMessageKey"
```

references a key which does not exist in:

```text
Strings/StringsFromMaps
```

T's Core logs an error and does not perform the Timed Exit.

---

### Invalid Audio Cues

An invalid value in:

```text
TsCoreTimedExitSound
```

does not prevent the Timed Exit from continuing.

For example:

```text
TsCoreTimedExitSound = InvalidAudioCue
```

causes T's Core to log an error, but the normal Timed Exit sequence continues.

If a message is enabled:

```text
Invalid audio cue
    ↓
Error logged
    ↓
Display message
    ↓
Perform Warp Action
```

If the message is disabled:

```text
Invalid audio cue
    ↓
Error logged
    ↓
Perform Warp Action
```

This prevents an optional sound configuration error from blocking the actual exit.

---

## TsCoreGreenhouse

`TsCoreGreenhouse` makes a custom location behave as a greenhouse and optionally restricts fruit tree planting to specified Back-layer `Type` values.

### Syntax

```text
TsCoreGreenhouse = <AllowedType>[, <AllowedType>...]
```

For example:

```text
TsCoreGreenhouse = Dirt
```

or:

```text
TsCoreGreenhouse = Dirt, Grass
```

Starting in v2.0.4, `None` is also allowed. It matches a Back tile with **no `Type` property** (e.g. `Dirt, Grass, None`).

Starting in v2.1.1, `All` allows every floor type, including custom types and tiles without a `Type`. Only the `All` keyword is case-insensitive. `TsCoreNoFruitTree` exclusions and normal placement restrictions, such as obstacles and tree spacing, still apply.

When this map property is present, T's Core marks the location as a greenhouse. This enables the normal greenhouse behavior used by Stardew Valley, including greenhouse-compatible planting behavior.

For fruit trees, the value of `TsCoreGreenhouse` is also used as an allow-list for the Back-layer `Type` tile property. Unless `All` is specified, the Back-layer type must match an allowed value (or `None` for an unset type).

For example, with:

```text
TsCoreGreenhouse = Dirt
```

the intended planting tiles should have:

```text
Type = Dirt
```

on the Back layer. Multiple allowed values can be separated by commas. Individual type names are case-sensitive (except `All`).

The restriction is applied during the actual fruit tree placement check. T's Core keeps Stardew Valley's normal greenhouse placement-preview behavior, so the preview itself is not replaced with a separate custom rule.

T's Core also resets the footstep state before checking footsteps in these locations so tiles without a `Type` property don't incorrectly keep the previous tile's footstep sound.

Example using `All`:

```text
TsCoreGreenhouse = All
TsCoreNoFruitTree = 10 5 15 8
TsCoreSeasonalTerrainFeatures = T
```

Use [TsCoreSeasonalTerrainFeatures](#tscoreseasonalterrainfeatures) to retain seasonal terrain visuals alongside greenhouse growing conditions.

### Content Patcher Example

```json
{
  "Action": "EditMap",
  "Target": "Maps/Custom_MyGreenhouse",
  "MapProperties": {
    "TsCoreGreenhouse": "Dirt"
  }
}
```

---

## TsCoreSecretWoodsEffects

Starting in v2.1.1, custom maps can reproduce the visual effects of the vanilla Secret Woods (Woods).

```text
TsCoreSecretWoodsEffects = T
```

Use a string map property. `true` / `T` enables the feature; `false` / `F`, an omitted property, or other values leave it disabled. Values are case-insensitive. This boolean syntax also applies to `TsCoreSecretWoodsMusic`, `TsCoreAllowHorseWarp`, and `TsCoreSeasonalTerrainFeatures` below.

- Secret Woods ambient lighting (base RGB 150, 120, 50), including changes over the course of the day.
- Floating particles and drifting leaves in spring, summer, and fall. Winter has particles but no leaves; neither is generated in rainy weather.
- Time-based opacity changes for map light sources (such as those defined by the `Light` map property), not furniture or player lights.
- Secret Woods lighting takes precedence if `TsCoreAmbientLight` is also enabled.

The effects are not applied a second time to the vanilla Woods. This property does not add its stumps, slimes, statue, or other gameplay behavior. Music is configured separately.

## TsCoreSecretWoodsMusic

Starting in v2.1.1, maps can reproduce the music selection behavior of the Secret Woods.

```text
TsCoreSecretWoodsMusic = T
```

T's Core references the Woods music definition in `Data/Locations` and lets the game handle music selection, playback, and stopping. The destination's legacy `Music` map property is suppressed for music selection. A separate `Music` or `MusicIgnoredInRain` definition in the custom location data is unnecessary. Other location data is not changed.

With vanilla definitions, `woodsTheme` is selected during the day and suppressed when entering at night or in rainy weather. A track already playing is not forcibly stopped at nightfall while the player remains on the map; it may stop or change when moving to another map, as in vanilla. Changes made by other mods to Woods music data are also respected.

### Content Patcher Example

```json
{
  "Action": "EditMap",
  "Target": "Maps/Custom_MyWoods",
  "MapProperties": {
    "TsCoreSecretWoodsEffects": "T",
    "TsCoreSecretWoodsMusic": "T"
  }
}
```

The two properties can be used independently.

## TsCoreAllowHorseWarp

Starting in v2.1.1, players can warp from an outdoor location into an indoor map while riding a horse.

```text
TsCoreAllowHorseWarp = T
```

Set this on the **destination indoor map**, not the source. Only the vanilla dismount decision for this warp is overridden; the game handles player/horse movement and synchronization. Unconfigured maps, other warp directions, and separate dismount behavior such as festivals are unchanged. Collision and passage width are not changed.

## TsCoreWaterColor

Starting in v2.1.1, the color and opacity multiplier of water surface effects (waves) can be customized on indoor and outdoor maps.

### Syntax

```text
TsCoreWaterColor = R G B Opacity
```

| Value | Description |
|---|---|
| R / G / B | Integers from 0 to 255 |
| Opacity | Multiplier from 0 to 1; use `.` as the decimal separator |

Use a whitespace-separated string. Internally, the color is calculated as `new Color(r, g, b) * opacity`, multiplying both RGB and alpha. A multiplier of `0` hides only the wave effect. If no valid map or tile setting is present, vanilla coloring is unchanged; invalid values log a warning.

The specified color is independent of season. The underlying water tiles, fishing rules, and wave animation are unchanged.

### Indoor Map Example

```text
indoorWater = T
TsCoreWaterColor = 50 100 200 0.5
```

Set the vanilla `Water` tile property on the relevant Back-layer tiles. The vanilla `indoorWater` map property enables water effects indoors; it is normally unnecessary outdoors.

### Color Examples

#### Vanilla special locations

| Use | Value |
|---|---|
| Mine floor 20 (normal) | `50 100 200 0.5` |
| Mine floor 60 (ice) | `50 100 200 0.5` |
| Mine floor 100 (lava) | `255 0 0 0.8` |
| Sewer | `50 205 50 0.75` |

#### Vanilla seasonal colors

| Use | Value |
|---|---|
| Spring | `120 200 255 0.5` |
| Summer | `60 240 255 0.5` |
| Fall | `255 130 200 0.5` |
| Winter | `130 80 255 0.5` |

#### Custom color templates

| Use | Value |
|---|---|
| White | `255 255 255 0.5` |
| Light Blue | `100 200 255 0.5` |
| Deep Blue | `30 60 180 0.5` |
| Turquoise | `50 220 200 0.5` |
| Green | `50 200 100 0.5` |
| Yellow Green | `150 200 50 0.5` |
| Purple | `180 80 255 0.5` |
| Pink | `255 150 200 0.5` |
| Gold | `255 215 50 0.5` |
| Orange | `255 120 30 0.8` |
| Brown | `150 100 50 0.5` |
| Gray | `150 150 150 0.5` |

#### Additional opacity examples

| Use | Value |
|---|---|
| Transparent waves | `255 255 255 0` |
| Faint white waves | `255 255 255 0.25` |
| White without attenuation | `255 255 255 1.0` |
| Faint black waves | `0 0 0 0.2` |

The final appearance depends on the water texture, underlying tiles, and ambient lighting. Custom colors are starting points for visual adjustment.

### Individual water tile colors (v2.1.8)

The same four-value format can be used on individual `Buildings` or `Back` tiles (or their tilesheet properties). A valid Buildings setting takes priority over a valid Back setting, then the map property, then vanilla. Individual tile properties override tilesheet properties on that tile. For example, set `TsCoreWaterColor = 30 90 150 0.7` on the desired water tiles. There is no rectangle/width/height argument; set the properties on each desired tile or tilesheet tile.

## TsCoreUseTileFootstepSounds

Map property (v2.1.8, indoor maps only):

```text
TsCoreUseTileFootstepSounds = T
```

Accepts `T` or `true` (case-insensitive). Enables vanilla outdoor-style tile Type footstep selection indoors, without changing the actual indoor/outdoor status or tile data.

## TsCoreFixedFootstepType

Map property (v2.1.8, indoor only):

```text
TsCoreFixedFootstepType = Stone
```

Allowed types: `Stone`, `Grass`, `Dirt`, `Wood`, `Snow`, `Indoor` (case-insensitive). A valid fixed type overrides the tile-Type mode and is independent of season. Invalid values fall back to the tile-Type mode or vanilla.

## TsCoreFootstepSound

Tile property (v2.1.8, indoor or outdoor):

```text
TsCoreFootstepSound = Example.Mod_WaterStep
```

Use the name of an existing registered audio cue (for a custom cue, register it first, e.g. through `Data/AudioChanges`). Buildings is checked before Back; individual tile settings take priority over tilesheet settings. A valid custom cue takes precedence over a fixed indoor type and vanilla/Type-based sounds. If no valid custom cue is available, normal selection continues. This changes audio only, not Type, dust effects, or movement.

## TsCorePlayerLight

Map property (v2.1.8):

```text
TsCorePlayerLight = 4 2
```

Two space-separated numbers: radius (0–32, vanilla light radius units), brightness (0–10). Zero radius or brightness disables the light. Decimal values use a dot. A light follows players in the current map, using the game's normal light rendering. Equipment, ambient light settings and save data are not changed.

## TsCoreLoopMusic

Map property (v2.1.8):

```text
TsCoreLoopMusic = Example.Mod_CaveMusic
```

Use an existing music audio cue. After it ends, T's Core requests the same cue again. Optional syntax: `AudioCue [MusicIgnoredInRain]`, where the final value may be `true` or `false` (omitted = false). E.g. `TsCoreLoopMusic = Example.Mod_CaveMusic true` returns to standard music selection if it is raining at this location. Events, minigames, day-end and StopMusic warp transitions retain priority. Leaving the map releases the loop; invalid/unavailable cues fall back to normal music.

## TsCoreDynamicMusic

Map property (v2.2.2):

```text
TsCoreDynamicMusic = true
```

Allows location-specific background music to change while the player remains in the same location. This is a **map-level property**, not a tile property. Set it to `true` or `T` (case-insensitive); omit it or use `false` to keep normal behavior.

### Music selection and behavior

- When the player enters a configured map, T's Core remembers the game's selected track without changing the normal arrival music handling. It also initializes this state at the start of the day.
- Whenever in-game time changes, T's Core reevaluates the game's location-specific music selection. This includes the vanilla `Data/Locations` fields `Music` (ordered tracks with Game State Query conditions), `MusicDefault`, weather/season exclusions, and the legacy `Music` map property when applicable.
- A different track or music context is applied only when the selection changes. This does not restart an unchanged track when it ends naturally, or force continuous playback.
- If no location-specific music is selected and it is raining at the location, the normal `rain` cue is used. If there is no selection otherwise, T's Core releases its previous matching music request and returns control to the normal music system.
- Only the `Default` and `SubLocation` music contexts are managed. Music in other contexts is left to the game.

### Content Patcher example

Add the following two patches to your Content Pack's `Changes` array. Replace the map asset name, location ID, and music cue IDs with those of your mod. The location and music cues must already exist.

```json
[
  {
    "Action": "EditMap",
    "Target": "Maps/Example.Mod_CustomLocation",
    "MapProperties": {
      "TsCoreDynamicMusic": "true"
    }
  },
  {
    "Action": "EditData",
    "Target": "Data/Locations",
    "Fields": {
      "Example.Mod_CustomLocation": {
        "Music": [
          {
            "Id": "Evening",
            "Track": "Example.Mod_EveningMusic",
            "Condition": "TIME 1800 2600"
          }
        ],
        "MusicDefault": "Example.Mod_DayMusic",
        "MusicContext": "Default",
        "MusicIgnoredInRain": true
      }
    }
  }
]
```

The first patch enables dynamic music on the map; the second configures normal Stardew Valley location music. In this example, the evening track is selected when the `TIME 1800 2600` condition is true, and the day track is the default when no condition matches. With `MusicIgnoredInRain` enabled, the location-specific music is ignored in rain.

`TsCoreDynamicMusic` itself does not contain track names or conditions. Define them in the game's normal music data.

### Interaction with other music features

- Events, minigames, the Mini-Jukebox, day-end processing, warp transitions (including `StopMusic`), and other protected music contexts retain priority. A pending reevaluation is retried when those controls no longer block it.
- An unrelated `SubLocation` music request is not overwritten.
- Do not combine this feature with a non-empty `TsCoreLoopMusic` on the same map if you want dynamic selection: the loop property takes priority, including when its rain option is enabled. Use `TsCoreLoopMusic` for continuously repeating a fixed cue, or `TsCoreDynamicMusic` for condition-based switching.
- `TsCoreSecretWoodsMusic`, when active, still uses the Woods music definition rather than the location's own music definition.

Content Packs using this property should require T's Core v2.2.2 or later (`"MinimumVersion": "2.2.2"` in the T's Core dependency).

## TsCoreNoFurniture

Back tile property (v2.1.8):

```text
TsCoreNoFurniture = (O)286,(O)287,(O)288
```

Applies the normal NoFurniture restriction but exempts the listed comma-separated qualified item IDs. Unqualified IDs are interpreted as Object IDs (e.g. `286` = `(O)286`). Empty value permits no exceptions. Other placement conditions still apply; a listed item is not guaranteed to be placeable.

## TsCorePreventDebrisSinking

Back tile property (v2.1.8):

```text
TsCorePreventDebrisSinking = T
```

Accepts `T` or `true`. Prevents debris from starting to sink only on walkable water tiles. Non-water or impassable water tiles use vanilla behavior. It does not change water, fishing, pickup or footstep behavior. Can be used independently of `AllowWaterTiles`.

See also [Transfer Chests](ModderGuide_TransferChests.md) for map-placed delivery chests and [Map Tilesheet Overrides](ModderGuide_MapTilesheetOverrides.md) for location-specific textures.

## TsCoreSeasonalTerrainFeatures

Starting in v2.1.1, terrain visuals can follow the location's actual season while greenhouse growing conditions remain unchanged. This property works indoors or outdoors and is independent of `TsCoreGreenhouse`.

```text
TsCoreSeasonalTerrainFeatures = T
```

Supports small and large bushes, tea bushes, normal trees, fruit trees, fall tilled-soil coloring, and winter tilled-soil textures. Medium bushes already follow the season; special bush graphics are preserved. Special soil coloring in the mines, volcano, and beach is preserved. Crop and grass rendering are unchanged.

Greenhouse status, crop growth conditions, fruit production, and fruit tree planting restrictions are unchanged. `TsCoreNoFruitTree` and `TsCoreFruitTreeGround` remain usable.

```json
{
  "Action": "EditMap",
  "Target": "Maps/Custom_MySeasonalGreenhouse",
  "MapProperties": {
    "TsCoreGreenhouse": "All",
    "TsCoreSeasonalTerrainFeatures": "T"
  }
}
```

After changing the property, re-enter the map to allow texture refreshes such as tree textures.

---

## TsCoreNoFruitTree

Starting in v2.0.4, `TsCoreNoFruitTree` defines rectangular areas where fruit trees cannot be planted on maps using `TsCoreGreenhouse`. These exclusions take precedence over the allowed Back-layer `Type` values.

```text
TsCoreNoFruitTree = 0 1 3 10, 10 15 12 15
```

Each comma-separated rectangle contains four integers: `StartX StartY EndX EndY`. **Both endpoints are inclusive.** Invalid rectangle entries are ignored.

## TsCoreFruitTreeGround

Starting in v2.0.4, this map property controls the ground graphic beneath fruit trees based on the planting tile's Back-layer `Type` property.

| Map property value | Result |
|---|---|
| Property absent | Keep vanilla ground-drawing behavior |
| `Stone` | Draw only on `Type=Stone` |
| `Dirt, Wood` | Draw only on `Type=Dirt` or `Type=Wood` |
| `None` | Draw only where the Back tile has no `Type` |
| Empty string `""` | Never draw the ground graphic |

Type matching is case-sensitive. This changes **the ground graphic only**, not where fruit trees may be planted.

## TsCoreFruitTreeGroundTexture

Starting in v2.1.5, this map property replaces the ground graphic beneath fruit trees for the current map.

```text
TsCoreFruitTreeGroundTexture = Mods/Example.Mod/FruitTreeGround 16 0
```

The syntax is `AssetName X Y`. X and Y are nonnegative source pixel coordinates of the top-left corner of a fixed 16×16 rectangle. If only an asset name is supplied, the coordinates default to `0 0`. Use a game texture asset, for example one registered through Content Patcher's `Load` action. Invalid values, missing assets and out-of-bounds rectangles fall back to the vanilla texture.

The existing `TsCoreFruitTreeGround` drawing condition still applies. This property does not force the ground to be drawn, change planting rules, or alter the tree, fruit, shadow or shared textures.

Content Patcher example:

```json
[
    {
        "Action": "Load",
        "Target": "Mods/Example.Mod/FruitTreeGround",
        "FromFile": "assets/FruitTreeGround.png"
    },
    {
        "Action": "EditMap",
        "Target": "Maps/Custom_ExampleCave",
        "MapProperties": {
            "TsCoreFruitTreeGround": "Stone",
            "TsCoreFruitTreeGroundTexture": "Mods/Example.Mod/FruitTreeGround 16 0",
            "TsCoreFruitTreeIgnoreDebris": "T"
        }
    }
]
```

## TsCoreFruitTreeIgnoreDebris

Starting in v2.1.5, this map property allows fruit trees to ignore nearby weeds, breakable stones (including ore nodes), and twigs during their growth-blocking check.

```text
TsCoreFruitTreeIgnoreDebris = T
```

Set the value to `T` (case-insensitive) to enable it. If absent or set to another value, vanilla checks apply. The objects are not removed; other obstructions, fruit tree planting checks and ordinary tree growth behavior are unchanged. This property does not require `TsCoreGreenhouse`.

## TsCoreDecoratableGreenhouse

Starting in v2.0.4, set `TsCoreDecoratableGreenhouse = T` on a non-`Cellar` map to enable wallpaper and flooring customization using the same region system as Decoratable Cellar. This supports vanilla and custom greenhouse maps.

```json
{
  "Action": "EditMap",
  "Target": "Maps/Greenhouse",
  "MapProperties": {
    "TsCoreDecoratableGreenhouse": "T",
    "FloorIDs": "MyGreenhouseFloor 0",
    "WallIDs": "MyGreenhouseWall 0"
  }
}
```

Mark the relevant tiles with `FloorID` / `WallID` properties. See the [Decoratable Cellar Guide](ModderGuide_DecoratableCellar.md) for region setup, initial materials, and persistence. Actual `Cellar` locations continue to use `TsCoreDecoratableCellar`.

## TsCoreAlwaysFront layers

Starting in v2.0.4, maps can use multiple `TsCoreAlwaysFront` layers by adding numeric suffixes:

```text
TsCoreAlwaysFront
TsCoreAlwaysFront1
TsCoreAlwaysFront2
```

Numbers do not need to be consecutive. Only the exact base name or names with **digits only** after it are recognized. Layers are drawn in their TMX map order, in front of the player and normal foreground; overlapping mature fruit-tree canopies and farm buildings are then redrawn above them. Fruit-tree canopies are redrawn once after all matching layers, and overlapping farm-building portions are drawn above the layers.

---

## TsCoreAmbientLight

`TsCoreAmbientLight` lets a custom location use the same ambient-light calculation as the vanilla FarmHouse.

Currently supported value:

```text
TsCoreAmbientLight = Farmhouse
```

The `Farmhouse` value is case-insensitive.

When enabled, T's Core uses the vanilla FarmHouse-style ambient lighting behavior for that location, including the normal transition toward night lighting and rainy-day lighting behavior. This is useful for custom indoor maps which should visually follow the FarmHouse's day/night lighting instead of the location's default ambient-light behavior.

### Content Patcher Example

```json
{
  "Action": "EditMap",
  "Target": "Maps/Custom_MyHouse",
  "MapProperties": {
    "TsCoreAmbientLight": "Farmhouse"
  }
}
```

---

## Notes

Map Properties are designed for map-based mods and Content Patcher Content Packs and require no custom C# code.

Timed Exit currently supports the following properties:

```text
TsCoreTimedExit
TsCoreTimedExitMessage
TsCoreTimedExitSound
```

`TsCoreTimedExit` uses the existing T's Core Warp Actions rather than implementing a separate warp system.

For this reason, all normal Warp Action features remain available, including Warp Providers and optional warp effects.

When possible, Warp Providers are recommended instead of hardcoded coordinates because they can adapt more easily to compatible custom maps and location changes.

For detailed Warp Action syntax and available Warp Providers, see the [Warp Services](ModderGuide_WarpServices.md) guide.

Other supported map properties are documented above. Additional custom map properties may be added in future versions of T's Core.

---

## Modder Guide

- ← [Warp Services](ModderGuide_WarpServices.md)
- ↑ [Guide Index](#top)
- → [Building Services](ModderGuide_BuildingServices.md)

← [Back to README](../README.md)

← [Back to Modder Guide](ModderGuide.md)


## `TsCoreOutOfBoundsMask` (v1.9.2)

Set the map-level property `TsCoreOutOfBoundsMask` to `true` to draw a black foreground mask over visible areas outside the map bounds. This is useful for custom entrances or stairs at the edge of a map. The mask is drawn after the sorted world rendering step and before the AlwaysFront layer.

```json
{
  "Action": "EditMap",
  "Target": "Maps/FarmHouse",
  "MapProperties": { "TsCoreOutOfBoundsMask": "true" }
}
```

Use `"false"` or remove the property to disable it. The value is parsed as a boolean (`true`/`false`, case-insensitive). This is a visual mask only; it does not change collisions or the playable map area.


## Decoratable Cellar

Set `TsCoreDecoratableCellar=T` on a Cellar map. See the [Decoratable Cellar Guide](ModderGuide_DecoratableCellar.md) for region properties and materials.


## Initial Casks (v2.0.3)

The `TsCoreInitialCasks` map property controls the **initial placement** of casks and chests containing casks in a `Cellar`. It works independently of `TsCoreDecoratableCellar`; wallpaper and flooring customization is not required.

Add it to the map used by the Cellar, for example through Content Patcher:

```json
{
  "Action": "EditMap",
  "Target": "Maps/Cellar",
  "MapProperties": {
    "TsCoreInitialCasks": "6 8 Chest 2 NoStack, 7 8 StoneChest 5, 8 8, 9 8"
  }
}
```

Entries are separated by commas, and each entry uses one of these formats:

| Format | Result |
|---|---|
| `X Y` | Place one cask at tile `(X, Y)` |
| `X Y ChestType Count` | Place a chest containing `Count` casks at `(X, Y)` |
| `X Y ChestType Count NoStack` | Place a chest containing `Count` separate cask item stacks |

Supported `ChestType` values (case-sensitive): `Chest`, `StoneChest`, `JunimoChest`, `BigChest`, and `BigStoneChest`. `Count` must be from 1 to 999, and `NoStack` is case-sensitive. With `NoStack`, each cask occupies its own chest slot, so the count must not exceed the chest's actual capacity. Without `NoStack`, identical casks can stack normally.

**Behavior and limitations:**

- This changes the initial cask setup only; it does not continuously spawn or rearrange objects.
- When the property is absent, vanilla initial cask placement is used.
- When the property is present and valid, it replaces the vanilla initial placement rather than adding to it.
- The custom placement is applied only when the Cellar is being initialized outside save loading and has no existing objects. Existing saved casks and chests are not removed or replaced.
- Tile coordinates must be within the map bounds. Duplicate coordinates place only the first specified object.
- Invalid entries or a chest that cannot hold the requested items cause T's Core to fall back to vanilla initial placement; a warning is logged.
- An empty property value specifies no initial objects.

See also the [Decoratable Cellar Guide](ModderGuide_DecoratableCellar.md) for optional wallpaper and flooring customization.
