# Coding Thinking Learning Log - RoadGame

This log pairs with the workspace skill `code-thinking-coach` (`.agents/skills/code-thinking-coach/SKILL.md`) to track how each RoadGame feature is reasoned through, designed, reviewed, and reflected upon.

## 1. Pipeline Quick Reference

Run every new feature or bugfix through this 5-step loop:

1. Step 1 - Problem Decomposition: State the goal in one sentence, define inputs/outputs, separate persistent vs temporary state, and list edge cases before writing code.
2. Step 2 - Algorithm and Data Flow Design: Choose data structures (`Queue`, `HashSet`, `Dictionary`, `List`), assign class ownership, and describe the algorithm steps in plain language.
3. Step 3 - Guided Implementation (3-Tier Hint Ladder): Write the code yourself. When stuck, ask for one tier at a time:
   - Tier 1: Guiding question or concept name.
   - Tier 2: Step-by-step plain-language logic without C# syntax.
   - Tier 3: Exact logical pointer in your code or API name to look up.
4. Step 4 - Self-Test and Structured Review: Test edge cases in Unity first, then ask AI to review against `.agents/skills/code-thinking-coach/references/review-checklist.md`.
5. Step 5 - Learning Retrospective: Record what concept clicked, what mistake happened, your prevention rule, and your confidence score below.

How to trigger in chat:
- "Start Step 1 for [task]" to begin problem decomposition.
- "Check my Step 2 design for [task]" before coding.
- "Give me Hint Tier 1/2/3 for [problem]" when stuck.
- "Run Step 4 review on [script]" after testing in Unity.
- "Record Step 5 for [task]" to update both `LEARNING_LOG.md` and `LEARNING_LOG.vi.md`.

## 2. Pre-Code Thinking Sheet Template

Copy this block for each new task before opening your IDE:

- Task / Phase:
- Goal in one sentence:
- Inputs and Outputs:
- Data Structures and Class Ownership:
- Edge Cases to Watch Out For:
- Plain-Language Algorithm Steps:
- Manual Unity Test Cases:

## 3. Learning Log Entry Template

Copy this block after completing and verifying a task:

- Date and Task / Phase:
- What I Designed and Implemented:
- Core Programming / Unity Concept Mastered:
- Thinking Mistake or Bug Encountered and Prevention Rule:
- Self-Rated Confidence (1 to 5):
- Keywords to Review:

## 4. Completed Foundations Summary (Phases 1 to 3)

### Phase 1: Infinite Grid Foundation
- What Was Built: `CellType` enum and `CellData` class (`Assets/2.Script/Grid/CellData.cs`); `GridManager` using `Dictionary<Vector2Int, CellData>`, `WorldToGrid`, `GridToWorld`, `IsCellEmpty`, `GetNeighbor4`, `SetCell`, `GetCell`, and `OnDrawGizmos` (`Assets/2.Script/Grid/GridManager.cs`).
- Core Concept Mastered: [TBD]
- Thinking Mistake or Prevention Rule: [TBD]
- Self-Rated Confidence (1 to 5): [TBD]

### Phase 2: House Spawning and Range Rules
- What Was Built: `House` state tracking (`GridPos`, `IsConnected`, `HasSpawnedSuccessor` in `Assets/2.Script/House/House.cs`); `HouseSpawner` radius search with minimum house distance and fallback radius expansion (`Assets/2.Script/House/HouseSpawner.cs`).
- Core Concept Mastered: [TBD]
- Thinking Mistake or Prevention Rule: [TBD]
- Self-Rated Confidence (1 to 5): [TBD]

### Phase 3: Road Building, BFS Connectivity, and Expansion Loop
- What Was Built: `RoadBuilder` with New Input System `Mouse.current` raycast onto `Plane(Vector3.up, Vector3.zero)`, road placement/removal, `OnRoadChanged`, and `OnRoadRemoved` (`Assets/2.Script/Road/RoadBuilder.cs`); basic `RoadTile` (`Assets/2.Script/Road/RoadTile.cs`); `PathFinder.BFSCheck(House startHouse)` using local `Queue<Vector2Int>` and `HashSet<Vector2Int>` traversing `CellType.Road` only (`Assets/2.Script/Traffic/PathFinder.cs`); `GameController.RoadCheck()` two-pass loop and successor spawning (`Assets/2.Script/Manager/GameController.cs`).
- Core Concept Mastered: [TBD]
- Thinking Mistake or Prevention Rule: [TBD]
- Self-Rated Confidence (1 to 5): [TBD]

## 5. Active Workspace Entry

### Phase 3.5: 4-Way Connections and Branching/Intersecting Roads

Pre-Code Thinking Sheet:
- Task / Phase: Phase 3.5 - Remove 1-to-1 connection limit (support up to 4 connected houses per house) and support branching/intersecting roads (T-junctions and 4-way intersections).
- Goal in one sentence: [TBD]
- Inputs and Outputs: [TBD]
- Data Structures and Class Ownership: [TBD]
- Edge Cases to Watch Out For: [TBD]
- Plain-Language Algorithm Steps: [TBD]
- Manual Unity Test Cases: [TBD]

Learning Retrospective (fill after completion):
- Date and Task / Phase: 2026-12-14 - Phase 3.5 (implemented and reviewed; not fully verified in Unity)
- What I Designed and Implemented: Two-pass `GameController.RoadCheck()` (pass 1 measures every house; passes 2a and 2b write connect and disconnect state), `PathFinder.BFSCheck` without the target `IsConnected == true` condition, and the 4-face `HouseDirection` bitmask refreshed per house. Implementation was delegated to `roadgame-implementer` under an approved plan.
- Core Programming / Unity Concept Mastered: (1) A predicate that reads state the same pass is about to change makes the result depend on measurement order. Removing the target-state condition from `BFSCheck` made the write of `IsConnected = false` safe, and let a fully disconnected map reconnect; the old condition had also caused a one-event lag when two fresh houses joined each other. (2) Splitting measurement from writing removed both the collection-modified-during-iteration exception and the hidden dependency on flags the write pass was about to change.
- Thinking Mistake or Bug Encountered and Prevention Rule: (3) A drag that skips a cell leaves a road that looks attached but is not 4-connected, and the missing mouse-release feedback makes this look like a logic bug. Prevention rule: when a connection seems not to register, count the houses and check 4-connectivity before blaming the connectivity code.
- Self-Rated Confidence (1 to 5): [TBD]
- Keywords to Review: two-pass measure then write, collection modified during foreach, BFS state predicate, 4-connectivity, drag gap, HouseDirection bitmask

### Phase 4: Vehicle Traffic

Learning Retrospective (fill after completion):
- Date and Task / Phase: 2026-12-15 - Phase 4 (Vehicle Traffic; confirmed by the user in Unity play mode; uncommitted)
- What I Designed and Implemented: `PathFinder.FindPath(House, House)` and `FindPath(Vector2Int, House)` as Road-only BFS that returns an empty list when the destination is unreachable; `Vehicle` moving with `MoveTowards` and `Slerp`, with a lane offset computed from `Cross(up, dir)`; `TrafficManager` spawning one vehicle per house connected through the new `GameController.HaveConnectHouse` event, picking random destinations, replanning on road removal, and waking idle vehicles on road change. Implementation was delegated to `roadgame-implementer` under an approved plan.
- Core Programming / Unity Concept Mastered: (1) Ownership of initial placement. `Instantiate` was called without a position, so `Vehicle.Init` must place the vehicle at the center of its first cell. Without that, the vehicle appears at the prefab origin and cuts across the map. (2) `CurrentCell` returns the cell being approached rather than the cell just left. Reroute then never makes the vehicle step back one cell. (3) A house wired with `isConnected: true` does not survive the first `RoadCheck` pass, because `RoadCheck` re-measures and clears the flag. Test scenarios must be calculated from the real flag-flip mechanism, not from the initial value. (4) Event ownership: unsubscribe from `ReachedDestination` before calling Destroy, so the event does not fire into a dead object.
- Thinking Mistake or Bug Encountered and Prevention Rule: (5) Assuming the initial state of a field survives the first system pass. Prevention rule: trace which pass writes a flag before writing a test expectation that depends on it.
- Self-Rated Confidence (1 to 5): 4
- Keywords to Review: Instantiate position ownership, CurrentCell semantics, reroute without step-back, Road-only BFS with House endpoints, Slerp and MoveTowards, lane offset with Cross, event unsubscribe before Destroy, flag re-measured per pass

### Demo: Test Case Runner

Learning Retrospective (fill after completion):
- Date and Task / Phase: 2026-12-15 - Demo test case feature (T1 to T12 scenarios driven by `Assets/2.Script/Demo/Resources/TestCases.json`; works in Unity play mode; expected timings in the JSON are not yet fully aligned with play mode)
- What I Designed and Implemented: `TestCaseDemo` bootstrapped with `[RuntimeInitializeOnLoadMethod]` inside `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, an OnGUI HUD with twelve scenario buttons and a clear button, a reset that runs in a fixed order (vehicles, then houses, then road tiles, then the grid, with a wait for Destroy to finish), a scene builder driven by the JSON, and a runner that executes actions by `Time.time`. Three public hooks were added: `GridManager.ClearAllCells()`, `HouseSpawner.ClearSpawnedHouses()`, and `TrafficManager.ClearVehicles()`.
- Core Programming / Unity Concept Mastered: (1) A test expectation must match what the real code produces, not what was assumed. The scenario values were corrected against observed behavior. (2) Resetting during play needs a strict order: destroy the bodies first, then the houses, then the grid, and wait until Destroy has completed before rebuilding. Otherwise the new scene reads stale references. (3) A test runner should turn off player input, here `RoadBuilder`, so the outcome is deterministic and the mouse cannot change the scene mid-test.
- Thinking Mistake or Bug Encountered and Prevention Rule: (4) Writing scenario numbers from theory instead of observation made the expected results drift from the game. Prevention rule: run the scenario once in Play mode, read the real numbers, then write them into the JSON and mark which values are measured.
- Self-Rated Confidence (1 to 5): 3
- Keywords to Review: RuntimeInitializeOnLoadMethod, conditional compilation for editor and development builds, reset order, wait for Destroy, deterministic test runner, Resources.Load TextAsset, OnGUI allocation, reflection for nullReferences

### Base under every house (1-cell included)

Learning Retrospective (fill after completion):
- Date and Task / Phase: 2026-12-18 - Base under every house (1-cell included); reviewer returned pass; compile 0 errors and 0 warnings; the user accepted closing at the play-mode checkpoint without detailed observations; uncommitted
- What I Designed and Implemented: `HouseSpawner` builds a base under every footprint cell of a spawned house, including a 1-cell footprint. `HasMultiCellFootprint` was removed. `BuildFootprintBases` clones `House.prefab` once per footprint cell and runs before `House.Init`, because `Init` zeroes the root scale through the spawn scale animation and the bases must be measured and parented while the root still stands at full size. Each clone is scaled so its width fills one cell (`TryResolveBaseFill` from the measured `TryMeasureWorldSpan`), then flattened so its total world height is `BaseWorldHeight = 0.1f`; the slab is centered at half that height and the house root is lifted to the top of the slab. `AttachBase` parents the clone under the house root, names it `Base_x_y`, and destroys the stray `House` component so nothing treats a base as a spawned house. Implementation was delegated to `roadgame-implementer` under an approved plan.
- Core Programming / Unity Concept Mastered: (1) Order of operations with a root that changes itself. A component that collapses its own transform (the spawn scale-in sets `localScale` to zero) invalidates any measurement or parenting that depends on the full-size hierarchy, so every base is built in the same frame before `Init` runs. (2) Measuring the rendered extents (`TryMeasureWorldSpan` over `Renderer.bounds`, inactive children included) instead of guessing from prefab scale keeps the fill and flatten correct for a rotated or nested child; flatten after fill so the slab keeps its one-cell width and only loses thickness; re-measure after each scale change so the lift matches the slab that actually exists. (3) A decoration clone must shed the gameplay component (`House`) so counts and queries over houses never pick it up.
- Thinking Mistake or Bug Encountered and Prevention Rule: (4) Deriving the height multiplier from a hand-assumed prefab dimension breaks when a child is rotated or nested; every multiplier is taken from the measured span instead. Prevention rule: when a visual must match a world size (one cell wide, a fixed slab height), measure the world bounds and multiply, never divide an assumed prefab value. Known debt: the fallback when no model or database exists leaves the cube placeholder that can sink into the base.
- Self-Rated Confidence (1 to 5): [TBD]
- Keywords to Review: base under every footprint cell, build before Init, root localScale zero, TryMeasureWorldSpan with Renderer bounds, fill before flatten, re-measure after scale, stray House component removal, base clone as decoration only
