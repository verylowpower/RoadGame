# Session Handover Notes - RoadGame

## 1. Goal

Develop a road-building game in Unity 3D (URP `6000.6.8f1`) at workspace `F:\UnityProject\RoadGame` following this gameplay loop:
- Start with 1 house at `(0, 0)`, then automatically spawn 1 additional house randomly within a configured radius.
- The player drags the mouse to place road tiles connecting houses on the grid.
- Once connected, vehicles start traveling back and forth between connected houses.
- After connecting a new house, the system continues randomly spawning another house within a valid range and repeats the loop.

Working model changed in this session: the user keeps authority (design, scope, algorithm choice, final review, Unity Editor work, Git commits) and coding is delegated to project subagents inside an approved plan. The former rule "the user writes 100% of the gameplay code" is retired. See `Agents.md` Sections 1 and 3 and `AGENT_WORKFLOW.md`.

## 2. Current Status

Repository: `https://github.com/verylowpower/RoadGame.git`, branch `feature/road-function` checked out. HEAD is `a718cfa` (`feat(house): add 4-bit HouseDirection flags enum and property`). Recent commits: `81bd41f` (require logging coaching Q&A in `note.md`), `03e86f3` (GDD, Git workflow, learning log, roadmap sync), `b6e3de2` (Unity VCS guard pipeline and coaching skill).

Documentation pairs at the workspace root: `README`, `plan`, `handover`, `Agents`, `GDD`, `GIT_WORKFLOW`, `LEARNING_LOG`, and the new `AGENT_WORKFLOW` (English tracked, Vietnamese `*.vi.md` ignored). `note.md` stays local and untracked.

Agent infrastructure added this session:
- `.opencode/opencode.json`: sets `roadgame-lead` as the project default agent.
- `.opencode/agents/roadgame-lead.md`: primary orchestrator, five gates, delegates only to the project roster. May edit `note.md` only; shell limited to `git status`, `git diff`, `git log`. Uses Unity MCP to read Editor state, import scripts under `Assets/2.Script/` for compilation, and read or clear the console; never edits assets or drives Play mode.
- `.opencode/agents/roadgame-planner.md`: read-only planner, cannot edit, cannot run shell except `git status` and `git diff`; no Unity MCP.
- `.opencode/agents/roadgame-implementer.md`: may edit only `Assets/2.Script/`, explicitly denied `.meta` under that folder and everything else; shell limited to `git status` and `git diff`; uses Unity MCP to import its changed scripts and read the console for the compile check.
- `.opencode/agents/roadgame-reviewer.md`: read-only review against the structured checklist.
- `.opencode/agents/roadgame-researcher.md`: read-only research on Unity, URP, Input System, package, and C# facts, restricted to official sources; no edit and no shell.
- `.opencode/agents/roadgame-debugger.md`: states the root cause from console evidence, then applies one minimal fix inside `Assets/2.Script/`; uses Unity MCP to compile and read the console after the fix; never runs a .NET build against the Unity projects.
- `.opencode/agents/roadgame-docs-sync.md`: may edit `*.md` only, denied `Assets/` and `note.md`; no Unity MCP.
- Unity MCP permissions (updated 2026-12-17): every RoadGame agent denies `unity_*` first; lead, implementer, and debugger allow `unity_Unity_ManageEditor`, `unity_Unity_ManageAsset`, `unity_Unity_ReadConsole`, `unity_Unity_GetConsoleLogs`; the reviewer allows only `ManageEditor` and the two console readers. No agent uses Unity MCP to edit assets, scenes, prefabs, `.meta`, tags, or layers, or to call Play, Pause, or Stop. The lead triggers the compile check itself and asks the user only at the Play mode checkpoint.
- `.opencode/agents/roadgame-lookup.md`: fixed broken frontmatter (missing `---`) so it is a read-only subagent that denies `unity_*`.
- `AGENT_WORKFLOW.md` / `AGENT_WORKFLOW.vi.md`: five gates (thinking, planning, approval, implement and review, close), prompt recipes, context and token optimization rules, guardrails, definition of done, fallback rules, anti-patterns.
- `.agents/skills/code-thinking-coach/SKILL.md` updated: Steps 1 and 2 remain developer-owned thinking; Step 3 is planning plus delegated implementation; Step 4 review; Step 5 learning log. `references/review-checklist.md` gained a Section 0 for agent-run checks (plan traceability, boundary respect, public surface, debug residue, verification honesty).

Phase 1 to Phase 3 are complete and committed. Phase 3.5 is implemented and reviewed, not fully verified in Unity, and uncommitted.

Phase 3.5 code state:
- `Assets/2.Script/House/House.cs`: `HouseDirection` 4-bit flags enum, `HouseDirect` property, `Init` resets `HouseDirect`; unused `using System.Reflection;` removed.
- `Assets/2.Script/Manager/GameController.cs`: `RoadCheck()` is two passes. Pass 1 only measures: each house refreshes `HouseDirect` via `GetHouse4Face`, then `HouseDirect != House.HouseDirection.Empty && pathFinder.BFSCheck(h)` is compared against the previous `IsConnected`, and the house goes to a connect list or a disconnect list. Pass 2a sets `IsConnected = true` and spawns a successor when `HasSpawnedSuccessor` is false. Pass 2b sets `IsConnected = false` and raises `HaveDisconnectHouse` through a null-conditional. The early-return guard also requires `gridManager`. Removed the unused `using Unity.Mathematics;` and a commented-out `Debug.Log`.
- `Assets/2.Script/Traffic/PathFinder.cs`: `BFSCheck` no longer requires the target house to have `IsConnected == true`; a house is connected when a road-only path reaches any other house. Signature, traversal, visited set, start-house exclusion, and null guards are unchanged.
- `Assets/1.Scenes/Propotype.unity`: modified wiring, uncommitted.

Open items carried as known debt (`roadgame-reviewer` returned pass with fixes, no Blocker):
1. `PathFinder` holds its own serialized `gridManager`. If only `GameController.gridManager` is wired, the first road change disconnects every house silently.
2. Each road change re-measures every house with a non-empty bitmask through BFS, one road-graph traversal per house. This is a deliberate phase 3.5 cost.
3. If `HouseSpawner.SpawnHouseNear` fails silently, `HasSpawnedSuccessor` is already consumed and house production stops.
4. Not verified in Unity: a junction tile holding several houses being deleted and replaced; several houses changing state in one event; a dead-end road leaving a non-empty bitmask; deleting every road and then reconnecting two arbitrary houses; the origin house losing all its roads.

Verified by the user in Unity play mode: first connection spawns one successor; deleting the road disconnects and raises the event; reconnecting a house does not spawn twice for a house that already spawned. One report of "no new house on reconnect" was a drag that left a cell offset, so the road was not 4-connected to the house. `RoadBuilder` behaved as designed. The game still has no red feedback on mouse release, which stays a phase 5 item.

Phase 4 (Vehicle Traffic) is complete. The user confirmed in Unity play mode that it runs correctly. The Demo test case feature is also complete. Both are uncommitted.

Phase 4 code state:
- `Assets/2.Script/Traffic/PathFinder.cs`: `FindPath(House, House)` and `FindPath(Vector2Int, House)` run BFS over `Road` cells only. A house is a start or end point only. Both return an empty list when the destination cannot be reached.
- `Assets/2.Script/Traffic/Vehicle.cs` (new): moves with `MoveTowards` and `Slerp`, speed 2, lane offset 0.2 along `Cross(up, dir)`. `Init` places the vehicle at the center of its first cell. `CurrentCell` returns the cell the vehicle is heading toward while it moves. It raises `ReachedDestination`.
- `Assets/2.Script/Traffic/TrafficManager.cs` (new): spawns exactly one vehicle for each house that becomes connected through `HaveConnectHouse`. It picks a random destination with `FindPath`, replans on `OnRoadRemoved` while a route still exists, destroys a vehicle when no route remains, and wakes idle vehicles on `OnRoadChanged`. It exposes `ClearVehicles()`.
- `Assets/2.Script/Manager/GameController.cs`: new public event `Action<House> HaveConnectHouse`, raised after `IsConnected` is set and after the `HasSpawnedSuccessor` block.
- `Assets/2.Script/Grid/GridManager.cs`: new hook `ClearAllCells()`.
- `Assets/2.Script/House/HouseSpawner.cs`: new hook `ClearSpawnedHouses()`.
- `Assets/2.Script/Demo/TestCaseDemo.cs` (new) and `Assets/2.Script/Demo/Resources/TestCases.json` (new): the test case runner. It bootstraps itself through `[RuntimeInitializeOnLoadMethod]` inside `#if UNITY_EDITOR || DEVELOPMENT_BUILD`. It draws an OnGUI HUD with buttons T1 to T12 and a Clear button. It reads the scenarios with `Resources.Load<TextAsset>`, resets the scene (vehicles, spawned houses, road tiles, all cells, then restores null references), builds the scene described in the JSON, and runs the actions by `Time.time`. It turns `RoadBuilder` off while a test runs. T12 uses reflection to set `nullReferences`.
- `Assets/3.Prefab/Vehical.prefab` (created by the user) and `Assets/1.Scenes/Propotype.unity` (wiring changed by the user) are modified.

Known debt from Phase 4 and the Demo, carried forward:
1. The origin house at `(0, 0)` spawns no vehicle because it was already connected at start.
2. Deleting a connection and reconnecting the house spawns another vehicle. This matches the chosen no-cap rule.
3. When a vehicle reroutes, it can drive briefly over a cell that was just removed.
4. Turning around at a house causes a lateral slide of about 0.4.
5. `ClearSpawnedHouses` called alone does not clear `cells`.
6. `ClearAllCells` raises no event.
7. The demo bootstrap does not survive a scene load.
8. The JSON file sits in `Resources`, so it enters release builds.
9. OnGUI allocates strings every frame.

Completed since Phase 4, all uncommitted and closed at their play-mode checkpoints:
- Camera focus, pan, zoom, and rotate in `CameraController`: one focus slot where the last request wins, connection focus on the new house and the shortest path, spawn focus outside the viewport margin with the manual cooldown, middle-drag pan, wheel zoom, and rotation input. `HouseSpawner.HouseSpawned(House)` is the additive event raised after `spawnedHouse.Add(newHouse)`; do not re-add `using System;` in `HouseSpawner.cs`, because it makes `Random.Range` ambiguous (CS0104).
- Clear-all-roads button in the demo HUD that keeps the houses: `GridManager.RemoveAllRoadCells()`, `RoadBuilder.ClearAllRoads()`, and the `Xoa duong (giu nha)` button in `TestCaseDemo`.
- Visual feedback: red flash on an invalid road placement, unconnected tint, and spawn scale.
- Multi-cell house footprints from `HouseDatabase.json` (`HouseModelDatabase`, `HouseFootprint`) and the Editor baker `BuildingDatabaseBaker`.
- Vehicle hide-in-house and traffic jam rules in `TrafficManager` and `Vehicle`.
- Container parents `Roads`, `Houses`, and `Vehicles` so the scene hierarchy stays readable.
- Base under every house, including a 1-cell footprint (latest task, closed): `HouseSpawner` builds a base under every footprint cell, and the earlier multi-cell-only condition `HasMultiCellFootprint` was removed. Reviewer returned pass, compile is clean with 0 errors and 0 warnings, and the user accepted closing it at the play-mode checkpoint without detailed observations. Known debt: the fallback when no model or database exists leaves a cube placeholder that can sink into the base.

Working tree state: heavily uncommitted. Phase 3.5, Phase 4, the Demo, and every task above sit together in the working tree with the shared files listed below.

Next step: continue `plan.md`; next item: RoadTile auto-tiling with the 4-bit bitmask. See Section 5.

Uncommitted and untracked items a fresh instance must not blindly stage:
- Modified and intended: `Assets/1.Scenes/Propotype.unity`, `Assets/2.Script/House/House.cs`, `Assets/2.Script/Manager/GameController.cs`, `Assets/2.Script/Traffic/PathFinder.cs`, `Agents.md`, `GDD.md`, `README.md`, `plan.md`, `handover.md`, `.agents/skills/code-thinking-coach/SKILL.md`, `.agents/skills/code-thinking-coach/references/review-checklist.md`.
- Modified and uncommitted for the camera and clear-roads tasks (AUTO run, not closed): `Assets/2.Script/Manager/CameraController.cs` (modified; its `.meta` is already tracked), `Assets/2.Script/House/HouseSpawner.cs`, `Assets/2.Script/Road/RoadBuilder.cs`, `Assets/2.Script/Grid/GridManager.cs`, `Assets/2.Script/Demo/TestCaseDemo.cs`, `Assets/1.Scenes/Propotype.unity` (CameraController wiring pending). `HouseSpawner.cs`, `GridManager.cs`, `TestCaseDemo.cs`, and `Propotype.unity` are shared with Phase 4 and the Demo, so do not split them by file.
- Modified and uncommitted for Phase 4 and the Demo: `Assets/2.Script/Traffic/PathFinder.cs`, `Assets/2.Script/Traffic/Vehicle.cs` (new), `Assets/2.Script/Traffic/TrafficManager.cs` (new), `Assets/2.Script/Manager/GameController.cs`, `Assets/2.Script/Grid/GridManager.cs`, `Assets/2.Script/House/HouseSpawner.cs`, `Assets/2.Script/Demo/TestCaseDemo.cs` (new), `Assets/2.Script/Demo/Resources/TestCases.json` (new), `Assets/3.Prefab/Vehical.prefab`, `Assets/1.Scenes/Propotype.unity`, and the `.meta` files Unity generated for them. `GameController.cs`, `PathFinder.cs`, and `Propotype.unity` also hold Phase 3.5 changes, so Phase 3.5 and Phase 4 cannot be split by file.
- `Packages/manifest.json` and `Packages/packages-lock.json` gained `com.unity.ai.assistant` `2.23.0-pre.1` plus its dependencies. This is a user-side change, not part of Phase 3.5.
- `ProjectSettings/Packages/com.unity.ai.assistant` is untracked and belongs with that package change.
- `Assets/Editor.meta` is untracked while `Assets/Editor/` appears empty. Staging the orphan `.meta` alone would fail the CI meta check; confirm the folder before committing either.
- `.opencode/` is new: `opencode.json` sets the project default agent, and `.opencode/agents/` holds the seven RoadGame agent files. Commit it together with `AGENT_WORKFLOW.md` as workflow infrastructure.
- Ignored or intentionally untracked: all `*.vi.md`, `note.md`.

## 3. Key Decisions and Why

Working model:
- Agents may write gameplay code only after the user approves a plan. The plan is the contract; a verbal spec in chat is not enough. This keeps the design authority and the review gate while removing the typing bottleneck.
- Implementation is delegated to `roadgame-implementer`, review to `roadgame-reviewer`, research to `roadgame-researcher`, failure diagnosis to `roadgame-debugger`, and documentation pairing to `roadgame-docs-sync`. Separation prevents the implementer from grading its own work.
- `roadgame-lead` is the default entry point so the roster is enforced by configuration instead of habit. Model assignment differs by role: researcher on `vilao/occ/claude-sonnet-5`, debugger on `vilao/claude-opus-5-5`, the rest on `vilao/chib/deepseek-v4.1-flash`. OpenCode V2 ignores deprecated per-agent `temperature` and `tools` fields, so access stays in `permissions`.
- Permissions are enforced in `.opencode/agents/*.md` frontmatter instead of prompt wording, so a boundary violation fails instead of being politely ignored.
- The developer still produces the thinking in Step 1 and Step 2 of the coaching pipeline. Delegation starts only at Step 3, which is why `code-thinking-coach` was updated instead of deleted.
- One implementer at a time per folder, one plan per run, plan copied verbatim into the run. Parallel implementers create conflicting diffs and unreviewable history.
- Unity Editor keeps ownership of `.meta`, scenes, prefabs, materials, and `.asset` files. Agents never hand-edit YAML or `.meta`.
- The user commits. No agent commits or pushes.
- Context discipline: `handover.md` plus the touched scripts, targeted reads, no whole-repository scans, small verifiable runs.

Technical, unchanged:
- Grid-based top-down architecture using `Vector2Int` converted to 3D via `(x * cellSize, 0, y * cellSize)`.
- `Dictionary<Vector2Int, CellData>` with `CellData` as a class for infinite expansion and direct references to `House` and `RoadTile`.
- `GridManager.SetCell(pos, type, House house = null, RoadTile roadTile = null)` keeps its parameter order for existing callers.
- `GetNeighbor4` order stays North, East, South, West to match the 4-bit bitmask.
- New Input System only (`Mouse.current`), no legacy `Input.GetMouseButton`.
- `House.HasSpawnedSuccessor` is never reset, `minDistanceBetweenHouses >= 2` stays, and pathfinding traverses `Road` cells only.

Phase 3.5 semantics:
- Free multi-direction connections; up to 4 road branches touching the 4 cardinal faces, tracked by `HouseDirection`.
- Free deletion of any road tile; no separate diagonal check because 4-neighbor BFS already treats diagonals as unconnected.
- A house is isolated only when it has no connection to any other house. Losing one of two links does not count; an independent connected pair stays valid.
- `PathFinder.BFSCheck` no longer requires `IsConnected == true` on the target. A house counts as connected when a road-only path reaches any other house; the start house is skipped. The earlier rule caused a one-event lag between two fresh houses and blocked reconnection after a full disconnect.
- `GameController` publishes `HaveDisconnectHouse(Vector2Int)` only on a `true` to `false` transition, keeping presentation out of `GridManager` and `PathFinder`. The origin house at `(0, 0)` is not exempt. A cluster of houses connected only to each other still counts as connected.
- Two-pass `RoadCheck`: measure every house first, then write state, so the write does not change the inputs of the same pass. `House.HasSpawnedSuccessor` is never reset on disconnect, so repeated disconnect and reconnect cannot farm houses. At most one house holds `HasSpawnedSuccessor == false` at a time, so no spawn cap is needed. Caveat: see open item 3 in Section 2.

Phase 4 semantics:
- Vehicles move only on `Road` cells. Houses are route start and end points only, so a route never passes through an intermediate house.
- `Vehicle.CurrentCell` returns the cell being approached, not the cell just left. A reroute therefore never makes the vehicle step back one cell.
- `Vehicle.Init` owns the initial placement because `Instantiate` is called without a position. Without it, the vehicle appears at the prefab origin and cuts across the map.
- One vehicle is spawned per connection event through `HaveConnectHouse`. No cap is applied, by choice.
- A vehicle unsubscribes from `ReachedDestination` before it is destroyed.
- Demo expected values are taken from what the real code produces, not from assumed numbers. The demo reset destroys vehicles first, then houses, then the grid, and waits for Destroy to finish before rebuilding. The runner turns off player input so results are deterministic.

## 4. Ruled Out

- Full agent autonomy without an approved plan, or agents inventing design, balance values, or new systems.
- Agents editing `.meta`, scene YAML, prefab YAML, materials, `ProjectSettings/`, or `Packages/`.
- Agents committing, pushing, or staging files.
- The reviewer applying its own fixes, and the implementer re-planning instead of following the approved plan.
- Removing the coaching pipeline entirely. Steps 1 and 2 remain developer-owned thinking.
- Running two implementers in parallel on the same folder.
- AI writing gameplay code inline in chat replies during the design phase.
- Changing `SetCell` parameter order, `GetNeighbor4` direction order, `CellData` to a struct, or allowing traversal through intermediate `House` cells.
- Blocking road deletion or cascading deletion on corners and junctions.
- Resetting `HasSpawnedSuccessor` on disconnect.
- Exempting the origin house at `(0, 0)` from disconnect, and adding a spawn cap. Both were considered and rejected.
- Keeping the BFS target `IsConnected == true` condition, because it caused a one-event lag and blocked full reconnection.
- Committing `*.vi.md`, committing `note.md`, adding `note.md` to `.gitignore`, or merging WIP code into `main`.
- Mixing JSON save/load, house types, or camera and UI feedback into Phase 3.5 scope.

## 5. Immediate Next Step

Every task in Section 2 is closed, including the camera and clear-roads tasks. Continue `plan.md`; next item: RoadTile auto-tiling with the 4-bit bitmask. Open it at Gate 1 with the user's own thinking in Steps 1 and 2, then launch `roadgame-planner` only after that, and never launch the implementer before the user approves the plan.

The uncommitted work in Section 2 still needs committing before or alongside that:
1. Commit with Conventional Commits, staging only English docs (`*.md`) and the feature files listed in Section 2, each with its `.meta` as Unity generated it. Confirm the `Assets/Editor.meta` orphan first. Do not stage `Packages/`, `ProjectSettings/Packages/`, `.opencode/`, `*.vi.md`, or `note.md`.
2. Phase 3.5 and Phase 4 share `GameController.cs`, `PathFinder.cs`, and `Propotype.unity`. Decide with the user whether they go in one commit or two. The Demo files and the Phase 4 traffic files can be a separate commit.
3. Commit the workflow infrastructure (`.opencode/` and `AGENT_WORKFLOW.md`) in its own commit.
