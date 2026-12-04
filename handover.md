# Session Handover Notes - RoadGame Project

## 1. Goal
Develop a road-building game in Unity 3D (URP) at workspace `f:/UnityProject/RoadGame` following this gameplay loop:
- Start with 1 house at `(0, 0)`, then automatically spawn 1 additional house randomly within a configured radius.
- The player drags the mouse to place road tiles connecting houses on the grid.
- Once connected, vehicles start traveling back and forth between connected houses.
- After connecting a new house, the system continues randomly spawning another house within a valid range and repeats the loop.

Mandatory AI working rules:
- The user writes all code independently. AI acts as planner, concept explainer, bug reviewer, and helper on request (do not modify or write gameplay code directly unless explicitly asked by the user).
- Important rule: From now on, do NOT suggest ready-made code (do not write sample code snippets or solution code). Only provide direction, problem analysis, and algorithmic thinking so the user can write the code themselves.
- Documentation and plan formatting: avoid special decorative characters (do not use markdown tables, mermaid, emojis, or decorative symbols).

## 2. Current Status
The 5-Phase plan document is at `f:/UnityProject/RoadGame/plan.md`.
Actual folder structure under `Assets` includes `1.Scenes`, `2.Script`, and `3.Prefab`.

Completed:
- Phase 1 (Grid Foundation):
  - `Assets/2.Script/Grid/CellData.cs`: Defined enum `CellType` (`Empty`, `House`, `Road`) and class `CellData` (`type`, `house`, `roadTile`, `GridPos`).
  - `Assets/2.Script/Grid/GridManager.cs`: Implemented `Dictionary<Vector2Int, CellData>`, `WorldToGrid`, `GridToWorld`, `IsCellEmpty`, `GetNeighbor4`, `SetCell(pos, type, house = null, roadTile = null)`, `GetCell`, and `OnDrawGizmos` drawing a 21x21 grid with colored cells.
- Phase 2 (House Spawning and Range Rules):
  - `Assets/3.Prefab/House.prefab`: Temporary house prefab created.
  - `Assets/2.Script/House/House.cs`: Implemented `GridPos`, `IsConnected`, `HasSpawnedSuccessor`, and `Init`.
  - `Assets/2.Script/House/HouseSpawner.cs`: Implemented `SpawnedHouses`, `SpawnHouseAt`, `TryFindValidSpawnCell` (checking radius, empty cell, minimum distance between houses, and auto-expanding radius up to 5 times), `SpawnHouseNear`, `SpawnInitialHouses`, and `Start`.
- Phase 3 Stage 3.1 (Mouse drag road placement and removal):
  - `Assets/3.Prefab/Road.prefab`: Temporary road prefab created.
  - `Assets/2.Script/Road/RoadTile.cs`: Basic version storing `GridPos` and `Init` (4-bit Bitmask auto-tile deferred to Phase 5).
  - `Assets/2.Script/Road/RoadBuilder.cs`: Implemented `TryGetMouseToGrid` (New Input System `Mouse.current` with `y = 0` plane raycast), `Update` (mutually exclusive place and remove branches), `PlaceRoad` (places road, updates `GridManager`, invokes `OnRoadChanged`), `RemoveRoad` (gets `CellData` via `GetCell`, checks `Road` type, destroys `roadTile` GameObject, clears cell back to `Empty` via `SetCell`, invokes `OnRoadRemoved` and `OnRoadChanged`), and verified on scene `Assets/1.Scenes/Propotype.unity`.

Pending:
- Phase 3 Stage 3.2: `Assets/2.Script/Traffic/Pathfinder.cs` (BFS checking house connectivity).
- Phase 3 Stage 3.3: `Assets/2.Script/Core/GameManager.cs` (listens to road-placement events to mark `Connected` and spawn a new house).
- Phase 4: Pathfinding `FindPath`, `TrafficManager`, `Vehicle`.
- Phase 5: Polish (Bitmask auto-tile for `RoadTile`, top-down camera, visual effects, optimization).

## 3. Key Decisions and Why
- Grid-based Top-Down architecture using `Vector2Int` converted to 3D via `(x * cellSize, 0, y * cellSize)`: Easy road snapping, empty-cell checks, BFS or A*, and future 4-bit Bitmask auto-tiling.
- Using `Dictionary` with key `Vector2Int` and value `CellData` in `GridManager`: Allows the map to expand infinitely in all 4 directions.
- `CellData` is a class (not a struct): Makes it easy to store direct references to `House` and `RoadTile` for road removal and connectivity checks.
- Keep parameter order in `GridManager.SetCell` as `(pos, type, House house = null, RoadTile roadTile = null)`: Avoids breaking existing 3-argument calls in `HouseSpawner.cs`.
- `GetNeighbor4` returns the 4 fixed directions in order up, right, down, left (North, East, South, West): Matches the order needed later for 4-bit Bitmasking.
- Use New Input System (`UnityEngine.InputSystem` with `Mouse.current`) plus `Plane(Vector3.up, Vector3.zero)` raycast: Compatible with the installed package and requires no ground collider.
- Anti-exploit and anti-soft-lock safeguards:
  - Each `House` has `HasSpawnedSuccessor` flag to prevent deleting and reconnecting roads for infinite house spawning.
  - Keep `minDistanceBetweenHouses` at 2 or above so space for road tiles is always preserved.
  - `Pathfinder.FindPath` only traverses `Road` cells (`House` is only the start and end point) so vehicles do not drive through intermediate houses.
- Two-way lane separation for vehicles (Phase 4): Offset waypoints to the right of travel direction using `Vector3.Cross(Vector3.up, dir).normalized * laneOffset`.
- Defer `RoadTile` 4-bit Bitmask auto-tiling for later: Prioritize completing the Phase 3 gameplay loop with simple road blocks first.
- Current event names in `RoadBuilder` are `OnRoadChanged` and `OnRoadRemoved` (note for connecting `GameManager` and `TrafficManager` later).

## 4. Ruled Out
- AI writing code directly or providing complete sample code snippets: Ruled out because the user wants to practice programming thinking and write all code themselves.
- Legacy Input (`Input.GetMouseButton`): Ruled out because the project uses the New Input System.
- Fixed-size 2D array for Grid: Ruled out because it is hard to expand infinitely as the city grows.
- Using `struct` for `CellData`: Ruled out to avoid inconvenience when updating states and storing object references.
- Allowing pathfinding through intermediate `House` cells: Ruled out to prevent vehicles from cutting across other houses.

## 5. Immediate Next Step
Implement Stage 3.2 and Stage 3.3 to complete the Phase 3 loop (guide thinking only, do not write ready-made code for the user):
1. Create `Assets/2.Script/Traffic/Pathfinder.cs` (holding a `GridManager` reference).
2. Implement BFS logic checking whether an unconnected house (`IsConnected == false`) has reached at least one connected house (using `Queue<Vector2Int>`, `HashSet<Vector2Int>` to avoid revisit loops, `GridManager.GetNeighbor4` for 4 neighbors, traversing `Road` cells, and returning `true` upon reaching another house with `IsConnected == true`).
3. Create `Assets/2.Script/Core/GameManager.cs` listening to `RoadBuilder.OnRoadChanged`, iterating `HouseSpawner.SpawnedHouses`, setting `IsConnected = true` for newly connected houses, and if `HasSpawnedSuccessor == false`, setting it to `true` and calling `HouseSpawner.SpawnHouseNear` to spawn the next house.
4. Attach `Pathfinder` and `GameManager` to scene `Assets/1.Scenes/Propotype.unity` to test the full Phase 3 loop (connecting House 1 and House 2 spawns House 3, connecting House 3 spawns House 4).
