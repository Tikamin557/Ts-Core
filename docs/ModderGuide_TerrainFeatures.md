# Terrain Features Management (v1.9.5)

T's Core includes an in-game **Terrain Features** management menu. Starting in v2.1.1, Content Packs can also add operation buttons to their own GMCM menus.

## Opening the menu

- Load a save and press the **Terrain Features Menu** key (default: `L`). The key can be changed or disabled in T's Core's Generic Mod Config Menu.
- Alternatively, assign **Terrain Features** from **Mod Features** in T's Core's Shortcut Panel.
- The menu is available to the host/main player while a save is loaded and no other menu is open.

## Selecting an area and targets

Choose either the **current location** or **all outdoor locations plus the current location**. The second option can affect many maps, so check the scope before proceeding.

You can select individual targets or use the **All**, **Resource Clumps**, **Objects**, and **Terrain Features** group options. The 17 target types are:

| Group | Targets |
|---|---|
| Terrain features | Bush, Tree, Grass, Path, Crop, Tilled Soil |
| Objects | Weeds, Twig, Rock, Forage, Fence |
| Resource clumps | Stump, Log, Boulder |
| Group selections | Resource Clumps, Objects, Terrain Features |

**All** selects all 17 entries, including the group selections.

The selected targets and area scope are saved in T's Core's `TerrainFeaturesConfig.json` and restored when the menu is reopened.

## Operations

| Operation | Behavior |
|---|---|
| **Clear** | Removes selected features and objects from the chosen location(s). |
| **Generate** | Attempts to add selected features from a newly generated source location, only where placement is possible. |
| **Reset** | Clears selected targets, then restores their initial/generated state from a newly generated source location. |

Each operation requires confirmation before it runs. A result message reports successful and failed locations.

> **Caution:** Clear and Reset can remove existing terrain features, objects, crops, or placed items depending on the targets selected. Save your game before using them. Generate and Reset depend on whether T's Core can create a suitable source location; they may fail for some custom maps. This feature does not guarantee restoration of manually placed items.

## For mod authors

No registration is needed to use the normal player menu. Starting in v2.1.1, `TsCore/TerrainFeaturesButtons` lets Content Packs add terrain management buttons to their own GMCM menus. This is a data asset, not a public C# API.

<a id="terrain-features-buttons"></a>

### TsCore/TerrainFeaturesButtons (v2.1.1)

No dummy ConfigSchema field is required. With GMCM installed, use an `EditData` patch like the following.

### Content Patcher Example

```json
{
  "Action": "EditData",
  "Target": "TsCore/TerrainFeaturesButtons",
  "Entries": {
    "{{ModId}}_ResetBushes": {
      "ContentPackId": "{{ModId}}",
      "GMCM_Name": "{{i18n:reset-bushes.name}}",
      "GMCM_Description": "{{i18n:reset-bushes.description}}",
      "GMCM_Button": "{{i18n:reset-bushes.button}}",
      "Locations": "Custom_MyForest, Custom_MyForest2",
      "LocationDisplayNames": {
        "Custom_MyForest": "{{i18n:location.forest}}",
        "Custom_MyForest2": "{{i18n:location.forest2}}"
      },
      "Targets": "Bush",
      "Operation": "Reset",
      "AfterField": "EnableForest"
    }
  }
}
```

`AfterField` is optional. If the example config field `EnableForest` does not exist, the button is appended to the menu. Example translations (`i18n/default.json`):

```json
{
  "reset-bushes.name": "Reset Bushes",
  "reset-bushes.description": "Restore bushes in the selected forests to their initial map layout.",
  "reset-bushes.button": "Reset",
  "location.forest": "Forest",
  "location.forest2": "Forest Depths"
}
```

### Definition Fields

| Field | Required | Description |
|---|---|---|
| `ContentPackId` | Yes | UniqueID of the Content Pack whose GMCM receives the button. |
| `Locations` | Yes | Comma-separated internal location IDs (NameOrUniqueName). |
| `Targets` | Yes | Comma-separated target identifiers. |
| `Operation` | Yes | Reset, Clear, or Generate. |
| `LocationDisplayNames` | No | Dictionary from location ID to confirmation-screen display name. |
| `GMCM_Name` | No | GMCM option name. |
| `GMCM_Description` | No | Option description. |
| `GMCM_Button` | No | Button label. |
| `GMCM_WorldRequired` | No | Hover text when a save is not ready or normal play is unavailable. |
| `GMCM_HostRequired` | No | Hover text for non-host players. |
| `GMCM_LocationRequired` | No | Hover text when a target location is missing. |
| `BeforeField` | No | Insert before the specified config field. |
| `AfterField` | No | Insert after the specified config field. |

Omitted or blank `GMCM_` fields use T's Core's built-in translations. Content Patcher i18n tokens can be used. `BeforeField` takes precedence over `AfterField`; if neither is specified or the selected field is not found, the button is appended. Content Packs without a ConfigSchema can also register buttons.

`LocationDisplayNames` is used only in the confirmation screen. Always use actual location IDs in `Locations`. Dictionary keys are case-insensitive; omitted or blank display names fall back to the ID. Display names may contain commas.

### Target Identifiers

| Group | Identifiers |
|---|---|
| Terrain features | `Bush`, `Tree`, `Grass`, `Path`, `Crop`, `TilledSoil` |
| Objects | `Weeds`, `Twig`, `Rock`, `Forage`, `Fence` |
| Resource clumps | `Stump`, `Log`, `Boulder` |
| Group selections | `ResourceClump`, `Object`, `TFeature` |

`Locations` and `Targets` accept comma-separated values, with whitespace trimmed and duplicates removed. Target and operation names are case-insensitive. Numeric enum values and `All` are not accepted as target identifiers. Group selections may remove more than individual targets.

### Availability and Behavior

- Only the host/main player with a loaded save can execute a button. Buttons are disabled at the title screen, for farmhands, during events or minigames, for invalid definitions, or if any requested location is missing.
- The player does not need to be in a target location. Multiple locations can be processed in one operation.
- A confirmation screen shows the targets and operation, with execute and cancel options. Conditions are rechecked before execution, and successful/failed location counts are reported. The screen returns to the originating GMCM without forcing unsaved config values to be saved.
- The buttons are independent of the Terrain Features keybind and Shortcut Panel settings. Multiple buttons can be registered.
- Use `tscore_cp_reload <ContentPackId>` after editing definitions. Game language changes are also supported.

The buttons reuse the normal Terrain Features management operations and their limitations. See Operations above for Reset, Clear, and Generate. Some features, including resource clump generation, depend on the source location and location-specific behavior. Reset and Clear can remove player-placed items or crops; a failed operation does not guarantee automatic restoration. Specify only the targets you intend to modify.

← [Back to Modder Guide](ModderGuide.md)

← [Back to README](../README.md)
