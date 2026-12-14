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
- `.opencode/agents/roadgame-lead.md`: primary orchestrator, five gates, delegates only to the project roster. May edit `note.md` only; shell limited to `git status`, `git diff`, `git log`.
- `.opencode/agents/roadgame-planner.md`: read-only planner, cannot edit, cannot run shell except `git status` and `git diff`.
- `.opencode/agents/roadgame-implementer.md`: may edit only `Assets/2.Script/`, explicitly denied `.meta` under that folder and everything else; shell limited to `git status` and `git diff`.
- `.opencode/agents/roadgame-reviewer.md`: read-only review against the structured checklist.
- `.opencode/agents/roadgame-researcher.md`: read-only research on Unity, URP, Input System, package, and C# facts, restricted to official sources; no edit and no shell.
- `.opencode/agents/roadgame-debugger.md`: states the root cause from console evidence, then applies one minimal fix inside `Assets/2.Script/`; never runs a .NET build against the Unity projects.
- `.opencode/agents/roadgame-docs-sync.md`: may edit `*.md` only, denied `Assets/` and `note.md`.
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

Uncommitted and untracked items a fresh instance must not blindly stage:
- Modified and intended: `Assets/1.Scenes/Propotype.unity`, `Assets/2.Script/House/House.cs`, `Assets/2.Script/Manager/GameController.cs`, `Assets/2.Script/Traffic/PathFinder.cs`, `Agents.md`, `GDD.md`, `README.md`, `plan.md`, `handover.md`, `.agents/skills/code-thinking-coach/SKILL.md`, `.agents/skills/code-thinking-coach/references/review-checklist.md`.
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

Commit Phase 3.5 and move on:
1. Commit the feature with Conventional Commits, staging only English docs (`*.md`) and the feature files: `Assets/2.Script/Manager/GameController.cs`, `Assets/2.Script/Traffic/PathFinder.cs`, `Assets/2.Script/House/House.cs`, and `Assets/1.Scenes/Propotype.unity`, each with its `.meta` as Unity generated it. Do not stage `Packages/`, `ProjectSettings/Packages/`, `Assets/Editor.meta`, `.opencode/`, `*.vi.md`, or `note.md` in this commit.
2. Commit the workflow infrastructure (`.opencode/` and `AGENT_WORKFLOW.md`) in its own commit, after confirming the `Assets/Editor.meta` orphan.
3. Carry open items 1 to 4 of Section 2 into the Phase 4 plan. Item 1 (`PathFinder` gridManager wiring) and item 3 (failed-spawn caveat) affect Phase 4 routing directly.
4. Start Phase 4 (Vehicle Traffic) at Gate 1 with the user's own design thinking in Steps 1 and 2. Launch `roadgame-planner` only after that, and never launch the implementer before the user approves the plan.
