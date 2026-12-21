using System;
using System.Collections.Generic;
using UnityEngine;

public class GameController : MonoBehaviour
{
    [SerializeField] private HouseSpawner houseSpawner;
    [SerializeField] private RoadBuilder roadBuilder;
    [SerializeField] private PathFinder pathFinder;
    [SerializeField] private GridManager gridManager;

    public event Action<Vector2Int> HaveDisconnectHouse;
    public event Action<House> HaveConnectHouse;
    //public event Action<House> NewHouseSpawned;

    private void RoadCheck()
    {
        // GetHouse4Face early-returns without gridManager, so HouseDirect would stay
        // stale and a connected house could measure disconnected and be flipped wrongly.
        // roadBuilder is dereferenced in the connect pass below and the demo harness
        // can null it after OnEnable already subscribed, which would leave a half-connected house.
        if (houseSpawner == null || pathFinder == null || gridManager == null || roadBuilder == null) return;

        // Two lists because the write pass may spawn houses into SpawnedHouses
        // while the measurement pass is walking it.
        List<House> housesToConnect = new();
        List<House> housesToDisconnect = new();

        foreach (House h in houseSpawner.SpawnedHouses)
        {
            if (h == null) continue;

            GetHouse4Face(h);

            bool isConnected =
                h.HouseDirect != House.HouseDirection.Empty && pathFinder.BFSCheck(h);

            if (isConnected == h.IsConnected) continue;

            if (isConnected)
            {
                housesToConnect.Add(h);
            }
            else
            {
                housesToDisconnect.Add(h);
            }
        }

        foreach (House h in housesToConnect)
        {
            h.IsConnected = true;
            roadBuilder.MarkConnectionInHold();
            h.ApplyConnectionVisual(true);

            if (!h.HasSpawnedSuccessor)
            {
                //the flag is spent whether or not the search found room: a full board
                //would otherwise retry the whole expansion sweep on every road edit
                h.HasSpawnedSuccessor = true;
                houseSpawner.SpawnHouseNear(h);
            }

            //after the spawn so listeners walking SpawnedHouses already see the successor
            HaveConnectHouse?.Invoke(h);
        }

        foreach (House h in housesToDisconnect)
        {
            h.IsConnected = false;
            h.ApplyConnectionVisual(false);
            HaveDisconnectHouse?.Invoke(h.AnchorCell);
        }
    }

    void OnEnable()
    {
        if (roadBuilder != null)
            roadBuilder.OnRoadChanged += RoadCheck;
    }

    void OnDisable()
    {
        if (roadBuilder != null)
            roadBuilder.OnRoadChanged -= RoadCheck;
    }

    //a house spans many cells, so every border cell is measured: a road touching any
    //face of the rectangle still yields the bit for the side it touches. Bit order
    //stays 0 North, 1 East, 2 South, 3 West, matching GetNeighbor4 and the Bitmask
    public void GetHouse4Face(House house)
    {
        if (house == null || gridManager == null) return;

        House.HouseDirection houseDirec = House.HouseDirection.Empty;

        Vector2Int[] border = house.BorderCells;

        for (int c = 0; c < border.Length; c++)
        {
            Vector2Int[] neighbors = gridManager.GetNeighbor4(border[c]);

            for (int x = 0; x < neighbors.Length; x++)
            {
                //a neighbour inside the footprint is the house itself, not a road
                //running along its own wall
                if (house.ContainsCell(neighbors[x])) continue;

                CellData cell = gridManager.GetCell(neighbors[x]);

                if (cell != null && cell.type == CellType.Road)
                {
                    int bit = 1 << x;
                    houseDirec |= (House.HouseDirection)bit;
                }
            }
        }

        house.HouseDirect = houseDirec;
    }
}
