using UnityEngine;

public enum CellType
{
    Empty,
    House,
    Road
}

public class CellData
{
    public CellType type;
    public House house;
    public RoadTile roadTile;
    public Vector2Int GridPos;
}