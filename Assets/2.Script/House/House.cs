using UnityEngine;

public class House : MonoBehaviour
{
    public Vector2Int GridPos { get; private set; }
    public bool IsConnected { get; set; }
    public bool HasSpawnedSuccessor { get; set; }

    public void Init(Vector2Int gridPos, bool isConnected, bool hasSpawnedSuccessor)
    {
        GridPos = gridPos;
        IsConnected = isConnected;
        HasSpawnedSuccessor = hasSpawnedSuccessor;
        gameObject.name = $"House_{gridPos.x}_{gridPos.y}";
    }
}