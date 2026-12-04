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

        Queue<Vector2Int> cellToSearch = new();
        HashSet<Vector2Int> cellVisited = new();

        cellToSearch.Enqueue(startHouse.GridPos);
        cellVisited.Add(startHouse.GridPos);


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
                    nearCell.house != startHouse &&
                    nearCell.house.IsConnected)
                        return true;
                }


            }
        }
        return false;

    }
}







