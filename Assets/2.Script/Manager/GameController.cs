using System;
using System.Collections.Generic;
using UnityEngine;

public class GameController : MonoBehaviour
{
    [SerializeField] private HouseSpawner houseSpawner;
    [SerializeField] private RoadBuilder roadBuilder;
    [SerializeField] private PathFinder pathFinder;

    //public event Action<House> NewHouseSpawned;

    private void RoadCheck()
    {
        if (houseSpawner == null || pathFinder == null) return;

        List<House> connectedHouse = new();

        foreach (House h in houseSpawner.SpawnedHouses)
        {
            if (h == null || h.IsConnected)
            {
                continue;
            }

            if (pathFinder.BFSCheck(h) == true)
            {
                connectedHouse.Add(h);
            }
        }

        foreach (House h in connectedHouse)
        {
            h.IsConnected = true;
            Debug.Log($"{h} = {h.IsConnected}");

            if (!h.HasSpawnedSuccessor)
            {
                h.HasSpawnedSuccessor = true;
                houseSpawner.SpawnHouseNear(h.GridPos);
            }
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
}