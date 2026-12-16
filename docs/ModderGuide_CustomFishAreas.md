# Custom Fish Areas (v2.1.6+)

← [Back to Modder Guide](ModderGuide.md)

`TsCore/CustomFishAreas` lets Content Patcher authors render animated fish, bottom-dwelling creatures, bubbles, and aquarium decorations directly in rectangular map areas, without placing aquarium furniture. Use it for underwater scenery, aquarium windows, or decorative aquatic environments.

This is a visual system using the game's fish tank behavior. It does not create a placeable/interactable tank, actual catchable fish, inventory items, or a new fishing area. It does not modify water tiles or map collision. It is separate from [Custom Furniture](ModderGuide_CustomFurniture.md), which extends actual furniture.

## Setup

Require T's Core **2.1.6 or later** in your Content Pack's `manifest.json`:

```json
"Dependencies": [
  {
    "UniqueID": "Tikamin557.TsCore",
    "MinimumVersion": "2.1.6",
    "IsRequired": true
  }
]
```

If you use the `DrawLayer` property added in v2.1.7, set `MinimumVersion` to `2.1.7` instead.

Register the definitions using Content Patcher `EditData`. Each entry key must be unique; use your mod ID as a prefix. The target location/map must be provided separately by the game or by a Content Pack.

```json
{
  "Action": "EditData",
  "Target": "TsCore/CustomFishAreas",
  "Entries": {
    "{{ModId}}_Underwater": {
      "LocationName": "Custom_YourMod_Underwater",
      "FishArea": { "X": 2, "Y": 2, "Width": 20, "Height": 12 },
      "ExcludedAreas": [
        { "X": 10, "Y": 5, "Width": 3, "Height": 4 }
      ],
      "SpreadFloorDecorations": true,
      "SpreadBottomFish": true,
      "FishShadowMode": "RandomFollowFish",
      "FishShadowArea": { "X": 2, "Y": 8, "Width": 20, "Height": 6 },
      "Items": [
        { "ItemId": "(O)129", "Count": 5, "Condition": "SEASON spring fall" },
        { "ItemId": "(O)720", "Count": 3 },
        { "ItemId": "(O)717", "Count": 2 },
        { "ItemId": "(O)393", "Count": 4 }
      ]
    }
  }
}
```

Replace `Custom_YourMod_Underwater` with your location's internal name. The example defines an area with anchovies in spring/fall, shrimp, crabs, and coral. It also excludes a rectangular obstacle and provides a separate shadow band.

## Definition properties

| Property | Type / default | Description |
|----------|----------------|-------------|
| `LocationName` | String (required) | Internal location name or unique location name. For temporary event maps, see below. |
| `FishArea` | Rectangle (required) | Display area using absolute map tile coordinates. Width and Height must be positive. |
| `ExcludedAreas` | Rectangle list; `[]` | Areas that fish, bubbles, shadows and floor decorations should avoid. |
| `DrawLayer` | String; `Default` | Drawing order relative to characters and event actors (v2.1.7+); see below. |
| `SpreadFloorDecorations` | Boolean; `false` | Distributes aquarium floor decorations vertically throughout available space rather than only near the bottom. |
| `SpreadBottomFish` | Boolean; `false` | Distributes the individual baseline positions of bottom-dwelling creatures vertically, rather than keeping all of them at the bottom. |
| `FishShadowMode` | String; `Bottom` | Shadow behavior for swimming fish; see below. |
| `FishShadowArea` | Rectangle; omitted | Optional shadow band for `RandomFollowFish` only. |
| `Items` | Item list; `[]` | Supported fish and decoration items to display. |

### Coordinates

All three rectangle types (`FishArea`, `ExcludedAreas`, and `FishShadowArea`) use the same format:

```json
{ "X": 2, "Y": 2, "Width": 20, "Height": 12 }
```

- X/Y are absolute **map tile** coordinates of the upper-left corner, not offsets relative to another rectangle.
- Width/Height are counts of tiles. The above area covers X=2–21 and Y=2–13 inclusive (20 × 12 tiles). One game tile equals 64 world pixels.
- Unlike the `FishArea` property of actual Custom Furniture tanks, these are not source-texture pixels.
- Multiple definitions can target the same location; their display areas may overlap. Each definition has its own fish, decorations, exclusions and shadow settings. For example, use one area for swimming fish and another for the seabed inhabitants.

<a id="drawlayer"></a>

### DrawLayer (v2.1.7)

Set `DrawLayer` on each area definition to control its drawing order relative to characters, including temporary event actors.

| Value | Behavior |
|-------|----------|
| `Default` | Default. Preserves the v2.1.6 world-sorted drawing behavior. |
| `BehindCharacters` | Draws the entire area before the normal world-sorted contents, behind characters and event actors. |
| `InFrontOfCharacters` | Draws the entire area after the normal world-sorted contents, including characters, event actors, and the normal Front layer. |

Omitting the property preserves existing behavior. Values are case-insensitive; unknown values log a warning and fall back to `Default`.

The setting applies to the entire definition: swimming fish, bottom-dwelling creatures, decorations, bubbles, and shadows. Their internal depth sorting is preserved. It does not change actual fish tank furniture or insert a new TMX layer. All three modes draw before `TsCoreAlwaysFront` and vanilla `AlwaysFront`.

For example, use separate definitions for seabed decorations and swimming fish on an event map:

```json
{
  "Action": "EditData",
  "Target": "TsCore/CustomFishAreas",
  "Entries": {
    "{{ModId}}_Seabed": {
      "LocationName": "Custom_YourMod_UnderwaterEvent",
      "FishArea": { "X": 2, "Y": 2, "Width": 20, "Height": 12 },
      "DrawLayer": "BehindCharacters",
      "SpreadFloorDecorations": true,
      "Items": [ { "ItemId": "(O)393", "Count": 4 } ]
    },
    "{{ModId}}_SwimmingFish": {
      "LocationName": "Custom_YourMod_UnderwaterEvent",
      "FishArea": { "X": 2, "Y": 2, "Width": 20, "Height": 12 },
      "DrawLayer": "InFrontOfCharacters",
      "Items": [ { "ItemId": "(O)129", "Count": 5 } ]
    }
  }
}
```

This lets an event actor such as a submarine appear above the seabed decorations while swimming fish appear in front of it. Require T's Core **2.1.7 or later** when using `DrawLayer`.

### ExcludedAreas

Use one or more rectangles to exclude objects or scenery that should not be overlapped (submarines, rocks, window frames, etc.).

Only the intersection with `FishArea` is used; rectangles with nonpositive dimensions or no overlap are ignored. Fish avoid the exclusion areas using their estimated sprite bounds and change direction on contact. If no valid placement is available, affected fish or decorations may not be drawn. Bubbles entering exclusions are removed, and overlapping shadows are hidden.

This does not create physical map collision or change the player's movement. Leave sufficient space around an exclusion for larger creatures such as eels.

### Fish and decoration items

| Property | Type / default | Description |
|----------|----------------|-------------|
| `ItemId` | String (required) | Item ID accepted by the vanilla aquarium. Qualified Object IDs such as `(O)129` are recommended. |
| `Count` | Integer; `1` | Number of individual items to display. Zero or negative counts are ignored. |
| `Condition` | String; omitted | Optional Game State Query; the item is used only when the condition is true. |

Only items accepted by the game's fish tank deposit rules are supported (including eligible fish and floor decorations). Unknown or unsupported IDs are skipped with a warning. Normal tank capacity limits are not applied; keep counts reasonable for rendering performance. Floor decorations may overlap.

The Game State Query is evaluated with the local player and the actual display location as context (also for temporary event maps). A blank or omitted `Condition` is always true. Conditions are evaluated on area creation, and re-evaluated when the in-game date or time changes; an area is rebuilt only if its active item list changes. They are not re-evaluated every frame. Asset changes and location changes also rebuild areas.

Example conditions used in the item list:

```json
[
  { "ItemId": "(O)129", "Count": 5, "Condition": "SEASON spring fall" },
  { "ItemId": "(O)130", "Count": 3, "Condition": "SEASON summer winter" },
  { "ItemId": "(O)393", "Count": 2 }
]
```

### Fish shadows

| FishShadowMode | Behavior |
|----------------|----------|
| `Bottom` | Default. Uses the vanilla aquarium shadow positions at the bottom of the area. |
| `FollowFish` | Swimming fish shadows follow the fish with a fixed downward offset (32 world pixels), constrained to the display area. |
| `RandomFollowFish` | Swimming fish shadows follow the fish with an individual randomized downward offset (16–96 world pixels), constrained to the display area unless a shadow rectangle is specified. |
| `None` | Hides swimming fish shadows. |

Bottom-dwelling creatures retain their own shadows, adjusted to their baseline if `SpreadBottomFish` is enabled, even with `None`. All modes respect exclusion areas. Invalid modes fall back to `Bottom`.

#### FishShadowArea

Only used with `RandomFollowFish`. Set a rectangle in absolute map tile coordinates to control where swimming fish shadows may be drawn (e.g. the seabed).

Each fish has a randomized preferred vertical position in the band. Its shadow follows horizontally and is moved down when needed to remain below the fish. The entire shadow must fit inside this rectangle, and there must be room to draw it below the fish; otherwise the shadow is hidden. The rectangle is not restricted to `FishArea`. Exclusions still apply wherever the shadow intersects the clipped exclusion rectangles.

Omitting this property uses normal randomized downward offsets. Invalid rectangles log a warning and fall back to the same behavior.

## Temporary event maps

For a vanilla event using a temporary map, set `LocationName` to the actual map asset name **without the leading `Maps/`**, not the temporary location's internal name `Temp`.

Example: for the asset `Maps/Custom_YourMod_UnderwaterEvent`, use `"LocationName": "Custom_YourMod_UnderwaterEvent"`. The map must be loaded separately and used by the event. For normal persistent locations, use the location's internal name (or unique name), which need not match its map asset.

Areas are created or refreshed when entering the location, when the temporary map changes, or when Content Patcher invalidates the asset. They are only maintained for the current display location and are not stored in the save as furniture.

## Rendering and map design

By default, the contents render during the game's world-sorted drawing step. Use `DrawLayer` (v2.1.7+) to draw an entire area behind or in front of characters. All modes draw before `TsCoreAlwaysFront` and vanilla `AlwaysFront`. Draw foreground scenery in suitable map layers to cover creatures when needed; exclusions prevent them from entering rectangular obstacles even when foreground tiles do not cover them. Supply your own water/background tiles and decorations for the environment.

To troubleshoot, check the SMAPI log for `CustomFishAreas` warnings and verify the location name, coordinates, positive dimensions, and item IDs. Use [Content Patcher Integration](ModderGuide_ContentPatcherIntegration.md) for reload tools.

For moving event scenery or changing zoom, see [Event Commands](ModderGuide_EventCommands.md).
