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
- Phase 4 (Vehicle Traffic): Not started.
- Phase 5 (Polish - Bitmask auto-tiling, top-down camera, effects, optimization): Not started.
