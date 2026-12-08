# AI Agent Guidelines - RoadGame

## 1. Mandatory AI Working Rules

- User writes all code independently: AI acts as planner, concept explainer, bug reviewer, and helper on request. Never modify or write gameplay code directly unless explicitly asked by the user.
- Do not suggest ready-made code: Never write sample code snippets or solution code for gameplay tasks. Only provide direction, problem analysis, and algorithmic thinking so the user can write the code themselves.
- Documentation and response formatting: Avoid special decorative characters (do not use markdown tables, mermaid diagrams, emojis, or decorative symbols).
- Bilingual documentation sync: Maintain both English (`*.md`) and Vietnamese (`*.vi.md`) versions for project documents (`README`, `plan`, `handover`, `Agents`, `GDD`, `GIT_WORKFLOW`, `LEARNING_LOG`). Whenever editing documentation, always update both the English and Vietnamese files.
- Git commit rule for documentation: When committing to Git, commit only the English `*.md` files. Keep all Vietnamese `*.vi.md` files local and ignored in `.gitignore`. Keep `note.md` completely local as an untracked file (never commit it and never add it to `.gitignore`).
- Coding-thinking pipeline: Follow the workspace skill `code-thinking-coach` (`.agents/skills/code-thinking-coach/SKILL.md`)—ask for the user's own idea or design first, apply the 3-tier Hint Ladder without writing gameplay code answers, and update `LEARNING_LOG.md` and `LEARNING_LOG.vi.md` when completing a feature.
- Coaching Q&A logging in note.md: Record all coding-thinking questions and the user's answers (across problem decomposition, design, hints, and review) into the local untracked file `note.md` whenever questions are asked or answered.

## 2. Project Technical Constraints (from plan.md and handover.md)

- Unity 3D URP (`6000.6.8f1`) with New Input System (`UnityEngine.InputSystem`, `Mouse.current`); do not use legacy `Input.GetMouseButton`.
- Infinite grid using `Dictionary<Vector2Int, CellData>` with `CellData` as a `class` (not `struct`), keeping grid and pathfinding logic on pure `Vector2Int` data separated from 3D presentation.
- Keep `GridManager.SetCell` parameter order as `(pos, type, House house = null, RoadTile roadTile = null)` to preserve compatibility with existing callers.
- Keep `GridManager.GetNeighbor4` returning the 4 fixed directions in order up, right, down, left (North, East, South, West) to match 4-bit Bitmask ordering.
- Anti-exploit and anti-soft-lock safeguards: preserve `House.HasSpawnedSuccessor`, keep `minDistanceBetweenHouses >= 2`, and restrict pathfinding to `Road` cells only (`House` cells are start and end points only).

## 3. Session Handover Prompt Template

"Summarize this session as a handover note for a fresh AI instance with zero prior context. Include:
- Goal: What we are building or solving.
- Current status: What is done and where files/artifacts live.
- Key decisions & why: Choices made so they aren't accidentally undone.
- Ruled out: Approaches we tried or rejected and why.
- Immediate next step: The exact action to take next.
(Write in Vietnamese, and keep both handover.vi.md and English handover.md updated.)"
