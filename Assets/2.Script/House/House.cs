using UnityEngine;
using System;
using System.Reflection;

public class House : MonoBehaviour
{
    public Vector2Int GridPos { get; private set; }
    public bool IsConnected { get; set; }
    public bool HasSpawnedSuccessor { get; set; }

    [Flags]
    public enum HouseDirection
    {
        Empty = 0,
        North = 1,
        East = 2,
        South = 4,
        West = 8
    }

    public HouseDirection HouseDirect { get; set; }

    public void Init(Vector2Int gridPos, bool isConnected,
    bool hasSpawnedSuccessor)
    {
        GridPos = gridPos;
        IsConnected = isConnected;
        HouseDirect = HouseDirection.Empty;
        HasSpawnedSuccessor = hasSpawnedSuccessor;
        gameObject.name = $"House_{gridPos.x}_{gridPos.y}";
    }
}