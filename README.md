# RoadGame

A grid-based top-down 3D road-building game developed with Unity 3D (URP).

## About the Game

1. The game starts with one house at `(0, 0)` and automatically spawns a second house randomly within a configured radius.
2. The player drags the mouse on the grid to build or remove road tiles connecting the houses.
3. When a road connects a new house to the network, that house is marked as connected, vehicles begin traveling between connected houses, and another new house spawns within a valid range.
4. The gameplay loop repeats continuously as the road network expands.

## Development Progress

- Phase 1 (Grid Foundation): Completed.
- Phase 2 (House Spawning and Range Rules): Completed.
- Phase 3 (Road Building and Connectivity Detection): Completed (mouse drag road placement and removal in `RoadBuilder`, BFS connectivity check in `PathFinder`, and `GameController` event wiring to mark houses connected and spawn successor houses).
- Phase 3.5 (Free 4-Way Connections and Branching Roads): Implemented and reviewed, not fully verified in Unity. Per-house 4-face `HouseDirection` bitmask in `House`, two-pass `GameController.RoadCheck()` that measures before it writes, `HaveDisconnectHouse` event, and a road-only BFS connection rule in `PathFinder`. Junction, multi-house, and dead-end cases remain unverified.
- Phase 4 (Vehicle Traffic): Not started.
- Phase 5 (Polish - Bitmask auto-tiling, top-down camera, effects, optimization): Not started.

## Development Workflow

- Binding rules live in `Agents.md`.
- Gameplay code is delegated to project subagents in `.opencode/agents/` after the user approves a plan; see `AGENT_WORKFLOW.md` for the gates, prompt recipes, and guardrails.
