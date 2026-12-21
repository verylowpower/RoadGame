using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System;
using System.Collections.Generic;

public class RoadBuilder : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;
    [SerializeField] private RoadTile roadPrefab;
    [SerializeField] private TrafficManager trafficManager;
    [SerializeField] private Color unconnectedFlashColor = new(0.85f, 0.15f, 0.15f, 1f);
    [SerializeField] private float unconnectedFlashSeconds = 0.25f;

    public event Action OnRoadChanged;
    public event Action<Vector2Int> OnRoadRemoved;

    private const string RoadParentName = "Roads";

    private readonly List<RoadTile> holdTiles = new();
    private bool holdOpen;
    private bool holdConnected;
    private bool eraseHeld;
    private GameObject roadParent;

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
        if (Mouse.current == null)
        {
            //a lost device never reports its release, so the hold is dropped here
            //instead of staying open on a stale buffer until the device returns
            holdTiles.Clear();
            holdOpen = false;
            holdConnected = false;
            eraseHeld = false;
            return;
        }

        bool isLeft = Mouse.current.leftButton.isPressed;

        //a keyboard can be absent while the mouse is present, so a missing device
        //reads as "Shift not held" instead of dropping the frame
        bool isShift = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;

        bool isPainting = isLeft && !isShift;
        bool isErasing = isLeft && isShift;

        //latched for the rest of the press: releasing Shift mid-drag must not turn
        //an erase gesture into a paint stroke under the cursor
        if (isErasing) eraseHeld = true;

        //the hold is closed here rather than inside the paint branch below, because a
        //release with the cursor off the ground plane early-returns below and a Shift
        //press mid-drag leaves the paint branch without ever calling EndHold
        if (holdOpen && !isPainting)
        {
            EndHold();
        }
        else if (!holdOpen && isPainting && !eraseHeld)
        {
            BeginHold();
        }

        //the latch lives and dies with the left press, so it clears before any
        //early return below
        if (!isLeft) eraseHeld = false;

        if (!isPainting && !isErasing) return;

        if (!TryGetMouseToGrid(out Vector2Int gridPos)) return;

        if (isErasing)
        {
            RemoveRoad(gridPos);
        }
        else if (isPainting && !eraseHeld)
        {
            PlaceRoad(gridPos);
        }

    }

    private void BeginHold()
    {
        holdTiles.Clear();
        holdConnected = false;
        holdOpen = true;
    }

    private void EndHold()
    {
        holdOpen = false;

        if (!holdConnected && holdTiles.Count > 0)
        {
            foreach (RoadTile tile in holdTiles)
            {
                //a clear, a HUD clear or a demo reset can destroy the tile before release
                if (tile == null) continue;

                tile.Flash(unconnectedFlashColor, unconnectedFlashSeconds);
            }
        }

        holdTiles.Clear();
        holdConnected = false;
    }

    //raised by GameController when any house connects, so this hold counts as productive
    public void MarkConnectionInHold()
    {
        holdConnected = true;
    }

    public void PlaceRoad(Vector2Int pos)
    {
        if (!gridManager.IsCellEmpty(pos)) return;
        RoadTile newRoad = Instantiate(roadPrefab, gridManager.GridToWorld(pos), Quaternion.identity);
        newRoad.transform.SetParent(GetRoadParent(), true);

        newRoad.Init(pos);

        gridManager.SetCell(pos, CellType.Road, roadTile: newRoad);

        //only a mouse press session owns the buffer; demo calls place roads without one
        if (holdOpen)
        {
            holdTiles.Add(newRoad);
        }

        OnRoadChanged?.Invoke();
    }

    //the manager is looked up when the Inspector field is left empty, because the
    //builder is the older component and a scene may predate it
    private TrafficManager ResolveTrafficManager()
    {
        if (trafficManager == null) trafficManager = FindAnyObjectByType<TrafficManager>();
        return trafficManager;
    }

    //root-only by construction: a tile nested under something else must not be adopted
    //as the container, and the array is only built on a cache miss
    private static GameObject FindRootByName(string rootName)
    {
        GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();

        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == rootName) return roots[i];
        }

        return null;
    }

    //a scene reused across a demo reset may already carry the container, so it is
    //looked up before one is made; a fresh object is born at the root with identity
    //position, rotation and scale, which keeps SetParent(worldPositionStays: true) a no-op
    private Transform GetRoadParent()
    {
        if (roadParent != null) return roadParent.transform;

        roadParent = FindRootByName(RoadParentName);

        if (roadParent == null) roadParent = new GameObject(RoadParentName);

        return roadParent.transform;
    }

    public void RemoveRoad(Vector2Int pos)
    {
        CellData curCell = gridManager.GetCell(pos);
        if (curCell == null || curCell.type != CellType.Road)
        {
            return;
        }

        //a body standing on the tile keeps it: erasing the road under it would leave
        //it driving on nothing, so the tile flashes and the edit is refused
        TrafficManager traffic = ResolveTrafficManager();

        if (traffic != null && traffic.IsCellOccupiedByVehicle(pos))
        {
            if (curCell.roadTile != null)
                curCell.roadTile.Flash(unconnectedFlashColor, unconnectedFlashSeconds);

            return;
        }

        if (curCell.roadTile != null)
        {
            Destroy(curCell.roadTile.gameObject);
        }

        gridManager.SetCell(pos, CellType.Empty, roadTile: null);
        OnRoadRemoved?.Invoke(pos);
        OnRoadChanged?.Invoke();
    }

    //raised once at the end so listeners rebuild their state a single time instead of per removed cell
    [ContextMenu("Clear All Roads")]
    public void ClearAllRoads()
    {
        if (gridManager == null) return;

        //holdOpen is left alone: a clear can fire mid-drag and the gesture still ends on its own release
        holdTiles.Clear();
        holdConnected = false;

        //bodies go home first: the whole network is about to vanish, so a body left
        //standing on it would have nowhere to drive and no tile under it
        TrafficManager traffic = ResolveTrafficManager();

        if (traffic != null) traffic.SendAllVehiclesHome();

        var cells = gridManager.RemoveAllRoadCells();

        foreach (CellData cell in cells)
        {
            if (cell.roadTile != null)
            {
                Destroy(cell.roadTile.gameObject);
            }

            OnRoadRemoved?.Invoke(cell.GridPos);
        }

        OnRoadChanged?.Invoke();
    }

    private void OnDisable()
    {
        holdTiles.Clear();
        holdOpen = false;
        holdConnected = false;
        eraseHeld = false;
    }
}