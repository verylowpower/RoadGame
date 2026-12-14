# Game Design Document (GDD) - RoadGame

Status: Working template (pre-filled with current mechanics and technical plan; items marked `[TBD]` to be filled in later).

## 1. Project Overview

- Working Title: RoadGame
- Genre: Grid-based Top-Down Road-Building / Traffic Simulation (`[TBD]` sub-genre or additional modifiers)
- Engine and Platform: Unity 3D URP (`6000.6.8f1`), New Input System (`UnityEngine.InputSystem`), PC (Mouse and Keyboard) / `[TBD]`
- High Concept / Elevator Pitch: `[TBD]`
- Target Audience: `[TBD]`

## 2. Theme, Setting, and Design Pillars

- Theme and Setting: `[TBD]`
- Core Design Pillars: `[TBD]`
- Player Fantasy / Tone: `[TBD]`

## 3. Core Gameplay Loop

1. Game initialization: Spawn House 1 at `(0, 0)` (already connected) and automatically spawn House 2 randomly within `minSpawnRadius` to `maxSpawnRadius`.
2. Player input: Drag the mouse on the ground plane (`y = 0`) to place road tiles on empty cells or remove existing road tiles.
3. Connectivity check: Whenever the road network changes (`RoadBuilder.OnRoadChanged`), `GameController` runs `PathFinder.BFSCheck` on unconnected houses.
4. Network expansion and traffic: When a house connects to an already-connected house, mark it `IsConnected = true`, spawn/activate vehicles between connected houses (planned in Phase 4), and spawn one new successor house within valid range (guarded by `HasSpawnedSuccessor`).
5. Repeat continuously from step 2 as the road network grows.

## 4. Core Mechanics and Rules

### Infinite Grid (`GridManager`, `CellData`)
- Uses `Dictionary<Vector2Int, CellData>` so the map can expand infinitely in all 4 directions.
- Converts grid coordinates to 3D world space using `(x * cellSize, 0, y * cellSize)` with default `cellSize = 1`.
- Cell states defined by `CellType`: `Empty`, `House`, `Road`.
- `GetNeighbor4` checks 4 cardinal directions in fixed order: Up, Right, Down, Left (North, East, South, West).

### House Spawning (`House`, `HouseSpawner`)
- Default spawn rules: `minSpawnRadius = 3`, `maxSpawnRadius = 7`, `minDistanceBetweenHouses = 2`, `maxAttempts = 50`.
- If no valid empty cell is found after `maxAttempts`, `maxSpawnRadius` temporarily expands by `+2` up to 5 expansion rounds.
- Anti-soft-lock safeguard: `minDistanceBetweenHouses >= 2` reserves space for placing roads between houses.
- Anti-exploit safeguard: `House.HasSpawnedSuccessor` prevents deleting and reconnecting roads to spawn houses infinitely.

### Road Building (`RoadBuilder`, `RoadTile`)
- Uses `Plane(Vector3.up, Vector3.zero)` raycast from `Camera.main` and `Mouse.current.position`.
- Left-click/drag places a road tile on `Empty` cells and invokes `OnRoadChanged`.
- Right-click/drag removes a road tile on `Road` cells and invokes `OnRoadRemoved(Vector2Int)` and `OnRoadChanged`.
- Road auto-tiling in `RoadTile` using 4-bit Bitmask (`North = 1`, `East = 2`, `South = 4`, `West = 8`) is planned for Phase 5.

### Connectivity and Pathfinding (`PathFinder`, `GameController`)
- `PathFinder.BFSCheck` returns `true` when a road-only path reaches any other `House`, so a mutually connected but isolated house pair is not treated as connected and does not spawn a successor (Phase 3.5 decision; the target no longer needs `IsConnected == true`).
- Intermediate `House` cells are never traversed so paths and vehicles do not cut through other houses.
- Shortest-path `PathFinder.FindPath` for vehicle routing is planned in Phase 4.
- Connection limit per house: Each house is not limited to connecting with only 1 other house; it can connect to up to 4 other houses.
- Each house tracks which cardinal faces touch a road through the 4-bit `HouseDirection` bitmask (`HouseDirect`), refreshed from `GridManager.GetNeighbor4`, so one house can hold up to 4 road branches (Phase 3.5, implemented and reviewed).
- When a previously connected house loses all connections, `GameController` publishes `public event Action<Vector2Int> HaveDisconnectHouse` with the house grid position so future Camera/UI listeners can react without coupling pathfinding logic to presentation (Phase 3.5, implemented and reviewed). Disconnect detection uses the 4-face bitmask as a fast guard (an `Empty` bitmask means certainly disconnected) and a BFS reachability check as the real measurement, so a dead-end road that keeps a face set is still caught. `RoadCheck` measures every house first and writes state in a second pass.

### Vehicle Traffic (`Vehicle`, `TrafficManager` - Planned in Phase 4)
- Spawn vehicles when 2 or more houses are connected.
- Two-way lane separation: offset waypoints to the right of travel direction using `Vector3.Cross(Vector3.up, dir).normalized * laneOffset`.
- Smooth movement (`Vector3.MoveTowards`) and rotation (`Quaternion.Slerp`), choosing a new reachable destination on arrival.
- React to `RoadBuilder.OnRoadRemoved`: recompute path if the removed cell is on the remaining route, or despawn if no path exists.

### Additional Mechanics
- Road cost, terrain obstacles, special buildings, or traffic rules: `[TBD]`

## 5. Progression, Economy, and Win/Lose Conditions

- Progression / Difficulty Curve: Endless expansion triggered as new houses connect; additional scaling rules: `[TBD]`
- Economy / Resources / Scoring: `[TBD]`
- Win and Lose Conditions: `[TBD]`

## 6. Controls and Camera

- Current Controls (New Input System):
  - Hold/Drag Left Mouse Button: Place road tiles on empty cells.
  - Hold/Drag Right Mouse Button: Remove placed road tiles.
- Camera (`CameraController`): `[TBD]` (placeholder script created; camera improvements noted under QoL).
- Additional Controls (Undo shortcut, camera hotkeys, UI hotkeys): `[TBD]`

## 7. Entities and Content

- Houses: 1 prototype `House` (`Assets/3.Prefab/House.prefab`); house types, tiers, or visual variants: `[TBD]`
- Roads: 1 prototype `Road` (`Assets/3.Prefab/Road.prefab`); 4-bit Bitmask tile shapes planned in Phase 5; special road types: `[TBD]`
- Vehicles: Planned in Phase 4; vehicle types and stats: `[TBD]`
- Map Obstacles / Biomes / Props: `[TBD]`

## 8. Visual Direction, Audio, and UI/HUD

- Art Style and Color Palette: `[TBD]` (temporary prototype materials in `Assets/4.Resources/Material/`)
- Visual Feedback and VFX: Planned in Phase 5 (spawn scale animation, indicator for unconnected houses); exact style and details: `[TBD]`
- Audio (Music and SFX): `[TBD]`
- UI / HUD and Menus: `[TBD]`

## 9. Quality of Life (QoL) and Polish (Phase 5)

- QoL:
  - Undo functionality (to be added and detailed later).
  - Camera improvements (to be added and detailed later).
- Polish and Optimization:
  - Road auto-tiling in `RoadTile` using 4-bit Bitmask (`North = 1`, `East = 2`, `South = 4`, `West = 8`).
  - Visual feedback: Scale animation when a new house spawns, indicator for unconnected houses.
  - Optimization: Object Pooling for `Vehicle` as the city grows.
  - Advanced traffic (optional): Forward raycast in front of each vehicle so following cars slow down or wait for cars ahead.

## 10. Technical Architecture and Milestones

- Architecture Principle: Keep grid and pathfinding logic on pure `Vector2Int` data separated from 3D presentation.
- Script Structure under `Assets/2.Script/`:
  - `Grid/`: `CellData.cs`, `GridManager.cs`
  - `House/`: `House.cs`, `HouseSpawner.cs`
  - `Road/`: `RoadBuilder.cs`, `RoadTile.cs`
  - `Traffic/`: `PathFinder.cs` (plus planned `Vehicle.cs` and `TrafficManager.cs` in Phase 4)
  - `Manager/`: `GameController.cs`, `CameraController.cs` (stub)
- Milestones:
  - Phase 1 (Grid Foundation): Completed.
  - Phase 2 (House Spawning and Range Rules): Completed.
  - Phase 3 (Road Building and Connectivity Detection): Completed.
  - Phase 3.5 (4-Way Connections and Branching/Intersecting Roads): Implemented and reviewed; not fully verified in Unity (in-game connection and disconnection verified; junction, multi-house, and dead-end cases still open).
  - Phase 4 (Vehicle Traffic): Pending.
  - Phase 5 (Polish and QoL): Pending.
  - Phase 6 (House Types, Needs, and Overhead Dialog System): Pending (Later).
