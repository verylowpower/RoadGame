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
    //public event Action<House> NewHouseSpawned;

    private void RoadCheck()
    {
        // GetHouse4Face early-returns without gridManager, so HouseDirect would stay
        // stale and a connected house could measure disconnected and be flipped wrongly.
        if (houseSpawner == null || pathFinder == null || gridManager == null) return;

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

            if (!h.HasSpawnedSuccessor)
            {
                h.HasSpawnedSuccessor = true;
                houseSpawner.SpawnHouseNear(h.GridPos);
            }
        }

        foreach (House h in housesToDisconnect)
        {
            h.IsConnected = false;
            HaveDisconnectHouse?.Invoke(h.GridPos);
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

    public void GetHouse4Face(House house)
    {
        if (house == null || gridManager == null) return;

        House.HouseDirection houseDirec = House.HouseDirection.Empty;

        Vector2Int[] currentHouse = gridManager.GetNeighbor4(house.GridPos);

        for (int x = 0; x < currentHouse.Length; x++)
        {
            CellData cell = gridManager.GetCell(currentHouse[x]);

            if (cell != null && cell.type == CellType.Road)
            {
                int bit = 1 << x;
                houseDirec |= (House.HouseDirection)bit;
            }
        }
        house.HouseDirect = houseDirec;
    }
}
