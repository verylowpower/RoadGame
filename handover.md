# Session Handover Notes - RoadGame Project

## 1. Goal
Develop a road-building game in Unity 3D (URP `6000.6.8f1`) at workspace `f:/UnityProject/RoadGame` following this gameplay loop:
- Start with 1 house at `(0, 0)`, then automatically spawn 1 additional house randomly within a configured radius.
- The player drags the mouse to place road tiles connecting houses on the grid.
- Once connected, vehicles start traveling back and forth between connected houses.
- After connecting a new house, the system continues randomly spawning another house within a valid range and repeats the loop.

Mandatory AI working rules (documented in `Agents.md` and `Agents.vi.md`):
- The user writes all code independently. AI acts as planner, concept explainer, bug reviewer, and helper on request (do not modify or write gameplay code directly unless explicitly asked by the user).
- Do not suggest ready-made code: Never write sample code snippets or solution code for gameplay tasks. Only provide direction, problem analysis, and algorithmic thinking so the user can write the code themselves.
- Documentation and response formatting: Avoid special decorative characters (do not use markdown tables, mermaid diagrams, emojis, or decorative symbols).
- Bilingual documentation sync: Maintain both English (`*.md`) and Vietnamese (`*.vi.md`) versions for project docs (`README`, `plan`, `handover`, `Agents`, `GDD`). Whenever editing documentation, always update both the English and Vietnamese files.
- Git commit rule for documentation: When committing to Git, commit only the English `*.md` files; keep all Vietnamese `*.vi.md` files local and ignored in `.gitignore`. Keep `note.md` strictly local and untracked (never commit it and never add it to `.gitignore`).

## 2. Current Status
Project docs include: `README.md` / `README.vi.md`, `plan.md` / `plan.vi.md`, `handover.md` / `handover.vi.md`, `Agents.md` / `Agents.vi.md`, `GDD.md` / `GDD.vi.md` (all `*.vi.md` files are listed in `.gitignore`), plus local untracked `note.md` (never commit, never add to `.gitignore`).
Actual folder structure under `Assets` includes `1.Scenes`, `2.Script`, `3.Prefab`, and `4.Resources/Material`.

Git state at `https://github.com/verylowpower/RoadGame.git`:
- Branch `main` is at commit `88d51fe` (`add Readme`, containing only English docs and `.gitignore` on top of `Initial check-in`).
- Branch `feature/road-function` (currently checked out) is at commit `dfede56` (`Complete Phase 3 GameController and update docs`, pushed to `origin/feature/road-function`).
- Uncommitted local changes: `.gitignore` (added `GDD.vi.md`), `GDD.md`, `plan.md`, and `handover.md` (plus ignored `*.vi.md` files and intentionally untracked `note.md`).

Completed:
- Phase 1 (Grid Foundation):
  - `Assets/2.Script/Grid/CellData.cs`: Defined enum `CellType` (`Empty`, `House`, `Road`) and class `CellData` (`type`, `house`, `roadTile`, `GridPos`).
  - `Assets/2.Script/Grid/GridManager.cs`: Implemented `Dictionary<Vector2Int, CellData>`, `WorldToGrid`, `GridToWorld`, `IsCellEmpty`, `GetNeighbor4`, `SetCell(pos, type, house = null, roadTile = null)`, `GetCell`, and `OnDrawGizmos` drawing a 21x21 grid with colored cells.
- Phase 2 (House Spawning and Range Rules):
  - `Assets/3.Prefab/House.prefab`: Temporary house prefab created.
  - `Assets/2.Script/House/House.cs`: Implemented `GridPos`, `IsConnected`, `HasSpawnedSuccessor`, and `Init`.
  - `Assets/2.Script/House/HouseSpawner.cs`: Implemented `SpawnedHouses`, `SpawnHouseAt`, `TryFindValidSpawnCell` (checking radius, empty cell, minimum distance between houses, and auto-expanding radius up to 5 times), `SpawnHouseNear`, `SpawnInitialHouses`, and `Start`.
- Phase 3 Stage 3.1 (Mouse drag road placement and removal):
  - `Assets/3.Prefab/Road.prefab` and `Assets/4.Resources/Material/`: Temporary prefabs and materials created for houses and roads.
  - `Assets/2.Script/Road/RoadTile.cs`: Basic version storing `GridPos` and `Init` (4-bit Bitmask auto-tile deferred to Phase 5).
  - `Assets/2.Script/Road/RoadBuilder.cs`: Implemented `TryGetMouseToGrid` (New Input System `Mouse.current` with `y = 0` plane raycast), `Update` (mutually exclusive place and remove branches), `PlaceRoad`, `RemoveRoad`, invoking `OnRoadChanged` and `OnRoadRemoved`, verified on scene `Assets/1.Scenes/Propotype.unity`.
- Phase 3 Stage 3.2 (BFS connectivity check):
  - `Assets/2.Script/Traffic/PathFinder.cs`: User implemented `public bool BFSCheck(House startHouse)` using local `Queue<Vector2Int>` and `HashSet<Vector2Int>`, inspecting 4 neighbors via `GridManager.GetNeighbor4`, traversing only `CellType.Road` cells, and returning `true` when reaching another `House` with `IsConnected == true`.
- Phase 3 Stage 3.3 (Expansion loop wiring and scene integration):
  - `Assets/2.Script/Manager/GameController.cs`: Implemented `RoadCheck()` listening to `RoadBuilder.OnRoadChanged` via `OnEnable`/`OnDisable`, with null guards, two-pass local `List<House>` collection, marking `IsConnected = true`, checking `!HasSpawnedSuccessor`, and calling `HouseSpawner.SpawnHouseNear(h.GridPos)`. Includes commented event placeholder `//public event Action<House> NewHouseSpawned;` for Phase 4.
  - `Assets/2.Script/House/HouseSpawner.cs`: Marked `spawnedHouse` list as `readonly`.
  - `Assets/1.Scenes/Propotype.unity`: Attached `PathFinder` and `GameController` to the `Controller` GameObject with all Inspector references assigned (`gridManager`, `houseSpawner`, `roadBuilder`, `pathFinder`).
- In-progress stub:
  - `Assets/2.Script/Manager/CameraController.cs`: Created as an empty placeholder (`using UnityEngine;` only).
- Documentation and Planning updates:
  - Created bilingual GDD template (`GDD.md` and `GDD.vi.md`) pre-filled from current code and `plan.md`, with `[TBD]` / `[Điền sau]` placeholders for theme, art, audio, UI, and economy.
  - Updated `plan.md` and `plan.vi.md` with Phase 3.5 (free multi-direction connections and branching roads), Phase 5 QoL placeholders (Undo and Camera improvements to be detailed later), and Phase 6 (house types, needs, and overhead dialog).
  - Saved the user's design brainstorm in local untracked `note.md`.

Pending:
- Phase 3.5 (Next Priority): Remove 1-1 connection limit (allow all 4 cardinal directions, up to 4 connected houses per house) and support branching/intersecting roads cleanly across `RoadBuilder` and `PathFinder`.
- Phase 4: Shortest-path `PathFinder.FindPath`, `Vehicle`, `TrafficManager` (including multi-house connection limit up to 4 and enabling/renaming the house-connected event on `GameController` so `TrafficManager` can subscribe).
- Phase 5: Polish and QoL (QoL: Undo and camera improvements to be detailed later; Polish: 4-bit Bitmask auto-tile for `RoadTile`, visual effects, object pooling for `Vehicle`, optional advanced traffic).
- Phase 6 (Planned Later): Multiple house types, house needs/demands system, and overhead dialog system above each house showing needs to guide player connections.

## 3. Key Decisions and Why
- Grid-based Top-Down architecture using `Vector2Int` converted to 3D via `(x * cellSize, 0, y * cellSize)`: Easy road snapping, empty-cell checks, BFS or A*, and future 4-bit Bitmask auto-tiling.
- Using `Dictionary` with key `Vector2Int` and value `CellData` in `GridManager`: Allows the map to expand infinitely in all 4 directions.
- `CellData` is a `class` (not a `struct`): Makes it easy to store direct references to `House` and `RoadTile` for road removal and connectivity checks.
- Keep parameter order in `GridManager.SetCell` as `(pos, type, House house = null, RoadTile roadTile = null)`: Avoids breaking existing 3-argument calls in `HouseSpawner.cs`.
- `GetNeighbor4` returns the 4 fixed directions in order up, right, down, left (North, East, South, West): Matches the order needed later for 4-bit Bitmasking.
- Use New Input System (`UnityEngine.InputSystem` with `Mouse.current`) plus `Plane(Vector3.up, Vector3.zero)` raycast: Compatible with the installed package and requires no ground collider.
- Anti-exploit and anti-soft-lock safeguards:
  - Each `House` has `HasSpawnedSuccessor` flag to prevent deleting and reconnecting roads for infinite house spawning.
  - Keep `minDistanceBetweenHouses` at 2 or above so space for road tiles is always preserved.
  - Pathfinding only traverses `Road` cells (`House` is only the start and end point) so vehicles and BFS do not pass through intermediate houses.
- Two-way lane separation for vehicles (Phase 4): Offset waypoints to the right of travel direction using `Vector3.Cross(Vector3.up, dir).normalized * laneOffset`.
- Defer `RoadTile` 4-bit Bitmask auto-tiling to Phase 5: Prioritize completing the Phase 3 gameplay loop with simple road blocks first.
- Current event names in `RoadBuilder` are `OnRoadChanged` and `OnRoadRemoved` (note for wiring `GameController` and `TrafficManager`).
- Coordinator script uses folder `Assets/2.Script/Manager/` and class/file name `GameController` (`Assets/2.Script/Manager/GameController.cs`) instead of `Core/GameManager.cs`.
- Exact file/class name `PathFinder` (capital `F`) with `BFSCheck(House startHouse)`, declaring `Queue<Vector2Int>` and `HashSet<Vector2Int>` locally inside the method so every search starts clean.
- Bilingual docs and Git branch workflow: Keep English (`*.md`) committed and Vietnamese (`*.vi.md`) local and gitignored; active gameplay code stays on `feature/road-function` while `main` stays clean with documentation.
- House connection limit: Each house is no longer limited to connecting with 1 other house (latest-to-next chain); all 4 cardinal directions can connect, allowing up to 4 connected houses per house so players freely choose connections.
- Road branching and intersections: Roads can branch off existing roads and cross/overlap into T-junctions and 4-way crossroads to make the network livelier.
- Deferred player-guidance systems (Phase 6): Overhead dialog above each house, house needs/demands, and multiple house types are planned later so players know which houses should connect.
- QoL scoping (Phase 5): Undo functionality and Camera improvements are recorded as short placeholders in Phase 5 QoL to be detailed later.
- Local `note.md` rule: Keep `note.md` strictly local and untracked; never commit it and never add it to `.gitignore`.

## 4. Ruled Out
- AI writing gameplay code directly or providing complete sample code snippets: Ruled out because the user wants to practice programming thinking and write all code themselves.
- Legacy Input (`Input.GetMouseButton`): Ruled out because the project uses the New Input System.
- Fixed-size 2D array for Grid: Ruled out because it is hard to expand infinitely as the city grows.
- Using `struct` for `CellData`: Ruled out to avoid inconvenience when updating states and storing object references.
- Allowing pathfinding through intermediate `House` cells: Ruled out to prevent vehicles from cutting across other houses.
- Storing `CellData` or keeping `Queue`/`HashSet` as class fields in `PathFinder`: Ruled out because `CellData` can be `null`/compared by reference and class-level fields risk stale state across BFS calls.
- Restricting houses to strict 1-to-1 latest-to-next connections or disallowing road branching/intersections: Ruled out in favor of 4-direction connections (up to 4 houses) and branching/crossroad networks.
- Committing `*.vi.md` files or pushing WIP gameplay code to `main`: Ruled out to keep the Git repository English-only for docs and isolate feature work on `feature/road-function`.
- Committing `note.md` or adding `note.md` to `.gitignore`: Explicitly ruled out by the user.

## 5. Immediate Next Step
Guide the user through the next phase (guide thinking only, do not write ready-made code for the user):
1. Start Phase 3.5 (Next Priority): Guide the user to design and implement removing the 1-1 connection limit (supporting up to 4 connections across all 4 directions) and verify/refine branching and intersecting roads (T-junctions and 4-way crossroads) across `House`, `RoadBuilder`, `PathFinder`, and `GameController`.
2. Next after Phase 3.5 is Phase 4 (Vehicle Traffic): Design `PathFinder.FindPath(House startHouse, House targetHouse)` using BFS with a parent-tracking `Dictionary<Vector2Int, Vector2Int>` traversing only `CellType.Road` cells, `Vehicle` movement with right-hand lane offset, and `TrafficManager` subscribing to `RoadBuilder.OnRoadRemoved` and a house-connected event on `GameController` (or `CameraController.cs` if the user prefers camera work first).
3. When the user requests committing the new documentation updates, stage only `.gitignore`, `GDD.md`, `plan.md`, and `handover.md` (never stage `note.md` or any `*.vi.md`).
