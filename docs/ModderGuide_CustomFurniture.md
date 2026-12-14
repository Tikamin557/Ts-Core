# Custom Furniture (v2.1.0)

← [Back to Modder Guide](ModderGuide.md)

T's Core extends furniture defined in Stardew Valley's `Data/Furniture` using the Content Patcher data asset `TsCore/CustomFurniture`. Definitions are keyed by the **exact furniture Item ID**, not by their display names. Basic TV and furniture features require T's Core 2.0.7 or later; the new features below require 2.1.0.

## Content Patcher example

Add a normal `EditData` patch to your Content Pack's `content.json`:

```json
{
  "Action": "EditData",
  "Target": "TsCore/CustomFurniture",
  "Entries": {
    "YourModId_CustomTV": {
      "Type": "TV",
      "Description": "A custom television.\nRight-click to change the stand.",
      "ScreenArea": { "X": 4, "Y": 3, "Width": 16, "Height": 12 },
      "ScreenFit": "Contain",
      "RotationVariants": {
        "Enabled": true,
        "Count": 3,
        "Columns": 3,
        "ScreenAreas": {
          "2": { "X": 5, "Y": 3, "Width": 16, "Height": 12 }
        }
      },
      "TileProperties": {
        "0,0": { "Interaction": "Table", "ItemOffset": "0, -2" },
        "1,0": { "Interaction": "TV" }
      }
    }
  }
}
```

The example assumes that `YourModId_CustomTV` is already registered in `Data/Furniture` with a compatible TV definition and that its texture contains three adjacent same-sized sprites. **Adjust all pixel positions, tile coordinates, and IDs for your actual furniture.** The example does not itself create the `Data/Furniture` entry or texture.

## Properties

| Property | Meaning |
| --- | --- |
| `Type` | `TV`, `Furniture`, or `FishTank` (default: `TV`). Use `TV` for television-screen rendering. |
| `Description` | Optional furniture tooltip description. Supports `\n`; text wraps automatically. |
| `ScreenArea` | For `TV`, required screen rectangle: `X`, `Y`, `Width`, `Height`, measured in **source texture pixels** from the sprite's upper-left corner. Positive dimensions required. |
| `ScreenFit` | `Stretch` (default; fill without preserving aspect ratio), `Contain` (preserve aspect ratio; fit inside), or `Cover` (preserve aspect ratio; fill and crop). |
| `RotationVariants` | Optional appearance changes using the furniture rotate action, without changing the collision area. |
| `TileProperties` | Optional interactions and actions assigned to individual collision tiles. |

### RotationVariants

- `Enabled`: `true` enables the feature.
- `Count`: number of variants, from **2 to 64** when enabled.
- `Columns`: number of sprite columns per row, from 1 to `Count`; defaults to `Count` (a single row).
- `ScreenAreas`: optional per-variant TV screen rectangles keyed by **1-based variant numbers** (`"1"`, `"2"`, etc.). Unspecified variants use the shared `ScreenArea`.
- Sprites must be the same size and arranged in the specified row/column grid. Rotation changes the displayed sprite, not the furniture's collision dimensions. The selected variant is stored with the furniture.

### TileProperties

Keys are **relative collision tile coordinates** in the form `"X,Y"` (for example, `"0,0"` or `"1,0"`). Values can include:

- `Action`: a map-style action string to execute when interacting with that tile, such as an action opening a custom shop. Use an action supported by the game or your installed mods.
- `Interaction`: `TV` for normal television interaction or `Table` to allow placing/retrieving an item on a tile of a TV. The table interaction uses the game's single `heldObject` slot, not an independent inventory per tile.
- `ItemOffset`: optional `"X, Y"` source-pixel adjustment to the position of the item drawn on a `Table` tile (default `"0, 0"`).

> **Important:** These settings extend existing `Data/Furniture` definitions. `TV` functionality depends on a compatible vanilla TV furniture instance. Do not assume that every furniture type supports TV behavior. When a TV table interaction is disabled, remove any placed item first so it remains retrievable.

### Fish tanks (v2.1.0)

Use `Type: "FishTank"` with a compatible `FishTankFurniture` registered in `Data/Furniture`. `FishArea` is required: X and Y must be nonnegative, and Width and Height positive. Coordinates are source pixels relative to the top-left of each sprite, not map tiles or screen pixels.

| Property | Meaning |
| --- | --- |
| `FishArea` | Shared fish display rectangle (`X`, `Y`, `Width`, `Height`). |
| `FishTankLayers.Enabled` | Default `false`. When true, draw the upper sprite behind the fish and the lower sprite in front as glass. |
| `FishTankLight` | Default `true`; set `false` to disable the tank's vanilla light. |
| `FishTankCapacity` | Optional `Swim`, `Ground`, `Decoration` limits. Each omitted category uses the vanilla limit; zero is allowed, negative values are invalid. |
| `RotationVariants.FishAreas` | Optional 1-based per-variant rectangles; omitted variants use `FishArea`. |

For layered tanks, each variant occupies W × 2H source pixels, where W × H is the normal furniture source rectangle. Arrange backgrounds and foregrounds in paired rows. For four variants with two columns:

```text
Background 1 | Background 2
Foreground 1 | Foreground 2
Background 3 | Background 4
Foreground 3 | Foreground 4
```

The atlas requires 2W × 4H pixels in this example. Without layers, ordinary rotation sprites use one H-high row per group. Keep the same layout in all alternate and preview textures. Menu icons use the base source rectangle, not a composite of both layers.

### TextureVariants (v2.1.0)

`Enabled` defaults to false. `Textures` contains 1–63 unique nonempty game asset names when enabled (load them using CP `Load`). The normal `Data/Furniture` texture is implicitly variant 1; the list begins at variant 2. All textures must match the base sprite layout, including rotation variants and tank layers. Rotation and texture selections are independent and saved with the furniture.

During placement, right-click cycles enabled rotation variants; Shift + right-click cycles enabled texture variants by default. The modifier is configurable in T's Core GMCM (`TextureVariantsModifierKey`). If rotation variants are disabled, normal rotation behavior remains available. Shift + Space (`VariantsResetModifierKey`, configurable) resets both enabled selections to variant 1 without changing contents. It targets held furniture first, otherwise placed furniture under the cursor, while the player is free to act. It does not operate in menus or display a reset notification.

### Variant notifications (v2.1.0)

Both `RotationVariants` and `TextureVariants` accept `Notifications`, a dictionary keyed by 1-based variant number. Each entry has `Show` (default false) and `Text` (required and nonblank when Show is true). CP i18n tokens can be used. Right-click changes display the configured notification above the toolbar for about two seconds; a new change replaces or clears the previous message. Missing entries do not display a notification.

### PreviewTexture, FitInMenu and MenuLabel (v2.1.0)

- `PreviewTexture`: optional game texture asset name for menu icons and placement previews. Placed furniture uses its normal selected texture. `TextureVariants.PreviewTextures` can override this per 1-based texture number, including 1. Placement uses the selected texture number; menus always use number 1. Missing/blank overrides use the common preview; without a preview, placement uses the selected normal texture and menus use the base texture. Use matching sprite dimensions and atlas layout.
- `FitInMenu`: default false. When true, reduces the furniture image to fit within a 56 × 56 logical-pixel area in the menu slot without enlarging small icons. Does not change placement or collision.
- `MenuLabel`: optional menu-only text overlay, independent of furniture image scaling. `Text` omitted or blank hides the label. `Position` is `BottomLeft` (default, also fallback for unknown values) or `Center`. `Scale` defaults to 1; positive values are capped to fit the slot. `Color` defaults to `#FFFFFF`, `OutlineColor` to `#000000`; use MonoGame named colors or `#RRGGBB`. `Opacity` defaults to 1, clamped to 0–1. Labels follow menu dimming. Use short text supported by the game font; line breaks become spaces.

### Fish tank example (v2.1.0)

```json
{
  "Action": "EditData",
  "Target": "TsCore/CustomFurniture",
  "Entries": {
    "YourModId_Tank": {
      "Type": "FishTank",
      "FishArea": { "X": 5, "Y": 16, "Width": 39, "Height": 29 },
      "FishTankLayers": { "Enabled": true },
      "FishTankLight": false,
      "FishTankCapacity": { "Swim": 5, "Ground": 2, "Decoration": 2 },
      "RotationVariants": {
        "Enabled": true, "Count": 2, "Columns": 2,
        "FishAreas": { "2": { "X": 5, "Y": 16, "Width": 39, "Height": 39 } },
        "Notifications": { "2": { "Show": true, "Text": "Low tank" } }
      },
      "TextureVariants": {
        "Enabled": true,
        "Textures": ["Mods/YourModId/TankBlue"],
        "PreviewTextures": { "2": "Mods/YourModId/TankBluePreview" },
        "Notifications": { "1": { "Show": true, "Text": "Default color" } }
      },
      "PreviewTexture": "Mods/YourModId/TankPreview",
      "FitInMenu": true,
      "MenuLabel": { "Text": "3", "Position": "Center", "Scale": 2, "Color": "White", "OutlineColor": "Black", "Opacity": 1 }
    }
  }
}
```

This assumes a 48 × 64 source rectangle and two layered variants, requiring 96 × 128 textures. Register the tank in `Data/Furniture` and load all referenced assets separately. Adjust coordinates and capacities for your actual furniture. Custom descriptions wrap at 480 pixels in v2.1.0; explicit `\n` remains supported.

## Related guide

To replace older furniture IDs in existing saves, see [Migration System — Furniture Migration](ModderGuide_MigrationSystem.md#furniture-migration-v207).

## v2.1.2 PublicAccessTV Compatibility

Fixed an issue preventing PublicAccessTV's added TV channels from appearing. The Custom Furniture definitions and existing TV interactions are unchanged. See [Other Features](ModderGuide_OtherFeatures.md#compatibility-and-game-fixes).

## v2.1.5 PreciseFurniture compatibility

The `FishArea` display bounds are applied after PreciseFurniture recalculates the tank bounds, using the moved furniture's bounding box. Fish and decorations therefore follow pixel-level furniture placement. Per-rotation `RotationVariants.FishAreas` still work as before. No Content Pack definition changes are required.

## v2.1.6 furniture compatibility

- PreciseFurniture: corrected `TileProperties` Action and Interaction detection for furniture moved away from tile boundaries. The moved collision bounds are used to calculate relative tile coordinates. When the cursor is in the queried tile, its actual pixel position is used; other checks retain the normal tile-center behavior.
- Weapons on Display: custom furniture Actions are checked first, and the held-item positioning adjustment for `Table` and `ItemOffset` is applied to Weapons on Display 1.0.5's custom drawing code. If that mod changes its drawing implementation, the draw compatibility patch may be skipped with a warning.
- No Content Pack definition changes are required.

## Rendering fish without furniture (v2.1.6)

To display fish and decorations directly on maps instead of placing a fish tank, use [Custom Fish Areas](ModderGuide_CustomFishAreas.md). This uses the separate `TsCore/CustomFishAreas` asset, whose `FishArea` coordinates are absolute map tiles rather than source-texture pixels.
