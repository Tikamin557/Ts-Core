# Custom Objects — Spawns and Drops (v2.1.8)

← [Modder Guide](ModderGuide.md) | [README](../README.md)

T's Core introduced two Content Patcher Data Assets in v2.1.2 and expanded spawning in v2.1.4, v2.1.5 and v2.1.8:

- `TsCore/CustomObjectSpawns`: daily or one-time spawning of breakable Objects, forage, barrels, crates, storage chests, treasure chests, BigCraftable equipment, and large resource clumps in configurable areas.
- `TsCore/CustomObjectDrops`: additional item drops when supported Objects are destroyed.

The systems are independent. Additional drops can also be configured for supported Objects which were not spawned by T's Core. No C# code is required. The original breakable Object spawning and additional drops require v2.1.2 or later. For the new v2.1.4 features described below, set `MinimumVersion: "2.1.4"` on the T's Core dependency in your Content Pack's manifest. Use `MinimumVersion: "2.1.5"` when using the v2.1.5 features.

For v2.1.8 features, set `MinimumVersion: "2.1.8"` on the dependency.

## Contents

- [CustomObjectSpawns](#customobjectspawns)
    - [Scheduled resets](#scheduled-resets)
    - [Forage spawning](#forage-spawning)
    - [Breakable barrels and crates](#breakable-containers)
    - [Storage chests and treasure chests](#chests)
    - [BigCraftable equipment and removal protection](#equipment-spawning)
    - [Large resource clumps](#resource-clumps)
    - [One-time spawning](#one-time-spawning)
- [CustomObjectDrops](#customobjectdrops)
- [Supported Object names](#supported-object-names)
- [Seasonal weeds](#seasonal-weeds)

<a id="customobjectspawns"></a>

## CustomObjectSpawns

At the start of each day, after Content Patcher's normal daily updates, T's Core processes the current definitions. Only the host's primary screen performs spawning in multiplayer. Spawning does not remove or replace existing Objects (the optional end-of-day forage cleanup is described below).

### Content Patcher registration example

Add an `EditData` patch to `Changes` in `content.json` (or an included JSON file). Replace the example entry ID, internal Location name, and coordinates with those for your own mod. Entry IDs should be unique across Content Packs.

```json
{
    "Action": "EditData",
    "Target": "TsCore/CustomObjectSpawns",
    "Entries": {
        "Example.Mod_RiverSpawns": {
            "Location": "Custom_ExampleRiver",
            "MaxCount": 20,
            "Areas": [
                {
                    "StartX": 10,
                    "StartY": 5,
                    "EndX": 20,
                    "EndY": 12,
                    "AllowedTileTypes": [
                        "Dirt",
                        "Grass"
                    ],
                    "MaxCount": 12,
                    "SpawnAmounts": [
                        {
                            "Amount": 0,
                            "Weight": 20
                        },
                        {
                            "Amount": 2,
                            "Weight": 50
                        },
                        {
                            "Amount": 4,
                            "Weight": 30
                        }
                    ],
                    "Items": [
                        {
                            "Item": "Stone",
                            "Weight": 60
                        },
                        {
                            "Item": "ClayNode",
                            "Weight": 25,
                            "MaxCount": 4
                        },
                        {
                            "Item": "Weeds",
                            "Weight": 15
                        }
                    ]
                },
                {
                    "StartX": 22,
                    "StartY": 5,
                    "EndX": 26,
                    "EndY": 10,
                    "AllowedTileTypes": [
                        "All"
                    ],
                    "MaxCount": 8,
                    "SpawnAmounts": [
                        {
                            "Amount": 2
                        }
                    ],
                    "Items": [
                        {
                            "Item": "Twig"
                        }
                    ]
                }
            ]
        }
    }
}
```

### Definition properties

| Property | Default | Description |
|---|---|---|
| `Location` | Required | Internal name of the target Location, not the map asset path or translated display name. |
| `MaxCount` | Unlimited | Maximum number of existing Objects whose IDs match any valid `Items` entry in this definition, across the entire Location (including outside the defined areas). |
| `SpawnOnce` | `false` | Spawn only on the first day with at least one successful placement, tracked by Location and definition key (v2.1.4). |
| `ResetTiming` | `None` | Reset schedule, overridable per Item (v2.1.8). |
| `Areas` | Required | One or more area definitions, processed in list order. |

### Area properties (`Areas`)

| Property | Default | Description |
|---|---|---|
| `StartX`, `StartY`, `EndX`, `EndY` | Entire Back layer | Inclusive rectangular tile coordinates. Specify all four or omit all four. Bounds are clipped to the map; reversed or empty areas are ignored. |
| `AllowedTileTypes` | All | List of allowed `Type` values on the Back layer. `All` allows any Type; `None` allows a missing Type. Omitted or `null` means all Types; an empty list permits none. Type values are case-sensitive except `All`. |
| `AllowWaterTiles` | `false` | Allow spawning on walkable water tiles (v2.1.8). |
| `IgnoreFrontLayers` | None | Exact decorative layer names excluded from the spawn layer check (v2.1.4). |
| `RemoveForageAtDayEnd` | `false` | Legacy end-of-day forage cleanup, retained for compatibility. Prefer `ResetTiming: "Daily"` for new definitions. |
| `ContainerDrops` | Normal drops | Independent drop entries for each generated barrel/crate (v2.1.4). |
| `MaxCount` | Unlimited | Maximum combined count of matching Objects within this area. |
| `SpawnAmounts` | Required | Weighted choices for how many new Objects to attempt to spawn each day. |
| `Items` | Required | Weighted choices for the Object to spawn, selected separately for each new Object. |

### Spawn amount and Item properties

| List | Property | Default | Description |
|---|---|---|---|
| `SpawnAmounts` | `Amount` | `0` | Non-negative number of new Objects to attempt to spawn; `0` means no spawning for the area that day. |
| `SpawnAmounts` | `Weight` | `1` | Relative selection weight. |
| `Items` | `Item` | Exclusive with `ForageItemId` | Supported individual/group name from the [Object name list](#supported-object-names), or spawn-only barrel/crate/chest name below; v2.1.5 also accepts qualified BigCraftable IDs (`(BC)ID`) and large resource clump names. |
| `Items` | `ForageItemId` | Exclusive with `Item` | Qualified Object ID to spawn as forage (v2.1.4). |
| `Items` | `ChestContents` | Empty for storage chests | Initial contents; treasure chests select one weighted reward starting in v2.1.8. |
| `Items` | `PreventRemoval` | `false` | Protect generated BigCraftables and chests from tool removal and explosions (v2.1.5). |
| `Items` | `CanBreakAfterOpen` | `false` | Allow a TreasureChest to be destroyed after its reward is claimed (v2.1.4). |
| `Items` | `LightUntilOpened` | `0` | Light type number, active only until opened (v2.1.8). |
| `Items` | `ResetTiming` | Inherit definition | Per-item reset schedule; None disables scheduled reset. |
| `Items` | `Weight` | `1` | Relative selection weight for the name (not for each ID in the group). |
| `Items` | `MaxCount` | Unlimited | Maximum combined existing count of all IDs belonging to this name within the area. |

Weights must be finite and non-negative; `0` excludes a choice from selection. The sum does not need to be 100. For example, `SpawnAmounts` weights 20/50/30 in the sample give a 20% chance of no new Objects, a 50% chance of attempting two, and a 30% chance of attempting four. At least one eligible positive-weight choice is needed. Group variants are chosen uniformly from the eligible IDs after the name is selected. Duplicate Item names within an area are ignored after the first accepted name.

`MaxCount` limits the existing matching Objects, not the daily spawn amount. Omit it (or use `null`) for no limit; `0` prevents additional spawning for that scope. Existing Objects of matching IDs count regardless of origin or season. For each definition, overlapping areas and overlapping individual/group names are counted without duplicating physical Objects and all applicable limits are respected; separate definition entries are processed independently. Reaching a limit does not remove any existing Objects. The actual spawn count can be lower than the selected amount when there are not enough eligible tiles or Items.

### Eligible tiles

A tile must have a tile on `Back`. Additional `Back` layers with a numeric suffix (such as `Back2` or `Back-1`) are allowed, but other layers normally block spawning. `IgnoreFrontLayers` accepts exact, case-sensitive layer names. Named layers starting with `Front` or `AlwaysFront` are ignored for all spawn candidates; named numbered `Buildings` layers (e.g. `Buildings2`, `Buildings7`) are ignored only for forage candidates. The base `Buildings` layer cannot be ignored.

The Back Type filter still applies. Water (unless `AllowWaterTiles: true`), impassable tiles, existing Objects, terrain features, resource clumps, occupied tiles and extended BigCraftable collision areas are excluded. A location which is not loaded as a game Location, or lacks a Back layer, is skipped. Regular trees and other TerrainFeatures are not supported for spawning. The large resource clumps listed below are supported starting in v2.1.5.

<a id="scheduled-resets"></a>

### Scheduled resets and water tiles (v2.1.8)

Set `ResetTiming` on the definition (outside `Areas`) or override it on each entry in `Items`.

| Value | Next reset |
|---|---|
| `None` | No scheduled reset (default). |
| `Daily` | Next day. |
| `Weekly` or `Monday` | Next Monday. |
| `Tuesday` through `Sunday` | Next specified weekday. |
| `Monthly` or `Seasonal` | First day of the next season. |

Values are case-insensitive. If an item is spawned on the reset day, its next reset is in the following cycle. `SpawnOnce: true` takes priority and disables scheduled resets. The schedule is recorded on successful placement and persists in the save. Only tracked objects/clumps remaining at their original locations are removed before the scheduled day; existing unrelated objects and replacements are not removed. Removal is not a normal break action and creates no drops. New spawns then follow the usual daily weights, amounts and limits; a reset does not guarantee a new object.

**Important:** Resetting a storage chest or equipment also removes its contents; use `ResetTiming: "None"` for items players may use for storage or processing. Changing a schedule does not retroactively reschedule already tracked spawns. The legacy `RemoveForageAtDayEnd` area option remains supported for forage; omit it when using the new system to avoid unintended cleanup.

Example definition entry (inside the `Entries` of an EditData patch for `TsCore/CustomObjectSpawns`):

```json
"Example.Mod_CaveReset": {
    "Location": "Custom_ExampleCave",
    "ResetTiming": "Daily",
    "Areas": [
        {
            "StartX": 5, "StartY": 5, "EndX": 10, "EndY": 10,
            "AllowWaterTiles": true,
            "SpawnAmounts": [{ "Amount": 3 }],
            "Items": [
                { "Item": "Stone", "Weight": 8 },
                { "ForageItemId": "(O)16", "Weight": 2, "ResetTiming": "Weekly" }
            ]
        }
    ]
}
```

`AllowWaterTiles` belongs to the area, not individual Items. It only removes the water exclusion; all other collision, passability and layer checks remain. To prevent dropped items from sinking, separately set `TsCorePreventDebrisSinking: T` on the relevant Back tiles (see [Map Properties](ModderGuide_MapProperties.md#tscorepreventdebrissinking)).

<a id="forage-spawning"></a>

### Forage spawning (v2.1.4)

Use `ForageItemId` instead of `Item` to spawn a pickable Object. Use a valid qualified Object ID starting with `(O)`, including supported custom Objects registered in game data. Do not specify both fields in one entry. The Object is marked as spawned forage and can be picked up; it is not a placed storage item or a general-purpose BigCraftable.

```json
{
    "Action": "EditData",
    "Target": "TsCore/CustomObjectSpawns",
    "Entries": {
        "Example.Mod_CaveForage": {
            "Location": "Custom_ExampleCave",
            "ResetTiming": "Daily",
            "Areas": [
                {
                    "StartX": 5,
                    "StartY": 5,
                    "EndX": 10,
                    "EndY": 8,
                    "AllowedTileTypes": [
                        "All"
                    ],
                    "IgnoreFrontLayers": [
                        "Front2",
                        "Buildings2"
                    ],
                    "MaxCount": 1,
                    "SpawnAmounts": [
                        {
                            "Amount": 1
                        }
                    ],
                    "Items": [
                        {
                            "ForageItemId": "(O)16",
                            "Weight": 1
                        },
                        {
                            "ForageItemId": "(O)18",
                            "Weight": 1
                        }
                    ]
                }
            ]
        }
    }
}
```

This creates up to one forage item, choosing Wild Horseradish or Daffodil with equal weights. `ResetTiming: "Daily"` removes remaining scheduled spawns at day end so the next day can roll again. The legacy `RemoveForageAtDayEnd` option remains supported.

<a id="breakable-containers"></a>

### Breakable barrels and crates (v2.1.4)

Use `MineBarrel` or `MineCrate` in `Items[].Item` to create mine-style breakable containers. These are distinct names for spawn counts, even though the game uses the same base Object ID. Their appearance, durability and breaking behavior persist across save/reload.

`ContainerDrops` belongs to the area, not to individual Items entries. Each entry is rolled independently when each new barrel or crate is created, so a container can hold multiple rewards or none. The results are saved and released once when destroyed by tools or explosions.

| Property | Default | Description |
|---|---|---|
| `ItemId` | Required | Valid item ID (qualified ID recommended). |
| `Amount` | `1` | Positive item count. |
| `Chance` | `1` | Independent probability from 0 to 1 inclusive (not a relative weight). |

Omit `ContainerDrops` or set it to `null` for the game's normal container drops. An explicitly empty list gives no drops. A configured list replaces the container's normal drop selection, unlike `CustomObjectDrops` which adds extra drops to supported ordinary breakable Objects. Invalid container drop entries invalidate the area.

```json
{
    "Action": "EditData",
    "Target": "TsCore/CustomObjectSpawns",
    "Entries": {
        "Example.Mod_CaveContainers": {
            "Location": "Custom_ExampleCave",
            "Areas": [
                {
                    "StartX": 12,
                    "StartY": 5,
                    "EndX": 16,
                    "EndY": 8,
                    "AllowedTileTypes": [
                        "All"
                    ],
                    "MaxCount": 4,
                    "SpawnAmounts": [
                        {
                            "Amount": 2
                        }
                    ],
                    "ContainerDrops": [
                        {
                            "ItemId": "(O)388",
                            "Amount": 5,
                            "Chance": 1
                        },
                        {
                            "ItemId": "(O)390",
                            "Amount": 3,
                            "Chance": 0.25
                        }
                    ],
                    "Items": [
                        {
                            "Item": "MineBarrel",
                            "Weight": 1
                        },
                        {
                            "Item": "MineCrate",
                            "Weight": 1
                        }
                    ]
                }
            ]
        }
    }
}
```

In this example, each generated barrel/crate contains five Wood and independently has a 25% chance to contain three Stone as well. Changing the definition does not reroll the saved contents of existing containers.

<a id="chests"></a>

### Storage chests and treasure chests (v2.1.4)

The following names are supported in `Items[].Item` for spawning only:

| Name | Type / ID |
|---|---|
| `Chest` | Wooden chest, `(BC)130` |
| `StoneChest` | Stone chest, `(BC)232` |
| `BigChest` | Big chest, `(BC)BigChest` |
| `BigStoneChest` | Big stone chest, `(BC)BigStoneChest` |
| `TreasureChest` | Mine-style one-time reward chest |

`ChestContents` belongs to each chest Item entry. Each element specifies a valid fully qualified `ItemId` and a positive `Amount` (default 1). Normal storage chests can contain multiple entries or be empty; their contents must fit the vanilla chest capacity. Stacks are split at the item's maximum stack size. Storage chests retain normal storage and interaction behavior.

Starting in v2.1.8, a `TreasureChest` can specify multiple reward candidates and selects exactly one at creation. Each eligible reward amount must fit one stack. Interacting with it grants its reward once, with the normal held-up-item behavior rather than opening storage or affecting mine progression. If the player's inventory cannot accept the reward, it remains in the chest. Opened chests remain visually open across save/reload and cannot accept items.

By default a treasure chest cannot be destroyed. Set `CanBreakAfterOpen: true` to allow destruction by heavy-hitting tools or explosions only after claiming the reward; the chest itself does not drop as an item. The setting is synchronized for existing treasure chests when the asset changes, on load and at day start, as long as their original definition and area can still be matched. Keep the entry ID and area list order stable. If the definition is absent (e.g. a Content Patcher `When` condition is false), the saved setting is retained. Changing the definition does not refill an opened chest or replace its reward.

#### Weighted rewards and unopened lights (v2.1.8)

`ChestContents[].Weight` defaults to 1; finite non-negative weights are relative, and 0 excludes a candidate. At least one positive-weight candidate is required. One reward is selected when the chest is created, not when opened. `Amount` is the selected reward's stack size. Normal storage chests do not use these weights. `LightUntilOpened` uses the same numeric light type as the map's vanilla `Light` property; valid light types are 1, 2 and 4–10; omit it or use 0 for no light. The light disappears when the reward is taken and the setting is synchronized with matching existing chests, without refilling them.

Example Item (90% gold ore, 10% diamond):

```json
{
    "Item": "TreasureChest",
    "CanBreakAfterOpen": true,
    "LightUntilOpened": 1,
    "ChestContents": [
        { "ItemId": "(O)384", "Amount": 5, "Weight": 90 },
        { "ItemId": "(O)72", "Amount": 1, "Weight": 10 }
    ]
}
```

```json
{
    "Action": "EditData",
    "Target": "TsCore/CustomObjectSpawns",
    "Entries": {
        "Example.Mod_CaveRewards": {
            "Location": "Custom_ExampleCave",
            "SpawnOnce": true,
            "Areas": [
                {
                    "StartX": 20,
                    "StartY": 5,
                    "EndX": 20,
                    "EndY": 5,
                    "AllowedTileTypes": [
                        "All"
                    ],
                    "SpawnAmounts": [
                        {
                            "Amount": 1
                        }
                    ],
                    "Items": [
                        {
                            "Item": "BigStoneChest",
                            "ChestContents": [
                                {
                                    "ItemId": "(BC)163",
                                    "Amount": 4
                                },
                                {
                                    "ItemId": "(O)388",
                                    "Amount": 10
                                }
                            ]
                        }
                    ]
                },
                {
                    "StartX": 22,
                    "StartY": 5,
                    "EndX": 22,
                    "EndY": 5,
                    "AllowedTileTypes": [
                        "All"
                    ],
                    "SpawnAmounts": [
                        {
                            "Amount": 1
                        }
                    ],
                    "Items": [
                        {
                            "Item": "TreasureChest",
                            "ChestContents": [
                                {
                                    "ItemId": "(O)72",
                                    "Amount": 1
                                }
                            ],
                            "CanBreakAfterOpen": true
                        }
                    ]
                }
            ]
        }
    }
}
```

This example attempts to place a big stone chest containing four Casks and ten Wood and a separate treasure chest containing one Diamond, each at a fixed tile. The definition uses `SpawnOnce`, so choose separate definition IDs if each chest must be retried independently when its tile is blocked.

<a id="equipment-spawning"></a>

### BigCraftable equipment and removal protection (v2.1.5)

Use a valid qualified BigCraftable ID in `Items[].Item` (for example, `(BC)13` for a Furnace). The item is spawned as placed equipment. To initialize storage or reward chest contents, use the dedicated chest names and `ChestContents` described above.

Set `PreventRemoval: true` to protect generated equipment, storage chests and treasure chests from tool removal and explosions. Normal machine use and chest access remain available. The default is `false`, preserving the previous behavior. For treasure chests, protection takes precedence over `CanBreakAfterOpen: true`. This option does not protect ordinary breakable Objects, forage, barrels/crates, fruit trees or resource clumps.

The current protection setting is synchronized for matching existing equipment after save load, after asset invalidation and before daily spawning. Switching it back to `false` restores the original removal flags without replacing the equipment, changing its contents or processing state, moving it or resetting spawn history. Keep the definition key, area order, item ID and bounds stable. If a definition is absent or the match is ambiguous, its saved protection state is retained.

Previously placed fixed equipment (including equipment from FTM) can also be adopted when a definition uses `SpawnOnce: true`, exactly one area and one Item, identical start/end coordinates, and uniquely matches the existing item's ID and position. Equipment with no recorded spawn history is adopted only when protection is requested or the equipment was already marked as protected. Adopted equipment is recorded as already spawned. Use fixed coordinates deliberately to avoid adopting unintended equipment.

The following EditData patch spawns a fixed, protected Furnace.


```json
{
    "Action": "EditData",
    "Target": "TsCore/CustomObjectSpawns",
    "Entries": {
        "Example.Mod_FixedFurnace": {
            "Location": "Custom_ExampleCave",
            "SpawnOnce": true,
            "Areas": [
                {
                    "StartX": 10,
                    "StartY": 5,
                    "EndX": 10,
                    "EndY": 5,
                    "SpawnAmounts": [
                        {
                            "Amount": 1
                        }
                    ],
                    "Items": [
                        {
                            "Item": "(BC)13",
                            "PreventRemoval": true
                        }
                    ]
                }
            ]
        }
    }
}
```

<a id="resource-clumps"></a>

### Large resource clumps (v2.1.5)

Use one of these case-insensitive names in `Items[].Item`:

| Name | Type |
|---|---|
| `Boulder` | Large boulder |
| `Stump` | Large stump |
| `HollowLog` | Large log |
| `Meteorite` | Meteorite |

Each is a 2×2 ResourceClump anchored at its top-left tile. All four tiles must fit inside the area and pass the normal spawn checks, including allowed Back types, layers and occupancy. Existing matching resource clumps count towards the limits; area counts use their top-left tile. Destruction and drops follow vanilla behavior; neither `PreventRemoval` nor `CustomObjectDrops` applies.

This example attempts to spawn zero or one boulder each morning with equal weights, up to two existing boulders in the specified Stone-tile area.


```json
{
    "Action": "EditData",
    "Target": "TsCore/CustomObjectSpawns",
    "Entries": {
        "Example.Mod_Boulders": {
            "Location": "Custom_ExampleCave",
            "Areas": [
                {
                    "StartX": 40,
                    "StartY": 6,
                    "EndX": 66,
                    "EndY": 19,
                    "AllowedTileTypes": [
                        "Stone"
                    ],
                    "MaxCount": 2,
                    "SpawnAmounts": [
                        {
                            "Amount": 0,
                            "Weight": 1
                        },
                        {
                            "Amount": 1,
                            "Weight": 1
                        }
                    ],
                    "Items": [
                        {
                            "Item": "Boulder"
                        }
                    ]
                }
            ]
        }
    }
}
```

<a id="one-time-spawning"></a>

### One-time spawning (v2.1.4)

Set `SpawnOnce: true` on the definition, outside `Areas`. Spawning is attempted at day start until at least one Object is successfully placed. All areas in that definition are processed on that day, then the successful spawn history is saved in the Location's modData using the definition key. Subsequent days skip spawning for that definition, even after the generated Objects are removed. A day with zero successful placements does not consume the opportunity. This is not a per-item or per-area guarantee.

Separate definition keys have independent histories. Keep keys stable to avoid unintentionally spawning one-time rewards again. Temporarily disabling the definition or toggling the option does not erase saved history. With `SpawnOnce: false` (default), normal daily spawning continues subject to the usual limits. Initial chest contents are assigned only on creation, not replenished daily.

<a id="customobjectdrops"></a>

## CustomObjectDrops

Use this asset to add extra item drops to supported breakable Objects. It does not replace or disable the vanilla drop logic, and it is not limited to Objects registered in `CustomObjectSpawns`. The v2.1.4 barrel/crate contents use `ContainerDrops`, and storage/treasure chest contents use `ChestContents` instead; these spawn-only names, BigCraftables and resource clumps are not supported targets of `CustomObjectDrops`.

### Content Patcher registration example

```json
{
    "Action": "EditData",
    "Target": "TsCore/CustomObjectDrops",
    "Entries": {
        "Example.Mod_ClayNodeDrops": {
            "Location": "Custom_ExampleRiver",
            "Object": "ClayNode",
            "Areas": [
                {
                    "StartX": 10,
                    "StartY": 5,
                    "EndX": 20,
                    "EndY": 12
                }
            ],
            "DropOptions": [
                {
                    "Amount": 0,
                    "Weight": 60
                },
                {
                    "ItemId": "(O)330",
                    "Amount": 1,
                    "Weight": 30
                },
                {
                    "ItemId": "(O)330",
                    "Amount": 2,
                    "Weight": 10
                }
            ]
        }
    }
}
```

This adds a 30% chance of one extra Clay (`(O)330`) and a 10% chance of two extra Clay when a `ClayNode` is destroyed in the specified area, with a 60% chance of no extra drop. Normal drops still apply.

### Definition properties

| Property | Default | Description |
|---|---|---|
| `Location` | All Locations | Optional internal Location name (Name or NameOrUniqueName, case-insensitive). |
| `Object` | Required | Supported individual or group name, not a QualifiedItemId. A group matches all of its eligible IDs regardless of season. |
| `Areas` | Entire Location | Optional list of inclusive rectangles, using `StartX`, `StartY`, `EndX`, `EndY`. Each rectangle requires all four coordinates, with each start coordinate less than or equal to its end coordinate. An empty list matches no tiles. |
| `DropOptions` | Required | Weighted choices for additional drops. One choice is drawn per matching definition per destruction. |

### Drop option properties (`DropOptions`)

| Property | Default | Description |
|---|---|---|
| `ItemId` | Required when `Amount` > 0 | Valid item ID (a QualifiedItemId is recommended). Unlike `Object`, this is the actual item to drop, not a supported Object name. |
| `Amount` | `1` | Non-negative item count. `0` means no extra drop and does not require `ItemId`. |
| `Weight` | `1` | Finite, non-negative relative weight; `0` excludes the choice. |

Each matching definition is rolled independently, so multiple definitions can add drops for the same Object. Overlapping rectangles within one definition do not produce multiple rolls. Invalid choices are ignored; positive-weight valid choices are normalized. Items appear as normal item debris at the destroyed Object's tile, split into valid stack sizes as needed.

Supported destruction paths are the vanilla stone/node destruction handler, successful tool destruction of weeds/twigs, and supported Objects actually destroyed by explosions. Ordinary pickup, removal from the map without destruction, and ResourceClump removal are not drop triggers. In multiplayer the system uses the responsible local player for normal destruction and the authoritative explosion processing path to avoid duplicate drops; the host handles vanilla placed-bomb explosions.

<a id="supported-object-names"></a>

## Supported Object names

For ordinary breakable Objects, use the following **T's Core names** for `Items[].Item` and `Object`. See the preceding sections for spawn-only barrel, crate and chest names, BigCraftable IDs, and resource clump names. They are case-insensitive; they are not translated display names or arbitrary item IDs. The IDs in the tables are reference information. Every resolved ID is checked against current game data to ensure it represents a supported breakable stone, weed, or twig Object. Unsupported or unavailable IDs are skipped. Calico Egg nodes are excluded.

### Individual names

| Name | QualifiedItemId |
|---|---|
| `ClayNode` | `(O)818` |
| `CopperNode` | `(O)751` |
| `IronNode` | `(O)290` |
| `GoldNode` | `(O)764` |
| `IridiumNode` | `(O)765` |
| `RadioactiveNode` | `(O)95` |
| `VolcanoCopperNode` | `(O)849` |
| `VolcanoIronNode` | `(O)850` |
| `VolcanoGoldNode` | `(O)VolcanoGoldNode` |
| `DiamondNode` | `(O)2` |
| `RubyNode` | `(O)4` |
| `JadeNode` | `(O)6` |
| `AmethystNode` | `(O)8` |
| `TopazNode` | `(O)10` |
| `EmeraldNode` | `(O)12` |
| `AquamarineNode` | `(O)14` |
| `GemNode` | `(O)44` |
| `MysticNode` | `(O)46` |
| `GeodeNode` | `(O)75` |
| `FrozenGeodeNode` | `(O)76` |
| `MagmaGeodeNode` | `(O)77` |
| `OmniGeodeNode` | `(O)819` |
| `MusselNode` | `(O)25` |
| `DryBush` | `(O)452` |
| `Stone_32` | `(O)32` |
| `Stone_34` | `(O)34` |
| `Stone_36` | `(O)36` |
| `Stone_38` | `(O)38` |
| `Stone_40` | `(O)40` |
| `Stone_42` | `(O)42` |
| `Stone_343` | `(O)343` |
| `Stone_450` | `(O)450` |
| `Stone_760` | `(O)760` |
| `Stone_762` | `(O)762` |
| `SnowyStone_48` | `(O)48` |
| `SnowyStone_50` | `(O)50` |
| `SnowyStone_52` | `(O)52` |
| `SnowyStone_54` | `(O)54` |
| `SnowyStone_56` | `(O)56` |
| `SnowyStone_58` | `(O)58` |
| `CoalStone_668` | `(O)668` |
| `CoalStone_670` | `(O)670` |
| `CoalStone_845` | `(O)845` |
| `CoalStone_846` | `(O)846` |
| `CoalStone_847` | `(O)847` |
| `BasicCoalNode_0` | `(O)BasicCoalNode0` |
| `BasicCoalNode_1` | `(O)BasicCoalNode1` |
| `VolcanoCoalNode_0` | `(O)VolcanoCoalNode0` |
| `VolcanoCoalNode_1` | `(O)VolcanoCoalNode1` |
| `FossilNode_1` | `(O)816` |
| `FossilNode_2` | `(O)817` |
| `CinderShardNode_1` | `(O)843` |
| `CinderShardNode_2` | `(O)844` |
| `Weeds_0` | `(O)0` |
| `Weeds_313` | `(O)313` |
| `Weeds_314` | `(O)314` |
| `Weeds_315` | `(O)315` |
| `Weeds_316` | `(O)316` |
| `Weeds_317` | `(O)317` |
| `Weeds_318` | `(O)318` |
| `Weeds_674` | `(O)674` |
| `Weeds_675` | `(O)675` |
| `Weeds_676` | `(O)676` |
| `Weeds_677` | `(O)677` |
| `Weeds_678` | `(O)678` |
| `Weeds_679` | `(O)679` |
| `Weeds_750` | `(O)750` |
| `Weeds_784` | `(O)784` |
| `Weeds_785` | `(O)785` |
| `Weeds_786` | `(O)786` |
| `Weeds_792` | `(O)792` |
| `Weeds_793` | `(O)793` |
| `Weeds_794` | `(O)794` |
| `IslandWeeds_882` | `(O)882` |
| `IslandWeeds_883` | `(O)883` |
| `IslandWeeds_884` | `(O)884` |
| `IceCrystal_1` | `(O)319` |
| `IceCrystal_2` | `(O)320` |
| `IceCrystal_3` | `(O)321` |
| `GreenRainWeeds_0` | `(O)GreenRainWeeds0` |
| `GreenRainWeeds_1` | `(O)GreenRainWeeds1` |
| `GreenRainWeeds_2` | `(O)GreenRainWeeds2` |
| `GreenRainWeeds_3` | `(O)GreenRainWeeds3` |
| `GreenRainWeeds_4` | `(O)GreenRainWeeds4` |
| `GreenRainWeeds_5` | `(O)GreenRainWeeds5` |
| `GreenRainWeeds_6` | `(O)GreenRainWeeds6` |
| `GreenRainWeeds_7` | `(O)GreenRainWeeds7` |
| `Twig_294` | `(O)294` |
| `Twig_295` | `(O)295` |

### Group names

| Name | Individual names included |
|---|---|
| `Stone` | `Stone_32`, `Stone_34`, `Stone_36`, `Stone_38`, `Stone_40`, `Stone_42`, `Stone_343`, `Stone_450`, `Stone_760`, `Stone_762` |
| `SnowyStone` | `SnowyStone_48`, `SnowyStone_50`, `SnowyStone_52`, `SnowyStone_54`, `SnowyStone_56`, `SnowyStone_58` |
| `CoalStone` | `CoalStone_668`, `CoalStone_670`, `CoalStone_845`, `CoalStone_846`, `CoalStone_847`, `BasicCoalNode_0`, `BasicCoalNode_1`, `VolcanoCoalNode_0`, `VolcanoCoalNode_1` |
| `FossilNode` | `FossilNode_1`, `FossilNode_2` |
| `CinderShardNode` | `CinderShardNode_1`, `CinderShardNode_2` |
| `Weeds` | `Weeds_674`, `Weeds_675`, `Weeds_676`, `Weeds_677`, `Weeds_678`, `Weeds_679`, `Weeds_784`, `Weeds_785`, `Weeds_786` |
| `MineWeeds` | `Weeds_313`, `Weeds_314`, `Weeds_315` |
| `DeepMineWeeds` | `Weeds_316`, `Weeds_317`, `Weeds_318` |
| `MixedSeedWeeds` | `Weeds_792`, `Weeds_793`, `Weeds_794` |
| `DesertWeeds` | `Weeds_750` |
| `IslandWeeds` | `IslandWeeds_882`, `IslandWeeds_883`, `IslandWeeds_884` |
| `IceCrystal` | `IceCrystal_1`, `IceCrystal_2`, `IceCrystal_3` |
| `GreenRainWeeds` | `GreenRainWeeds_0`, `GreenRainWeeds_1`, `GreenRainWeeds_2`, `GreenRainWeeds_3`, `GreenRainWeeds_4`, `GreenRainWeeds_5`, `GreenRainWeeds_6`, `GreenRainWeeds_7` |
| `Twig` | `Twig_294`, `Twig_295` |

<a id="seasonal-weeds"></a>

## Seasonal weeds

Only the `Weeds` and `MixedSeedWeeds` group names automatically choose a seasonal appearance when spawning, using the target Location's season. Their full ID sets are still used for count limits and additional drop matching.

| Group | Spring | Summer | Fall | Winter |
|---|---|---|---|---|
| `Weeds` | `Weeds_674`, `Weeds_675`, `Weeds_784` | `Weeds_676`, `Weeds_677`, `Weeds_785` | `Weeds_678`, `Weeds_679`, `Weeds_786` | No spawn |
| `MixedSeedWeeds` | `Weeds_792` | `Weeds_793` | `Weeds_794` | No spawn |

Individual names, `IslandWeeds`, `MineWeeds`, `DeepMineWeeds`, `DesertWeeds`, `GreenRainWeeds` and other groups are not filtered by this seasonal selection. To choose a particular appearance explicitly, use the individual name. Existing weeds are not recolored, removed, or replaced by this system when the season changes.

← [Back to Modder Guide](ModderGuide.md)
