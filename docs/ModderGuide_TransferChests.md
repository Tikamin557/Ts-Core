# Transfer Chests (v2.1.8)

← [Modder Guide](ModderGuide.md) | [README](../README.md)

A map-defined shared Transfer Chest sends items to a farmhouse after a configurable number of game days. A temporary, take-only Delivery Chest appears at the destination. No C# code is required. Set the T's Core dependency's `MinimumVersion` to `2.1.8`.

## Map properties

Set the following map-level string property in Tiled or through Content Patcher `EditMap` / `MapProperties`:

```text
TsCoreTransferChest = X Y Destination Days
```

| Field | Meaning |
|---|---|
| X Y | Zero-based tile coordinates on the source map. |
| Destination | `Valley` = host player's farmhouse; `Island` = restored Ginger Island farmhouse. Case-insensitive. |
| Days | Number of game days after the first deposit. Non-negative integer; 0 is treated as 1. |

Comma-separate multiple definitions. Duplicate coordinates use the first definition. Choose unobstructed, dry, passable Back tiles with no Buildings, Front or AlwaysFront tile, warp, existing objects or other obstruction. Existing objects are never overwritten; blocked source positions are checked again.

## Content Patcher example

Add this patch to the `Changes` array, replacing the map name and coordinates with your own:

```json
{
    "Action": "EditMap",
    "Target": "Maps/Custom_ExampleCave",
    "MapProperties": {
        "TsCoreTransferChest": "5 8 Valley 1, 8 8 Island 2",
        "TsCoreTransferChestMessage": "Example.Mod_CargoArrived",
        "TsCoreTransferChestLostAndFoundMessage": "Example.Mod_CargoLostAndFound"
    }
}
```

Optional message properties are keys in `Strings/StringsFromMaps` (not literal text or full asset paths). Register localized strings through Content Patcher:

```json
{
    "Action": "EditData",
    "Target": "Strings/StringsFromMaps",
    "Entries": {
        "Example.Mod_CargoArrived": "{{i18n:cargo.arrived}}",
        "Example.Mod_CargoLostAndFound": "{{i18n:cargo.lostAndFound}}"
    }
}
```

Provide the matching i18n keys in your pack. If omitted, empty or unresolved, T's Core uses its own localized default messages.

## Delivery lifecycle

- The first deposit starts the timer for that chest. Later deposits share the existing deadline; removing all items clears the timer. Items may be withdrawn before delivery.
- On or after the due day, the host moves the actual items into a receiving chest at the chosen home, merging compatible stacks within capacity. An existing receiving chest for that destination is reused. Boxes in use are processed after their locks are released.
- The receiving chest is placed on safe, reachable floor near the entry where it will not block access to other floor tiles. It only permits withdrawal and disappears when emptied.
- If the home is unavailable, no safe tile exists, or the chest cannot hold all items, remaining cargo goes to the standard Lost and Found box at the Mayor's Manor. The applicable notification is shown. This is also the fallback if a source definition is removed or its destination/delay changes: previous cargo is moved to Lost and Found before that old box is removed.
- The host handles placement and delivery for shared chests in multiplayer. Chest contents and deadlines are saved with the game's chest data; no separate cargo item definitions are required.

Source and receiving chests use the normal chest menu with special appearance and information, but color customization and removal are restricted. They are not ordinary storage chest items to be spawned through CustomObjectSpawns.

## Custom texture

The content asset `Mods/Tikamin557.TsCore/TransferChest` can be replaced through `Load` or `EditImage`. It must be exactly 96×32 pixels, following the vanilla chest layout (16×32 body plus five lid frames). A failed or incorrectly sized texture falls back to the original chest image.

```json
{
    "Action": "Load",
    "Target": "Mods/Tikamin557.TsCore/TransferChest",
    "FromFile": "assets/TransferChest.png"
}
```

← [Map Properties](ModderGuide_MapProperties.md) | [Modder Guide](ModderGuide.md)
