using UnityEngine;

public class RoadTile : MonoBehaviour
{
    public Vector2Int GridPos { get; private set; }

    public void Init(Vector2Int pos)
    {
        GridPos = pos;
        gameObject.name = $"Road_{pos.x}_{pos.y}";
    }
}