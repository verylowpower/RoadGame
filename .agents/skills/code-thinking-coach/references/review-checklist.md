# RoadGame Structured Code Review Checklist

Use this checklist during Step 4 (Self-Test and Structured Review), when the developer approves a plan, and when `roadgame-reviewer` reviews an agent diff. Never rewrite the file being reviewed and never dump a full replacement method; frame gaps as observations, concrete breaking scenarios, risks, and directional pointers so the developer can adjudicate.

## 0. Agent Workflow Checks

- Plan traceability: Does every changed file appear in the approved plan, and does every plan step have a corresponding change?
- Boundary respect: Did the run stay inside `Assets/2.Script/`, avoid `.meta`, scenes, prefabs, assets, docs, and `note.md`, and avoid adding packages or new folders?
- Public surface: Are public members, event names, and serialized fields that prefabs or other scripts reference unchanged, or explicitly approved in the plan?
- Debug residue: Are temporary `Debug.Log` calls, commented-out experiments, and unused usings removed?
- Verification honesty: Which plan scenarios are still untested in Unity, and does the report say so instead of implying they passed?

## 1. Logic and Edge Cases

- Null and missing entry guards: Are `GridManager.GetCell` lookups checked for null or unexpected `CellType` before reading `house` or `roadTile`?
- Collection mutation safety: Does any loop add or remove elements from a `List` or `Dictionary` while iterating over it?
- Per-call state cleanliness: Are temporary BFS/search containers (`Queue<Vector2Int>`, `HashSet<Vector2Int>`) declared locally inside the method rather than as class fields that can retain stale data between calls?
- Loop termination: Is there a guaranteed visited check or attempt limit so traversal or spawning cannot loop infinitely?
- Dynamic road removal: What happens if a player deletes a road tile while a connection check, path query, or vehicle trip is active?
- Duplicate prevention: Does dragging fast across the same grid cell or re-connecting an existing house trigger duplicate spawns or duplicate events?

## 2. RoadGame Technical Constraints

- Pure grid data separation: Do `GridManager` and `PathFinder` operate strictly on `Vector2Int` and `CellData` without depending on 3D transforms or scene hierarchy?
- Reference semantics: Is `CellData` preserved as a `class` rather than a `struct`?
- Signature compatibility: Does `GridManager.SetCell` keep `(pos, type, House house = null, RoadTile roadTile = null)`?
- Bitmask direction order: Does `GridManager.GetNeighbor4` preserve the fixed order up, right, down, left (North, East, South, West)?
- Anti-exploit and anti-soft-lock:
  - Is `House.HasSpawnedSuccessor` preserved so reconnecting a house never spawns duplicate successors?
  - Is `minDistanceBetweenHouses >= 2` respected?
  - Does pathfinding traverse `CellType.Road` cells only, treating `CellType.House` strictly as start and end nodes?
- Input System: Does input reading use `UnityEngine.InputSystem` (`Mouse.current` or `InputSystem_Actions`) instead of legacy `Input.GetMouseButton`?

## 3. Readability and Coupling

- Single responsibility: Does each method do one clear job at a single level of abstraction?
- Event decoupling: Do cross-system notifications (`RoadBuilder` to `GameController` or `TrafficManager`) flow cleanly through events with proper subscribe/unsubscribe in `OnEnable`/`OnDisable`?
- Explicit naming: Do method and variable names express intent in the domain (`GridPos`, `IsConnected`, `HasSpawnedSuccessor`) rather than vague abbreviations?

## 4. Performance Basics

- Per-frame allocations: Are `Update()` paths free of avoidable heap allocations (`new List`, `new Queue`, `FindObjectOfType`) unless guarded by an actual input or grid change?
- Event frequency: Are expensive graph checks triggered only when a grid cell actually changes state rather than every frame while holding the mouse button?
- Debug hygiene: Are temporary `Debug.Log` statements removed or kept meaningful once verification passes?

## 5. Phase-Specific Thinking Prompts

- Phase 3.5 (4-Way Connections and Branching/Intersecting Roads):
  - How does a single `House` track up to 4 connected neighbor houses (or directional connections) without breaking BFS or creating duplicate links?
  - When a road branches off an existing road or crosses another road to form a T-junction or 4-way intersection, what changes in `RoadBuilder` and `PathFinder`, and what stays identical because of 4-neighbor grid adjacency?
  - If a player deletes one tile at a T-junction, how do you verify which houses remain connected to the network?
- Phase 4 (Vehicles and TrafficManager):
  - How does `PathFinder.FindPath(startHouse, targetHouse)` reconstruct the shortest path using a parent map (`Dictionary<Vector2Int, Vector2Int>`) while still blocking traversal through intermediate `House` cells?
  - How do you verify lane offset direction (`Vector3.Cross(Vector3.up, dir)`) on corners and 180-degree turnarounds?
  - When `RoadBuilder.OnRoadRemoved(pos)` fires, how does `TrafficManager` decide whether an active vehicle must reroute from its current grid cell or despawn cleanly?
- Phase 5 (QoL and Polish):
  - For Undo, what minimal command/action history (place road vs remove road) must be recorded so undoing does not re-trigger `HasSpawnedSuccessor` exploits?
  - For 4-bit Bitmask auto-tiling in `RoadTile`, how do neighbor updates propagate cleanly when a tile is placed or removed?
- Phase 6 (House Types, Needs, and Overhead Dialogs):
  - How can house categories and need matching build on top of the existing `House` and `Vector2Int` graph without coupling UI dialogs to pathfinding logic?
