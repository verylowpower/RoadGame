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
- Date and Task / Phase: [TBD]
- What I Designed and Implemented: [TBD]
- Core Programming / Unity Concept Mastered: [TBD]
- Thinking Mistake or Bug Encountered and Prevention Rule: [TBD]
- Self-Rated Confidence (1 to 5): [TBD]
- Keywords to Review: [TBD]
