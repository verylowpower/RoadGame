# AI Agent Guidelines - RoadGame

## 1. Mandatory AI Working Rules

- Authority: The user owns game design, feature scope, algorithm choice, final code review, Unity Editor work, play testing, and every Git commit. Agents implement inside an approved plan and never decide what the game should do. Any ambiguity stops the run and returns a question.
- Plan-first gate: Gameplay code may be written only after the user explicitly approves a plan that states the goal, the files and methods to change, the ordered steps, the edge cases, and the Unity test scenarios. No approved plan means no code.
- Scope lock: One task equals one plan equals one agent run. No refactors, renames, new dependencies, new systems, or file changes outside the plan. Scene, prefab, material, and `.asset` edits stay with the user in the Unity Editor.
- Agent delegation: Use the project subagents in `.opencode/agents/` for planning, implementation, review, research, debugging, and documentation sync. `roadgame-lead` is the project default agent and owns the gate sequence. The roster and the gate procedure live in `AGENT_WORKFLOW.md` / `AGENT_WORKFLOW.vi.md`. Every code change is reviewed against `.agents/skills/code-thinking-coach/references/review-checklist.md` before the task counts as done.
- Documentation and response formatting: Avoid special decorative characters (do not use markdown tables, mermaid diagrams, emojis, or decorative symbols).
- Bilingual documentation sync: Maintain both English (`*.md`) and Vietnamese (`*.vi.md`) versions for project documents (`README`, `plan`, `handover`, `Agents`, `GDD`, `GIT_WORKFLOW`, `LEARNING_LOG`, `AGENT_WORKFLOW`). Whenever editing documentation, always update both the English and Vietnamese files.
- Git commit rule for documentation: When committing to Git, commit only the English `*.md` files. Keep all Vietnamese `*.vi.md` files local and ignored in `.gitignore`. Keep `note.md` completely local as an untracked file (never commit it and never add it to `.gitignore`).
- Coding-thinking pipeline: Follow the workspace skill `code-thinking-coach` (`.agents/skills/code-thinking-coach/SKILL.md`). Steps 1 and 2 stay a coaching dialogue where the user produces the design thinking; Step 3 delegates that approved design to `roadgame-implementer`; Step 4 is structured review; Step 5 updates `LEARNING_LOG.md` and `LEARNING_LOG.vi.md` when a feature completes.
- Coaching and run logging in `note.md`: Record all coaching questions and the user's answers (problem decomposition, design, hints, review) plus every agent run (agent used, approved plan summary, files changed, review verdict) in the local untracked file `note.md`.
- Game design guidance skill: Before any discussion about game design, GDD content, core loop, mechanic elegance, balance, retention, narrative or player agency, playtesting, or production process, load the `experience-engine` skill by name (installed as a user-level skill on this machine at `C:\Users\doudq\.agents\skills\experience-engine`; it is not part of this repository). Follow its progressive disclosure routing table, load only the reference playbooks the active task needs, keep its output standards (anchor every verdict in emotion, expose explicit tradeoffs, separate what players felt from why they claim they felt it, and close with a cheap falsifiable greybox test).
- Context and cost discipline: Read `handover.md` plus only the files the task touches; never scan the whole repository by habit. Give the implementer the approved plan verbatim instead of asking it to re-plan. Run one implementer at a time per folder. Keep replies and diffs small enough to review in one pass.

## 2. Project Technical Constraints (from plan.md and handover.md)

- Unity 3D URP (`6000.6.8f1`) with New Input System (`UnityEngine.InputSystem`, `Mouse.current`); do not use legacy `Input.GetMouseButton`.
- Infinite grid using `Dictionary<Vector2Int, CellData>` with `CellData` as a `class` (not `struct`), keeping grid and pathfinding logic on pure `Vector2Int` data separated from 3D presentation.
- Keep `GridManager.SetCell` parameter order as `(pos, type, House house = null, RoadTile roadTile = null)` to preserve compatibility with existing callers.
- Keep `GridManager.GetNeighbor4` returning the 4 fixed directions in order up, right, down, left (North, East, South, West) to match 4-bit Bitmask ordering.
- Anti-exploit and anti-soft-lock safeguards: preserve `House.HasSpawnedSuccessor`, keep `minDistanceBetweenHouses >= 2`, and restrict pathfinding to `Road` cells only (`House` cells are start and end points only).
- Public surface stability: Do not rename or reorder public members, events, or serialized fields that other scripts and prefabs reference unless the approved plan includes that change.
- Unity asset ownership: Only Unity Editor creates, updates, or removes `.meta` files. Agents never hand-edit `.meta` files, scene YAML, or prefab YAML. After new scripts appear, the user focuses the Editor so the `.meta` files are generated, then stages each asset with its `.meta`.

## 3. Agent Roster and Boundaries

- `roadgame-lead` (primary, default): Runs the session, enforces the five gates, delegates to the other project agents, and records the run in `note.md`. Can edit only `note.md`; cannot write code, run Unity, or launch agents outside the roster.
- `roadgame-planner` (read-only): Turns an approved task into a file-level plan with data flow, constraint check, risks, and Unity test scenarios. Cannot edit files.
- `roadgame-implementer` (write, narrow): Writes C# only under `Assets/2.Script/` and only inside the approved plan. Cannot touch `.meta`, scenes, prefabs, assets, docs, or `note.md`.
- `roadgame-reviewer` (read-only): Applies the structured checklist to the diff, reports severity-ordered findings with file and line, and never fixes them.
- `roadgame-researcher` (read-only): Answers version-sensitive Unity, URP, Input System, package, and C# questions from current official sources with URLs. Cannot edit files or run shell commands.
- `roadgame-debugger` (write, narrow): States the root cause from console evidence, then applies one minimal fix inside `Assets/2.Script/`. Cannot run a .NET build against the Unity-generated projects.
- `roadgame-docs-sync` (write, docs only): Keeps English and Vietnamese document pairs equivalent. Cannot touch `Assets/` or `note.md`.
- `roadgame-lookup` (read-only): Answers cheap lookup questions in one pass: a path, a symbol, a call site, a prefab or inspector reference. Cannot edit files or run shell commands.

Agent permissions are enforced by frontmatter in `.opencode/agents/*.md`. Use them; do not rely on prompt wording alone. `.opencode/opencode.json` sets `roadgame-lead` as the project default agent, so the broad user-level `executor` and `planner` agents are no longer the entry point. Do not launch `executor`, `planner`, or `general` from inside the RoadGame roster. The full gate procedure, prompt recipes, and optimization rules are in `AGENT_WORKFLOW.md` / `AGENT_WORKFLOW.vi.md`.

## 4. Definition of Done

1. Code compiles in Unity with zero console errors and no new warnings.
2. The user ran the plan's Unity test scenarios and reported the observed results.
3. `roadgame-reviewer` returned pass or pass with fixes, and every Blocker is resolved.
4. Public signatures and prefab-wired fields are unchanged, or the change was approved in the plan.
5. Any new script has its Unity-generated `.meta` ready to stage with the asset.
6. Documentation pairs are synced when behavior, architecture, or workflow changed, and `LEARNING_LOG` has an entry for a completed feature.
7. Any version-sensitive Unity, URP, Input System, or package API used by the change was confirmed through `roadgame-researcher` or the Unity console, not from memory.

## 5. Session Handover Prompt Template

"Summarize this session as a handover note for a fresh AI instance with zero prior context. Include:
- Goal: What we are building or solving.
- Current status: What is done and where files/artifacts live, including which gate of the agent workflow is active.
- Key decisions & why: Choices made so they aren't accidentally undone.
- Ruled out: Approaches we tried or rejected and why.
- Immediate next step: The exact action to take next, naming the subagent to launch and the plan it should receive.
(Write in Vietnamese, and keep both handover.vi.md and English handover.md updated.)"
