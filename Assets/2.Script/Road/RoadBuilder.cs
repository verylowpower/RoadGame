using UnityEngine;
using UnityEngine.InputSystem;
using System;

public class RoadBuilder : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;
    [SerializeField] private RoadTile roadPrefab;

    public event Action OnRoadChanged;
    public event Action<Vector2Int> OnRoadRemoved;

    public bool TryGetMouseToGrid(out Vector2Int gridPos)
    {
        if (Mouse.current == null || Camera.main == null)
        {
            gridPos = Vector2Int.zero;
            return false;
        }

        Plane groundPlane = new(Vector3.up, Vector3.zero);
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());

        if (groundPlane.Raycast(ray, out float enter))
        {
            Vector3 hitpot = ray.GetPoint(enter);
            gridPos = gridManager.WorldToGrid(hitpot);
            return true;
        }

        gridPos = Vector2Int.zero;
        return false;
    }

    private void Update()
    {
        if (Mouse.current == null) return;

        bool isLeft = Mouse.current.leftButton.isPressed;
        bool isRight = Mouse.current.rightButton.isPressed;

        if (!isLeft && !isRight) return;

        if (!TryGetMouseToGrid(out Vector2Int gridPos)) return;

        if (isLeft)
        {
            PlaceRoad(gridPos);
        }
        else
        {
            RemoveRoad(gridPos);
        }

    }

    public void PlaceRoad(Vector2Int pos)
    {
        if (!gridManager.IsCellEmpty(pos)) return;
        RoadTile newRoad = Instantiate(roadPrefab, gridManager.GridToWorld(pos), Quaternion.identity);

        newRoad.Init(pos);

        gridManager.SetCell(pos, CellType.Road, roadTile: newRoad);
        OnRoadChanged?.Invoke();
    }

    public void RemoveRoad(Vector2Int pos)
    {
        CellData curCell = gridManager.GetCell(pos);
        if (curCell == null || curCell.type != CellType.Road)
        {
            return;
        }
        else
        {
            if (curCell.roadTile != null)
            {
                Destroy(curCell.roadTile.gameObject);
            }

            gridManager.SetCell(pos, CellType.Empty, roadTile: null);
            OnRoadRemoved?.Invoke(pos);
            OnRoadChanged?.Invoke();
        }
    }
}