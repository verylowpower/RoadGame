# RoadGame Implementation Plan (Unity 3D URP)

Platform notes:
- Unity 3D URP project with New Input System (`InputSystem_Actions.inputactions`) installed.
- Proposed architecture: Grid-based Top-Down. All houses, roads, and pathfinding use `Vector2Int` grid coordinates, converted to 3D using `(x * cellSize, 0, y * cellSize)`.

## 1. Core Gameplay Loop

1. Game initialization: Spawn House 1 at `(0, 0)`.
2. Automatically spawn House 2 randomly within `minRadius` to `maxRadius`.
3. The player drags the mouse to place road tiles on the grid.
4. Each time a road tile is placed, the system checks whether any unconnected house is now connected to another house (using BFS).
5. When connected successfully:
   - Mark that house as `Connected`.
   - Activate or spawn vehicles traveling between connected houses.
   - Randomly spawn a new house within a valid range.
6. Repeat from step 3.

Connection and road rules: All 4 directions of each house can connect (up to 4 houses per house, removing the 1-1 limit so players freely choose connections). Roads can branch from existing roads and intersect/overlap into junctions and crossroads.

## 2. Folder and Script Structure (`Assets/2.Script/`)

- `Manager/GameController.cs`: Coordinates the game flow, listens to road-connection events to trigger house spawning and vehicle activation.
- `Manager/CameraController.cs`: Top-down camera pan and zoom controller (stub created, implementation planned for Phase 5).
- `Grid/GridManager.cs`: Manages grid cells, converts `WorldToGrid` and `GridToWorld`, checks empty cells.
- `Grid/CellData.cs`: Stores the state of one cell (`Empty`, `House`, `Road`) and references to `House` or `RoadTile`.
- `House/House.cs`: Represents a house, storing `GridPos`, `IsConnected`, `HasSpawnedSuccessor`.
- `House/HouseSpawner.cs`: Finds a valid cell within `minRadius` to `maxRadius` and spawns new houses.
- `Road/RoadBuilder.cs`: Reads mouse input (New Input System), raycasts onto the `y = 0` plane to place or remove roads.
- `Road/RoadTile.cs`: Updates road tile shape and rotation based on its 4 neighbor cells (Bitmask).
- `Traffic/PathFinder.cs`: Runs BFS to check connectivity and find the shortest path for vehicles.
- `Traffic/TrafficManager.cs`: Manages the vehicle list and assigns routes for vehicles to travel between connected houses.
- `Traffic/Vehicle.cs`: Moves smoothly along a list of waypoints, rotates the vehicle forward direction, and handles road removal.

## 3. Phase-by-Phase Implementation Plan

### Phase 1: Grid Foundation (`GridManager`, `CellData`) - Completed
Goal: Have a stable grid coordinate system visible in the Scene View.

Tasks:
1. Create enum `CellType` with `Empty`, `House`, `Road`.
2. In `GridManager`, use a `Dictionary` with key `Vector2Int` and value `CellData` so the map can expand infinitely in all 4 directions.
3. Implement basic methods:
   - `WorldToGrid(Vector3 worldPos)` returning `Vector2Int`.
   - `GridToWorld(Vector2Int gridPos)` returning `Vector3` cell center with `y = 0`.
   - `IsCellEmpty(Vector2Int pos)`.
   - `GetNeighbor4(Vector2Int pos)` returning the 4 cells: Up, Right, Down, Left.
4. Implement `OnDrawGizmos()` to draw the grid and color cells by state for easy debugging.

Phase 1 exit criteria:
- Entering or clicking any coordinate resolves to the exact grid cell, and Gizmos display accurately.

### Phase 2: House Spawning and Range Rules (`House`, `HouseSpawner`) - Completed
Goal: Start the game with House 1 and automatically spawn House 2 within the configured range.

Tasks:
1. Create a temporary House prefab using a Cube.
2. In `House`, declare fields:
   - `Vector2Int GridPos`.
   - `bool IsConnected`.
   - `bool HasSpawnedSuccessor` to prevent deleting and reconnecting a road to spawn houses infinitely.
3. In `HouseSpawner`, configure parameters:
   - `minSpawnRadius` (e.g. 3).
   - `maxSpawnRadius` (e.g. 7).
   - `minDistanceBetweenHouses` (e.g. 2, to always leave space for building roads).
   - `maxAttempts` (e.g. 50).
4. Implement `SpawnInitialHouses()`:
   - Place House 1 at `(0, 0)`, set `IsConnected = true` and `HasSpawnedSuccessor = true`.
   - Call `SpawnHouseNear` at `(0, 0)` to create House 2 with `IsConnected = false`.
5. Implement `TryFindValidSpawnCell(Vector2Int center)`:
   - Pick a random position within `minSpawnRadius` to `maxSpawnRadius`.
   - A cell is valid when `IsCellEmpty(pos)` is `true` and distance to all existing houses is greater than or equal to `minDistanceBetweenHouses`.
   - If `maxAttempts` are exhausted without finding a cell, temporarily expand `maxSpawnRadius` by 2 and retry.

Phase 2 exit criteria:
- Pressing Play always spawns 2 non-overlapping houses within the configured distance range.

### Phase 3: Road Building and Connectivity Detection (`RoadBuilder`, `RoadTile`, `PathFinder`, `GameController`) - Completed
Goal: Drag the mouse to place roads, automatically detect when a new house is connected, and spawn another house.

Tasks:
1. Road placement input in `RoadBuilder` (Completed and tested in scene):
   - Use `Plane(Vector3.up, Vector3.zero)` with `Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue())` to get the mouse position on the ground.
   - Hold and drag left mouse button to continuously place roads on `Empty` cells.
   - Right mouse button to remove roads.
2. Road auto-tiling in `RoadTile` via 4-bit Bitmask (Basic `RoadTile` created; Bitmask deferred to Phase 5):
   - Assign 4 directional weights: North = 1, East = 2, South = 4, West = 8.
   - Sum weights of directions that have a `Road` or `House`.
   - Use the value from 0 to 15 to choose mesh and rotation (dead-end, straight, corner, T-junction, crossroad).
3. Connectivity check in `PathFinder` (Stage 3.2 - Completed):
   - Whenever a road is placed or removed, `RoadBuilder` invokes `OnRoadChanged` (and `OnRoadRemoved` is already prepared for Phase 4).
   - `PathFinder.BFSCheck(House startHouse)` runs BFS from an unconnected house, traversing `Road` cells only to detect connection to at least 1 already-connected `House`.
4. Close the expansion loop in `GameController` (Stage 3.3 - Completed):
   - `GameController` listens to `RoadBuilder.OnRoadChanged`, runs a two-pass check using `PathFinder.BFSCheck`, sets `IsConnected = true`, checks/sets `HasSpawnedSuccessor`, and calls `HouseSpawner.SpawnHouseNear(house.GridPos)` to spawn the next house.

Phase 3 exit criteria:
- Dragging a road connecting House 1 and House 2 logs `Connected` and spawns House 3 automatically. Connecting House 3 spawns House 4.

### Phase 3.5: Free Multi-Direction Connections and Branching Roads (Implemented and reviewed; not fully verified in Unity)
Goal: Remove the 1-1 connection limit and support branching/intersecting roads cleanly before building traffic.

Tasks:
1. Remove 1-1 connection limit:
   - Allow all 4 cardinal sides of a house to connect (up to 4 connected houses per house).
   - Let players freely choose connections between houses instead of only linking the latest house to the next house.
2. Branching and intersecting roads:
   - Support branching new roads off existing roads and crossing/overlapping roads to form T-junctions and 4-way crossroads cleanly across `RoadBuilder` and `PathFinder`.
3. Per-face connection tracking:
   - Store which cardinal faces touch a road in `House.HouseDirect` as a 4-bit `HouseDirection` bitmask, refreshed by `GameController` from `GridManager.GetNeighbor4` whenever the road network changes.
4. Disconnect detection:
   - Re-check houses that were already connected as well as unconnected ones; treat a connected house as disconnected when its 4-face bitmask is `Empty` or when BFS finds no path to another connected house, then set `IsConnected` back to false and raise `HaveDisconnectHouse(Vector2Int)` for future Camera/UI listeners, while leaving `HasSpawnedSuccessor` untouched. Losing only one of two links does not count as a disconnect; the house must lose every path to another connected house.
   - A house counts as connected when a road-only BFS path reaches any other house (`PathFinder.BFSCheck` no longer requires the target to be `IsConnected`). This replaces the earlier target-must-be-connected rule, which blocked full reconnection and delayed connection by one event between two fresh houses. The origin house at `(0, 0)` is not exempt, and a cluster connected only to itself still counts as connected.

### Phase 4: Vehicle Traffic (`PathFinder`, `TrafficManager`, `Vehicle`)
Goal: When 2 or more houses are connected, vehicles travel back and forth smoothly.

Tasks:
1. Pathfinding in `PathFinder.FindPath`:
   - Use BFS (or A*) from `startHouse.GridPos` to `targetHouse.GridPos`.
   - Return the list of `Vector2Int` cells along the path.
   - Only traverse `Road` cells; `House` cells are only the start and end points so vehicles do not drive through intermediate houses.
2. Vehicle movement in `Vehicle`:
   - Convert the `Vector2Int` list into a `Vector3` waypoints list.
   - To keep two-way traffic from overlapping, offset each waypoint to the right of the travel direction by a small amount:
     `right = Vector3.Cross(Vector3.up, dir).normalized`
     `offsetPos = pos + right * laneOffset` (e.g. `laneOffset = cellSize * 0.2f`).
   - In `Update()`: use `Vector3.MoveTowards` to move and `Quaternion.Slerp` to rotate the vehicle.
   - Upon arrival, invoke the `OnReachedDestination` callback for `TrafficManager`.
3. Vehicle coordination in `TrafficManager`:
   - When 2 or more houses are `Connected`, spawn corresponding vehicles (e.g. add 1 vehicle per newly connected house).
   - When a vehicle arrives at House B, randomly pick another reachable house from B, compute a new path, and continue driving.
   - Handle road removal: listen to `OnRoadRemoved(pos)`. If the removed cell is in a vehicle's remaining path, recompute a path from its current cell; if no path remains, despawn the vehicle.
   - Enforce the house connection limit: each house can connect to up to 4 other houses (instead of being limited to 1).

Phase 4 exit criteria:
- Connecting House 1 and House 2 results in vehicles driving back and forth continuously. Connecting House 3 lets vehicles drive to House 3. Removing a road mid-trip causes no errors or stuck vehicles.

### Phase 5: Polish and QoL (Quality of Life)
To be done after Phases 1-4 run stably (or as standalone QoL improvements):

QoL:
- Undo functionality (to be added and detailed later).
- Camera improvements (to be added and detailed later).

Polish and Optimization:
- Road auto-tiling in `RoadTile` using 4-bit Bitmask (North = 1, East = 2, South = 4, West = 8).
- Visual feedback: Scale animation when a new house spawns, indicator for unconnected houses.
- Optimization: Object Pooling for `Vehicle` as the city grows.
- Advanced traffic (optional): Forward raycast in front of each vehicle so following cars slow down or wait for cars ahead.

### Phase 6: House Types, Needs, and Overhead Dialog (Planned Later)
Goal: Communicate to players which houses should be connected once free multi-direction connections are allowed.

Planned systems (to be detailed and implemented later):
- House type / category system (multiple distinct house types).
- House need / demand system (each house has specific needs indicating what it wants to connect to).
- Overhead dialog system above each house showing each house's needs to guide the player.

## 4. Common Pitfalls to Avoid

1. Vehicles driving through houses: In `FindPath`, only traverse `Road` cells, and accept `House` cells only at the start and destination.
2. Soft-lock with no room for roads: Always keep `minDistanceBetweenHouses` at 2 or higher.
3. Input System error: The project uses the New Input System, so use `UnityEngine.InputSystem` (`Mouse.current` or `InputSystem_Actions`) instead of legacy `Input.GetMouseButton`.
4. Separate logic from presentation: Keep `GridManager` and `PathFinder` on pure `Vector2Int` data so 3D models and rules can be changed easily later.
