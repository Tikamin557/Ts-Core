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
- ✅ **Migration System** *(Current Page)*
- 📄 [Notification System](ModderGuide_NotificationSystem.md)
- 📄 [Content Patcher Integration](ModderGuide_ContentPatcherIntegration.md)
- 📄 [Position Picker](ModderGuide_PositionPicker.md)
- 📄 [Post Renovation Patch](ModderGuide_PostRenovationPatch.md)
- 📄 [Polyamory Sweet Rooms Integration](ModderGuide_PolyamorySweetRoomsIntegration.md)
- 📄 [Other Features](ModderGuide_OtherFeatures.md)

← [Back to README](../README.md)

← [Back to Modder Guide](ModderGuide.md)

---

# Migration System

The Migration System allows Content Patcher Content Packs to migrate IDs used by existing save data when a mod changes its internal IDs.

This is useful when an update changes an ID that may already be stored in a player's save.

Migration definitions are registered through the custom T's Core Data Asset:

```text
TsCore/Migrations
```

The Migration System supports **Building Type IDs** and, starting with v2.0.7, **Furniture Item IDs**.

---

## Contents

- [Content Patcher Setup](#content-patcher-setup)
- [Migration Definitions](#migration-definitions)
- [Migration Properties](#migration-properties)
- [Migration IDs](#migration-ids)
- [Building Migration](#building-migration)
- [Furniture Migration (v2.0.7)](#furniture-migration-v207)
- [When Migrations Are Applied](#when-migrations-are-applied)
- [Multiple Migrations](#multiple-migrations)
- [Duplicate Migrations](#duplicate-migrations)
- [Examples](#examples)
- [Notes](#notes)

---

## Content Patcher Setup

Migration definitions are added through Content Patcher using the custom Data Asset:

```text
TsCore/Migrations
```

Your mod should be a normal Content Patcher Content Pack.

### manifest.json

```json
{
  "Name": "[CP] My Mod",
  "Author": "YourName",
  "Version": "1.0.0",
  "UniqueID": "YourName.MyMod",
  "UpdateKeys": [ "Nexus:12345" ],
  "ContentPackFor": {
    "UniqueID": "Pathoschild.ContentPatcher"
  },
  "Dependencies": [
    {
      "UniqueID": "Tikamin557.TsCore",
      "IsRequired": true
    }
  ]
}
```

Replace the example values with your own information before publishing your Content Pack.

Migration definitions can then be added in your Content Patcher content file using `EditData`.

Basic example:

```json
{
  "Action": "EditData",
  "Target": "TsCore/Migrations",
  "Entries": {
    "YourModId_MyBuildingMigration": {
      "Type": "Building",
      "OldId": "YourModId_OldBuilding",
      "NewId": "YourModId_NewBuilding"
    }
  }
}
```

The entry key:

```text
YourModId_MyBuildingMigration
```

is the Migration ID.

> **Recommendation:** Use a unique or namespaced Migration ID to reduce the chance of conflicts with other mods.

---

## Migration Definitions

Each entry in:

```text
TsCore/Migrations
```

defines one Migration.

Example:

```json
{
  "Action": "EditData",
  "Target": "TsCore/Migrations",
  "Entries": {
    "YourModId_MyBuildingMigration": {
      "Type": "Building",
      "OldId": "YourModId_OldBuilding",
      "NewId": "YourModId_NewBuilding"
    }
  }
}
```

This tells T's Core that existing save data using:

```text
YourModId_OldBuilding
```

should be migrated to:

```text
YourModId_NewBuilding
```

when the corresponding Migration type is processed.

The supported Migration types include:

```text
Building
```

Furniture migrations (`Type: "Furniture"`) are also supported in v2.0.7 and later.

---

## Migration Properties

Each Migration definition supports the following properties:

| Property | Required | Description |
|----------|----------|-------------|
| `Type` | ✅ | Type of Migration: `Building` or `Furniture` (v2.0.7+). |
| `OldId` | ✅ | Old ID stored in existing save data. |
| `NewId` | ✅ | New ID that should replace the old ID. |

All three properties are required.

Example:

```json
{
  "Action": "EditData",
  "Target": "TsCore/Migrations",
  "Entries": {
    "YourModId_BarnMigration": {
      "Type": "Building",
      "OldId": "YourModId_OldBarn",
      "NewId": "YourModId_NewBarn"
    }
  }
}
```

`OldId` and `NewId` must be different.

A Migration with the same value for both IDs is invalid and is ignored.

> **Note:** IDs should be written using their exact internal values. Building ID matching uses the exact `BuildingType` ID stored by the building.

---

## Migration IDs

The dictionary entry key inside:

```text
TsCore/Migrations
```

is used as the Migration ID.

Example:

```json
{
  "Action": "EditData",
  "Target": "TsCore/Migrations",
  "Entries": {
    "YourModId_MyBuildingMigration": {
      "Type": "Building",
      "OldId": "YourModId_OldBuilding",
      "NewId": "YourModId_NewBuilding"
    }
  }
}
```

In this example, the Migration ID is:

```text
YourModId_MyBuildingMigration
```

The Migration ID is separate from `OldId` and `NewId`.

It is used to identify the Migration definition itself.

Migration IDs should be unique.

Using a namespaced ID based on your mod's UniqueID is recommended.

For example:

```text
YourName.MyMod_BarnMigration
```

---

## Building Migration

Building Migration updates the Building Type ID of buildings that have already been constructed and stored in the player's save.

This is useful when a mod changes a building ID in:

```text
Data/Buildings
```

For example, an older version of a mod may have registered:

```text
YourModId_OldBuilding
```

but a newer version may use:

```text
YourModId_NewBuilding
```

Without migration, buildings already constructed in an existing save may still reference the old ID.

A Building Migration can update those buildings automatically:

```json
{
  "Action": "EditData",
  "Target": "TsCore/Migrations",
  "Entries": {
    "YourModId_BuildingMigration": {
      "Type": "Building",
      "OldId": "YourModId_OldBuilding",
      "NewId": "YourModId_NewBuilding"
    }
  }
}
```

When the save is loaded, T's Core searches placed buildings for:

```text
YourModId_OldBuilding
```

and changes the stored Building Type ID to:

```text
YourModId_NewBuilding
```

### Data/Buildings Validation

Before changing a Building Type ID, T's Core verifies that `NewId` currently exists in:

```text
Data/Buildings
```

For example:

```json
{
  "Action": "EditData",
  "Target": "TsCore/Migrations",
  "Entries": {
    "YourModId_BuildingMigration": {
      "Type": "Building",
      "OldId": "YourModId_OldBuilding",
      "NewId": "YourModId_NewBuilding"
    }
  }
}
```

will only be applied if:

```text
YourModId_NewBuilding
```

exists in the current `Data/Buildings` asset.

If the target ID does not exist, the building is not migrated and T's Core logs a warning.

This prevents an existing building from being migrated to a Building Type that is not currently available.

### Existing Buildings

Building Migration changes the stored Building Type ID of the existing building.

It does not create a replacement building or move the existing building.

The building keeps its existing placement while its Building Type ID is changed from `OldId` to `NewId`.

### Locations

T's Core checks buildings in the loaded game locations.

This is not limited to buildings placed on the main farm.

If a location contains buildings and one of those buildings uses a matching `OldId`, the Migration can be applied there as well.

---

## When Migrations Are Applied

Migration definitions are provided through the custom Data Asset:

```text
TsCore/Migrations
```

Building Migrations are applied when a save is loaded.

The general process is:

```text
Content Patcher edits TsCore/Migrations
↓
A save is loaded
↓
T's Core reads the Migration definitions
↓
T's Core checks placed buildings
↓
A building matches OldId
↓
T's Core verifies that NewId exists in Data/Buildings
↓
The Building Type ID is changed to NewId
```

Once a building has been migrated, its Building Type ID no longer matches `OldId`.

The updated Building Type is then stored normally when the game saves.

On later save loads, that Migration no longer applies to the already-migrated building unless its current Building Type again matches the configured `OldId`.

> **Note:** The Migration System is intended to handle existing save data when loading a save. T's Core does not currently provide a console command for manually applying Migrations while the game is running.

---

## Multiple Migrations

Multiple Migration definitions can be added to the same `EditData` patch.

For example:

```json
{
  "Action": "EditData",
  "Target": "TsCore/Migrations",
  "Entries": {
    "YourModId_BarnMigration": {
      "Type": "Building",
      "OldId": "YourModId_OldBarn",
      "NewId": "YourModId_NewBarn"
    },
    "YourModId_CoopMigration": {
      "Type": "Building",
      "OldId": "YourModId_OldCoop",
      "NewId": "YourModId_NewCoop"
    },
    "YourModId_ShedMigration": {
      "Type": "Building",
      "OldId": "YourModId_OldShed",
      "NewId": "YourModId_NewShed"
    }
  }
}
```

You may also use multiple Content Patcher patches that edit:

```text
TsCore/Migrations
```

Each Migration is stored as a separate entry in the Data Asset.

---

## Duplicate Migrations

Only one valid Migration can be used for the same combination of:

```text
Type + OldId
```

For example, these two definitions conflict:

```json
{
  "Action": "EditData",
  "Target": "TsCore/Migrations",
  "Entries": {
    "YourModId_MigrationA": {
      "Type": "Building",
      "OldId": "YourModId_OldBuilding",
      "NewId": "YourModId_NewBuildingA"
    },
    "YourModId_MigrationB": {
      "Type": "Building",
      "OldId": "YourModId_OldBuilding",
      "NewId": "YourModId_NewBuildingB"
    }
  }
}
```

Both definitions attempt to migrate the same `Building` ID:

```text
YourModId_OldBuilding
```

to different destination IDs.

T's Core keeps the first valid Migration it processes and ignores the duplicate Migration.

A warning is written to the SMAPI log when a duplicate is detected.

> **Recommendation:** Use only one destination for each old ID. Avoid defining multiple possible `NewId` values for the same `Type` and `OldId`.

---

## Examples

### Rename a Building Type

Suppose an older version of your mod used:

```text
YourModId_MyBarn
```

and the new version changes the ID in `Data/Buildings` to:

```text
YourModId_LargeBarn
```

Add a Migration definition:

```json
{
  "Action": "EditData",
  "Target": "TsCore/Migrations",
  "Entries": {
    "YourModId_MyBarnMigration": {
      "Type": "Building",
      "OldId": "YourModId_MyBarn",
      "NewId": "YourModId_LargeBarn"
    }
  }
}
```

Players who already constructed `YourModId_MyBarn` can then have the stored Building Type updated when their save is loaded.

---

### Migrate Several Old Building IDs

If an update renames several buildings:

```json
{
  "Action": "EditData",
  "Target": "TsCore/Migrations",
  "Entries": {
    "YourModId_BarnMigration": {
      "Type": "Building",
      "OldId": "YourModId_OldBarn",
      "NewId": "YourModId_Barn"
    },
    "YourModId_CoopMigration": {
      "Type": "Building",
      "OldId": "YourModId_OldCoop",
      "NewId": "YourModId_Coop"
    },
    "YourModId_ShedMigration": {
      "Type": "Building",
      "OldId": "YourModId_OldShed",
      "NewId": "YourModId_Shed"
    }
  }
}
```

Each placed building is checked independently when the save is loaded.

Only buildings whose current Building Type matches one of the `OldId` values are changed.

---

### Preserve Compatibility with Older Versions

Migration definitions can remain in your Content Patcher Content Pack after the update that introduced the new ID.

For example:

```json
{
  "Action": "EditData",
  "Target": "TsCore/Migrations",
  "Entries": {
    "YourModId_BarnV1Migration": {
      "Type": "Building",
      "OldId": "YourModId_Barn_V1",
      "NewId": "YourModId_Barn"
    },
    "YourModId_BarnV2Migration": {
      "Type": "Building",
      "OldId": "YourModId_Barn_V2",
      "NewId": "YourModId_Barn"
    }
  }
}
```

This allows buildings stored using either older ID to migrate to the current ID.

Once an existing building has already been migrated, these definitions no longer match that building because it now uses the new ID.

---

<a id="furniture-migration-v207"></a>

## Furniture Migration (v2.0.7)

T's Core 2.0.7 adds `Type: "Furniture"` to `TsCore/Migrations`. This replaces matching furniture Item IDs in existing saves with furniture already registered in `Data/Furniture`.

```json
{
  "Action": "EditData",
  "Target": "TsCore/Migrations",
  "Entries": {
    "YourModId_OldTVToNewTV": {
      "Type": "Furniture",
      "OldId": "YourModId_OldTV",
      "NewId": "YourModId_NewTV"
    }
  }
}
```

`OldId` must match the saved furniture's **Item ID**, and `NewId` must exist in `Data/Furniture`. Multiple old IDs can map to one new ID using a comma-separated `OldId` string. The migration runs when a save is loaded, on the **host** in multiplayer.

Supported locations include placed furniture in game locations, player inventories, regular chests, farmhouse and island farmhouse refrigerators, and Junimo Chest shared storage.

To avoid data loss, a migration is **skipped** if the target ID is missing, the furniture class is incompatible, the target cannot represent the original rotation, or stored contents cannot be safely preserved. `StorageFurniture` is not supported except for explicitly enabled fish tank migrations (see below). A special case permits an empty, unmodified dummy chest (`(O)-1`) held by the same furniture class; the dummy chest is not carried to the replacement. The system preserves compatible rotation and furniture `modData`, but does **not** guarantee transfer of arbitrary contents held on furniture. Back up saves and test the migration before release.

### Multiple old IDs and fish tank migration (v2.1.0)

`OldId` accepts comma-separated exact IDs for both Building and Furniture migrations; surrounding whitespace is trimmed and empty entries ignored. Avoid duplicate Type/OldId combinations after splitting.

For fish tanks, both source and target must be compatible fish tank instances. Both flags default to false (no tank migration). `EmptyFishTankOnly: true` permits only verified empty tanks. `PreserveFishTankContents: true` permits empty or filled tanks and transfers the stored fish and decorations. If both flags are true, empty-only takes priority. The target must have an accessible empty contents list. Existing safety checks still apply. Ensure the target fish area and capacity suit the contents; do not assume old IDs automatically select corresponding appearance variants.

```json
{
  "Action": "EditData",
  "Target": "TsCore/Migrations",
  "Entries": {
    "YourModId_TankMigration": {
      "Type": "Furniture",
      "OldId": "YourModId_OldTankA, YourModId_OldTankB",
      "NewId": "YourModId_NewTank",
      "PreserveFishTankContents": true
    }
  }
}
```

See also [Custom Furniture](ModderGuide_CustomFurniture.md).

---

## Notes

The Migration System is designed for updating IDs already stored in existing save data when a mod changes its internal IDs.

Migration definitions are registered through Content Patcher using:

```text
TsCore/Migrations
```

Building Type and Furniture Item ID migrations are supported (Furniture since v2.0.7).

Building Migrations:

- apply to buildings that have already been constructed;
- run when a save is loaded;
- change the building's stored Building Type ID;
- verify that the target `NewId` exists in `Data/Buildings` before applying the change;
- can apply to buildings in locations other than the main farm;
- do not move or recreate the building.

Migration definitions should generally remain available for as long as your mod intends to support saves created with the old IDs.

Use exact internal IDs for `OldId` and `NewId`.

Use unique Migration IDs, preferably namespaced using your mod's UniqueID.

Avoid defining more than one Migration for the same `Type` and `OldId`.

Invalid Migration definitions are ignored and may produce a warning in the SMAPI log.

Furniture migrations (`Type: "Furniture"`) are also supported in v2.0.7 and later.

---

## Modder Guide

- ← [Dialogue System](ModderGuide_DialogueSystem.md)
- ↑ [Guide Index](#top)
- → [Notification System](ModderGuide_NotificationSystem.md)

← [Back to README](../README.md)

← [Back to Modder Guide](ModderGuide.md)
