using System.Collections.Generic;
using UnityEngine;

public class GridManager : MonoBehaviour
{
    [SerializeField] private int cellSize = 1;

    private Dictionary<Vector2Int, CellData> cells = new();

    public Vector2Int WorldToGrid(Vector3 worldPos)
    {
        return new Vector2Int(Mathf.RoundToInt(worldPos.x / cellSize), Mathf.RoundToInt(worldPos.z / cellSize));
    }

    public Vector3 GridToWorld(Vector2Int gridPos) //change x y z to world location
    {
        return new Vector3(gridPos.x * cellSize, 0f, gridPos.y * cellSize);
    }

    public bool IsCellEmpty(Vector2Int pos)
    {
        if (!cells.TryGetValue(pos, out CellData cell))
        {
            return true;
        }

        return cell.type == CellType.Empty;
    }

    public Vector2Int[] GetNeighbor4(Vector2Int pos)
    {
        return new Vector2Int[]
        {
            pos + Vector2Int.up,
            pos + Vector2Int.right,
            pos + Vector2Int.down,
            pos + Vector2Int.left
        };
    }


    //using when HouseSpawner or RoadBuilder put new house/road
    //set cell for house/road
    public void SetCell(Vector2Int pos, CellType type, House house = null, RoadTile roadTile = null)
    {
        if (type == CellType.Empty) cells.Remove(pos);
        else
        {
            cells[pos] = new CellData
            {
                GridPos = pos,
                type = type,
                roadTile = roadTile,
                house = house
            };
        }

    }

    //drops every grid entry without touching the objects themselves; the demo
    //reset clears houses and vehicles first, then wipes the grid they sat on
    public void ClearAllCells()
    {
        cells.Clear();
    }

    //collect first, remove second; the dictionary cannot be mutated while it is being enumerated
    public List<CellData> RemoveAllRoadCells()
    {
        List<CellData> result = new();
        foreach (var pair in cells)
        {
            if (pair.Value.type == CellType.Road) result.Add(pair.Value);
        }

        for (int i = 0; i < result.Count; i++)
        {
            cells.Remove(result[i].GridPos);
        }

        return result;
    }

    //using when Pathfinder check if the nearbor cell is Road or House
    //when RoadTile caculate Bitmark 4 direct, or when RoadBuilder take RoadTile
    //is taking that cell to remove
    public CellData GetCell(Vector2Int pos)
    {
        if (cells.TryGetValue(pos, out CellData cell)) return cell;
        else return null;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.gray;
        for (int x = -10; x <= 10; x++)
        {
            for (int y = -10; y <= 10; y++)
            {
                Vector3 center = GridToWorld(new Vector2Int(x, y));
                Gizmos.DrawWireCube(center, new Vector3(cellSize, 0.05f, cellSize));
            }
        }

        foreach (var pair in cells)
        {
            switch (pair.Value.type)
            {
                case CellType.House:
                    Gizmos.color = Color.green;
                    break;
                case CellType.Road:
                    Gizmos.color = Color.yellow;
                    break;
                default:
                    continue;
            }

            Vector3 center = GridToWorld(pair.Key);

            Gizmos.DrawCube(center, new Vector3(cellSize * 0.5f, 0.1f, cellSize * 0.5f));
        }


    }
}