using UnityEngine;
using System.Collections.Generic;

//this file will use BFS to search path from house to house and search 
//cell to get/set

public class PathFinder : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;


    //manage cell to review which one valid and save which one had reviewed
    //use to avoid infinity loop 
    public bool BFSCheck(House startHouse)
    {
        if (startHouse == null || gridManager == null)
            return false;

        List<Vector2Int> seeds = ResolveSeeds(startHouse);

        Queue<Vector2Int> cellToSearch = new();
        HashSet<Vector2Int> cellVisited = new();

        //every cell of the start footprint is a seed: a road can touch any of its
        //faces, so starting from the anchor alone would miss those routes
        foreach (Vector2Int seed in seeds)
        {
            if (!cellVisited.Add(seed)) continue;
            cellToSearch.Enqueue(seed);
        }

        while (cellToSearch.Count > 0)
        {
            Vector2Int curPos = cellToSearch.Dequeue();

            foreach (var neighbor in gridManager.GetNeighbor4(curPos))
            {
                if (cellVisited.Contains(neighbor)) continue;

                CellData nearCell = gridManager.GetCell(neighbor);
                if (nearCell == null) continue;

                if (nearCell.type == CellType.Road)
                {
                    cellVisited.Add(neighbor);
                    cellToSearch.Enqueue(neighbor);
                }
                else if (nearCell.type == CellType.House)
                {
                    if (nearCell.house != null &&
                    nearCell.house != startHouse)
                        return true;
                }
            }
        }
        return false;

    }

    //same BFS, but rebuilds the route instead of only proving one exists;
    //empty list (never null) when the target house cannot be reached
    public List<Vector2Int> FindPath(House start, House target)
    {
        if (start == null || target == null || start == target || gridManager == null)
            return new List<Vector2Int>();

        return FindPath(ResolveSeeds(start), target);
    }

    //from an arbitrary start cell, so a vehicle can reroute from wherever it stands;
    //the seed is always allowed even when it is a house cell or a cell the edit just
    //removed, because it is only an origin, never walked into as a neighbour, and
    //every house except target is a wall that a route never cuts through
    public List<Vector2Int> FindPath(Vector2Int startCell, House target)
    {
        List<Vector2Int> seeds = new() { startCell };

        //a body standing inside a footprint may sit on any of its cells, so the whole
        //rectangle is seeded and the route can leave by whichever face is open
        if (target != null && target.ContainsCell(startCell))
            return new List<Vector2Int>();

        CellData startData = gridManager != null ? gridManager.GetCell(startCell) : null;
        if (startData != null && startData.type == CellType.House && startData.house != null)
        {
            seeds = new List<Vector2Int>(startData.house.Footprint);
        }

        return FindPath(seeds, target);
    }

    //several seeds at once, used by a footprint house; the route ends at the first
    //target cell reached and is walked back to whichever seed it came from
    public List<Vector2Int> FindPath(IReadOnlyList<Vector2Int> seeds, House target)
    {
        List<Vector2Int> path = new();

        if (target == null || gridManager == null) return path;
        if (seeds == null || seeds.Count == 0) return path;

        Queue<Vector2Int> cellToSearch = new();
        HashSet<Vector2Int> cellVisited = new();
        HashSet<Vector2Int> seedCells = new();
        Dictionary<Vector2Int, Vector2Int> cameFrom = new();

        foreach (Vector2Int seed in seeds)
        {
            //already standing inside the target: an empty list is the pathfinder's
            //"no route", so the caller keeps whatever it has instead of a zero-length route
            if (target.ContainsCell(seed)) return path;

            seedCells.Add(seed);
            if (!cellVisited.Add(seed)) continue;
            cellToSearch.Enqueue(seed);
        }

        while (cellToSearch.Count > 0)
        {
            Vector2Int curPos = cellToSearch.Dequeue();

            foreach (var neighbor in gridManager.GetNeighbor4(curPos))
            {
                if (cellVisited.Contains(neighbor)) continue;

                CellData nearCell = gridManager.GetCell(neighbor);
                if (nearCell == null) continue;

                if (nearCell.type == CellType.Road)
                {
                    cellVisited.Add(neighbor);
                    cameFrom[neighbor] = curPos;
                    cellToSearch.Enqueue(neighbor);
                }
                else if (nearCell.type == CellType.House)
                {
                    if (nearCell.house != target) continue;

                    cameFrom[neighbor] = curPos;

                    //walk the chain back to the seed the route left from, then flip it
                    //so index 0 is the departing cell and the target house cell is last
                    path.Add(neighbor);

                    Vector2Int step = curPos;
                    while (!seedCells.Contains(step))
                    {
                        path.Add(step);
                        step = cameFrom[step];
                    }
                    path.Add(step);

                    path.Reverse();
                    return path;
                }
            }
        }

        return path;
    }

    //a house seeds from every cell it owns; a null house seeds nothing
    private List<Vector2Int> ResolveSeeds(House house)
    {
        if (house == null || house.Footprint == null || house.Footprint.Length == 0)
            return new List<Vector2Int>();

        return new List<Vector2Int>(house.Footprint);
    }
}
