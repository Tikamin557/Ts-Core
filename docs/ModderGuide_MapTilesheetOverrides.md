# Map Tilesheet Overrides (v2.1.8)

← [Modder Guide](ModderGuide.md) | [README](../README.md)

Change a tilesheet's image for an individual location without replacing the map or changing tile indices, properties, layers or animations. Requires T's Core 2.1.8 or later.

## Content Patcher registration

Add an EditData patch to the Content Pack's `Changes` array:

```json
{
    "Action": "EditData",
    "Target": "TsCore/MapTilesheetOverrides",
    "Entries": {
        "Example.Mod_CaveTiles": {
            "Location": "Custom_ExampleCave",
            "TilesheetId": "z_cave",
            "Texture": "Mods/Example.Mod/CaveTiles"
        }
    }
}
```

| Field | Description |
|---|---|
| Location | Internal location name (NameOrUniqueName), not a map asset or display name. |
| TilesheetId | ID of the tilesheet defined in the actual map, not its image filename. |
| Texture | Game content texture asset, vanilla or supplied by a mod. |

Use unique entry keys. Location and tilesheet IDs are matched case-insensitively. If multiple entries target the same tilesheet in the current location, the last matching entry wins. For the custom asset above, include a Load patch:

```json
{
    "Action": "Load",
    "Target": "Mods/Example.Mod/CaveTiles",
    "FromFile": "assets/CaveTiles.png"
}
```

For vanilla assets, specify their game content names directly; no additional Load patch is required. Content Patcher conditions and tokens can be used to switch the definition.

## Image requirements and behavior

- Keep the original tilesheet pixel width (tile columns/layout including any spacing/margins). The replacement height need not equal the original height if all used tile image bounds fit.
- Every tile actually used by the map's layers, including every animation frame, must fit the replacement texture. Keep the same tile layout/indices, not just the same image size.
- Only the visual image source changes; map properties and game collision remain based on the original map. An invalid texture or image size logs a warning and restores the original image.
- Definitions apply to the current location; changing location or removing the override restores the original image when no longer needed. Content invalidation/reloading refreshes the override. Use `tsRLD YourName.MyContentPack` for iterative development where appropriate.

← [Map Properties](ModderGuide_MapProperties.md) | [Modder Guide](ModderGuide.md)
