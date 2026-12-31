# Event Commands

← [Back to Modder Guide](ModderGuide.md)

## Contents

- [tsCoreChangeMapTile (v2.0.0)](#tscore-change-map-tile)
- [Event-ending warp actions (v2.1.6)](#event-ending-warp)
- [TsCoreEventZoom (v2.1.6)](#tscore-event-zoom)
- [TsCoreMoveActors (v2.1.6)](#tscore-move-actors)

<a id="tscore-change-map-tile"></a>

## tsCoreChangeMapTile (v2.0.0)

T's Core adds `tsCoreChangeMapTile` for Stardew Valley events. Like the vanilla `changeMapTile` command, it changes a map tile during an event, but it also supports tiles that were originally **animated**.

### Syntax

```text
tsCoreChangeMapTile <Layer> <X> <Y> <TileIndex>
```

Example:

```text
tsCoreChangeMapTile Buildings7 5 7 41
```

- `Layer`: an existing map layer (for example, `Buildings7`).
- `X`, `Y`: tile coordinates; the event's tile offsets are applied.
- `TileIndex`: the replacement tile index **in the original tile's tilesheet**.

### Behavior

1. The command saves the original tile object and replaces it with a **static tile** using the specified index.
2. The replacement keeps the original tile's tilesheet, blend mode, and tile properties.
3. **When the event ends, the original tile object is automatically restored**, including its animation if it was an `AnimatedTile`. Restoration also runs after event skipping or leaving the location, once the event is no longer active.
4. If the same event changes the same tile multiple times, T's Core retains the original tile from before the first change for restoration.

This is a temporary visual/map change **during an event**, not a persistent map edit. The target tile must already exist; the command does not create tiles in empty positions. If the layer, coordinates, or arguments are invalid, T's Core logs a warning.

> **Tip:** Use this command instead of vanilla `changeMapTile` when an event needs to temporarily replace an animated map tile. The original animation resumes after restoration.

<a id="event-ending-warp"></a>

## Event-ending warp actions (v2.1.6)

Use a T's Core Warp Action as the **final** event command, prefixed with `end`. This is useful for travel cutscenes that finish in a different location (including a different facing direction).

```text
end <Action> <ProviderOrLocation> [FacingDirection] [AudioCue] [RepeatCount] [IntervalMs] [BlackoutDurationMs] [AudioStartDelayMs] [StopMusic]
end <Action> <LocationName> <X> <Y> [FacingDirection] [AudioCue] [RepeatCount] [IntervalMs] [BlackoutDurationMs] [AudioStartDelayMs] [StopMusic]
end <Action> <LocationName> <UniqueKey> [FacingDirection] [AudioCue] [RepeatCount] [IntervalMs] [BlackoutDurationMs] [AudioStartDelayMs] [StopMusic]
```

`<Action>` is one of `TsCoreWarp`, `TsCoreMagicWarp`, or `TsCoreMagicWarp_Simple`. The arguments are the same as for regular [Warp Actions](ModderGuide_WarpServices.md#warp-actions), including Warp Providers and `TsCoreWarpPoint` destinations. Optional arguments are positional: include all preceding optional arguments to specify a later one.

Examples (adjust the destination and coordinates for your map):

```text
end TsCoreWarp Farm 64 15 Down
end TsCoreMagicWarp_Simple FarmHouseFront Auto wand
end TsCoreWarp Farmhouse MyRoomEntrance Left
```

The last example assumes that the destination contains a tile with `TsCoreWarpPoint = MyRoomEntrance`.

- Normal event cleanup and the vanilla fade finish before T's Core runs the warp. This prevents event cleanup from overwriting the final position or direction.
- The screen stays covered during the transition to the destination, including the configured blackout duration. Source-map music is prevented from briefly restarting; music handling returns to normal at the destination.
- If the event is skipped and proceeds through normal event completion, T's Core also checks the last command for the custom `end` action. Keep the action last; other vanilla skip/end behaviors are not replaced.
- This is an extension of the vanilla `end` command, not a standalone mid-event warp command. It does not change the behavior of normal Tile Actions or Touch Actions.

In v2.1.8 the `StopMusic` suffix is accepted, but is unnecessary: event-ending warps already use their own music suppression.

Starting in v2.2.0, the warp cover is also released if the destination cannot be entered yet due to festival admission rules. If a new event starts upon arrival, control of the screen and player is handed to that event. See [Festival entry and arrival events](ModderGuide_WarpServices.md#warp-festival-and-arrival-events).

<a id="tscore-event-zoom"></a>

## TsCoreEventZoom (v2.1.6)

Temporarily override the world-rendering zoom during an event, without changing the player's saved game zoom or UI scale.

```text
TsCoreEventZoom <Percent>
TsCoreEventZoom Reset
```

- `Percent`: an integer from **30 to 200** (percentage, not a multiplier). For example, `67` means 67%, and `100` means 100%.
- `Reset`: stops the override and returns to the player's own setting, not necessarily 100%.
- The override remains active until another zoom command, a reset, or the end of the event. It is automatically cleared when the event ends or is skipped; no reset is required in the final command.
- The command advances immediately; it does not animate the zoom gradually. If needed, add normal event commands to control timing and viewport positioning.

Example event command sequence (each command is separated by `/` in an event string):

```text
TsCoreEventZoom 67/pause 1000/TsCoreEventZoom Reset
```

<a id="tscore-move-actors"></a>

## TsCoreMoveActors (v2.1.6)

Translate one or more existing event actors together, preserving their relative positions, facing directions, and existing sprite animations. This changes positions only; it does not start walking animations or perform pathfinding.

```text
TsCoreMoveActors <OffsetX> <OffsetY> <Speed> <ActorName> [ActorName...]
```

| Argument | Description |
|----------|-------------|
| `OffsetX` | Signed integer horizontal displacement in world pixels. Positive = right, negative = left. |
| `OffsetY` | Signed integer vertical displacement in world pixels. Positive = down, negative = up. |
| `Speed` | Positive finite number, at least `0.001`. Decimal values are supported, using a period as the decimal separator. |
| `ActorName` | One or more existing event actor names, separated by spaces. Supports NPCs, temporary actors, and the vanilla farmer actor identifiers (such as `farmer`). |

One map tile is 64 world pixels. Speed controls the total travel distance along the movement vector, not separate X/Y speeds. At 60 game updates per second, speed 1 moves about 15 world pixels/second, speed 2 about 30, and speed 4 about 60. The command waits until all actors have moved the requested distance.

Examples (the named actors must have been created by the event):

```text
TsCoreMoveActors 128 0 4 farmer Lewis
TsCoreMoveActors -64 64 2 farmer Lewis
TsCoreMoveActors 0 -64 0.5 farmer
```

The first example moves both actors two tiles to the right, in about 2.13 seconds at 60 updates/second. The second moves diagonally down-left. The third moves the player upward one tile at half speed.

- The displacement is relative to each actor's position when the command begins. Actors are not moved to the same absolute coordinate.
- The game advances to the next event command only after movement completes. The last update applies the exact requested displacement, without overshooting.
- All actors must resolve successfully before movement starts. Duplicate names are moved only once. Invalid arguments or missing actors log a warning and advance the command without partially moving the group.
- Zero displacement completes immediately. In-progress movement is discarded when the event is skipped, interrupted, or changes location; actors are not moved by an independent background task.

For a vehicle cutscene, prepare the actor sprites and animations with standard event commands, then move the vehicle and its passengers together with a single `TsCoreMoveActors` command instead of repeating individual `positionOffset` commands.
