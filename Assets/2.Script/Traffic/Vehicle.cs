using System;
using System.Collections.Generic;
using UnityEngine;

//drives one body along the cell list handed over by TrafficManager,
//holds the right-hand lane between cells and reports when it arrives

public class Vehicle : MonoBehaviour
{
    [SerializeField] private float speed = 2f;
    [SerializeField] private float laneOffset = 0.2f;
    [SerializeField] private float turnSpeed = 10f;
    [SerializeField] private float heightOffset = 0.5f; //lift a Cube placeholder off the y = 0 ground plane
    [SerializeField] private float houseDwellSeconds = 0f;

    //a ProBuilder body can report an empty bounds on its first frame, so this stands
    //in for the body length until a renderer gives a real size
    [SerializeField] private float fallbackLength = 1f;

    public event Action<Vehicle> ReachedDestination;

    private GridManager grid;
    private List<Vector2Int> path;
    private int pathIndex;
    private House homeHouse;
    private House destinationHouse;
    private bool isIdle;
    private bool isBlocked;
    private Vector2Int blockedAtCell;
    private Vector2Int lastCell;
    private bool isDwelling;
    private float dwellRemaining;
    private Vector3 currentTargetWorld;

    //free distance left before the body has to stop; infinity means nothing ahead
    private float stopDistance = float.PositiveInfinity;

    private Renderer[] bodyRenderers;
    private float measuredLength;
    private bool hasMeasuredLength;
    private bool isVisible = true;

    //a waypoint counts as reached inside this distance; also the tolerance for
    //"the body already stands on this cell" so a reroute does not snap sideways
    private const float WaypointReachDistance = 0.01f;

    //shorter than this a direction carries no usable heading (0.0001 length)
    private const float MinDirLength = 0.0001f;

    public bool IsIdle => isIdle;

    public bool IsBlocked => isBlocked;

    public Vector2Int BlockedAtCell => blockedAtCell;

    public bool IsVisible => isVisible;

    public House HomeHouse => homeHouse;

    public House DestinationHouse => destinationHouse;

    public Vector2Int DestinationPos => destinationHouse != null ? destinationHouse.AnchorCell : lastCell;

    //the cell the body physically stands on, which is what road removal and the
    //occupancy check care about; CurrentCell answers where it is driving to
    public Vector2Int BodyCell
    {
        get
        {
            if (grid == null) return lastCell;
            return grid.WorldToGrid(transform.position);
        }
    }

    //length along the ground plane, used to keep the gap to the body ahead; the mesh
    //read is retried until a renderer reports real bounds, because a ProBuilder body
    //can still be empty at Awake and must not keep the fallback for the whole run
    public float VehicleLength
    {
        get
        {
            if (!hasMeasuredLength) CacheLength();
            return measuredLength;
        }
    }

    public bool IsStopped => isIdle || isDwelling || stopDistance <= 0f;

    public Vector2Int CurrentCell
    {
        get
        {
            if (isIdle || path == null || path.Count == 0) return lastCell;

            //pathIndex points at the waypoint being driven to, so report that cell:
            //a reroute seeded from the cell just left would send the body back a
            //full cell instead of picking up where the route was cut
            return path[Mathf.Clamp(pathIndex, 0, path.Count - 1)];
        }
    }

    private void Awake()
    {
        bodyRenderers = GetComponentsInChildren<Renderer>(true);
        CacheLength();
    }

    //home is the house the body serves, destination is the house it is driving to;
    //both are houses now because a house covers a rectangle of cells
    public void Init(GridManager gridManager, List<Vector2Int> path, House homeHouse,
        House destinationHouse)
    {
        grid = gridManager;
        this.path = path;
        this.homeHouse = homeHouse;
        this.destinationHouse = destinationHouse;
        pathIndex = 0;
        isIdle = false;
        isBlocked = false;
        isDwelling = false;
        stopDistance = float.PositiveInfinity;
        SetVisible(true);

        if (homeHouse != null) lastCell = homeHouse.AnchorCell;

        //no grid or nothing to drive yet: stay parked until SetPath hands over a route
        if (grid == null || this.path == null || this.path.Count == 0)
        {
            currentTargetWorld = transform.position;
            isIdle = true;
            return;
        }

        //Init owns the spawn placement: the body is dropped on the centre of the
        //first cell, which is the house it was spawned for, so the route starts
        //on the network instead of wherever the prefab happens to sit
        transform.position = grid.GridToWorld(this.path[0]) + Vector3.up * heightOffset;

        //the body now stands on the first cell, so targeting that cell's lane point
        //first would jerk it sideways; start at the next waypoint instead
        if (this.path.Count > 1)
        {
            Vector3 offset = transform.position - grid.GridToWorld(this.path[0]);
            offset.y = 0f;

            if (offset.sqrMagnitude < WaypointReachDistance * WaypointReachDistance)
                pathIndex = 1;
        }

        currentTargetWorld = WaypointWorld(pathIndex);
        lastCell = this.path[0];

        Vector3 startDir = currentTargetWorld - transform.position;
        startDir.y = 0f;
        if (startDir.sqrMagnitude > MinDirLength * MinDirLength)
            transform.rotation = Quaternion.LookRotation(startDir.normalized, Vector3.up);
    }

    //a new route also clears a block and puts a hidden body back on the road, which
    //is how a jam releases the moment the player reconnects the cut
    public void SetPath(List<Vector2Int> newPath, House newDestination)
    {
        path = newPath;
        pathIndex = 0;
        destinationHouse = newDestination;
        isIdle = false;
        isBlocked = false;
        isDwelling = false;
        dwellRemaining = 0f;
        stopDistance = float.PositiveInfinity;
        SetVisible(true);

        if (grid == null || path == null || path.Count == 0)
        {
            currentTargetWorld = transform.position;
            isIdle = true;
            return;
        }

        //a reroute off a house cell can start on the body's own cell, so the first
        //waypoint is skipped when it is already underneath
        if (path.Count > 1 && path[0] == BodyCell) pathIndex = 1;

        currentTargetWorld = WaypointWorld(pathIndex);
    }

    //parked at a house: hidden, because the body has driven inside the building
    public void ParkAtHouse(House house)
    {
        isIdle = true;
        isBlocked = false;
        isDwelling = false;
        dwellRemaining = 0f;
        path = null;
        pathIndex = 0;
        destinationHouse = house;

        if (house != null)
        {
            lastCell = house.AnchorCell;

            if (grid != null)
                transform.position = house.FootprintCenterWorld + Vector3.up * heightOffset;
        }

        SetVisible(false);
    }

    //parked on the network: stays visible, because a body stopped mid-road is
    //exactly what the player has to route around
    public void ParkAt(Vector2Int cell)
    {
        isIdle = true;
        isBlocked = false;
        isDwelling = false;
        dwellRemaining = 0f;
        path = null;
        pathIndex = 0;
        lastCell = cell;

        if (grid != null)
            transform.position = grid.GridToWorld(cell) + Vector3.up * heightOffset;

        SetVisible(true);
    }

    //stop on the cell just before the cut and stay there until a route is handed
    //back; the route is truncated so the body never drives into the hole
    public void BlockBefore(Vector2Int cell)
    {
        isBlocked = true;
        blockedAtCell = cell;

        if (path == null) return;

        int cut = -1;
        for (int i = Mathf.Max(0, pathIndex); i < path.Count; i++)
        {
            if (path[i] == cell) { cut = i; break; }
        }

        if (cut < 0) return;

        if (cut == 0)
        {
            //the body was standing on the cell that vanished: nothing is left to
            //drive, so it holds here and keeps showing
            path = null;
            isIdle = false;
            currentTargetWorld = transform.position;
            return;
        }

        path.RemoveRange(cut, path.Count - cut);

        //the truncated end is a hold point, not a destination: clamp the waypoint
        //index so the arrival branch cannot fire on it
        if (pathIndex >= path.Count) pathIndex = path.Count - 1;

        currentTargetWorld = WaypointWorld(pathIndex);
    }

    //how far the body may still roll this frame; the manager sets this from the
    //body ahead, and 0 holds the line whether the block came from a car or a hole
    public void SetStopDistance(float distance)
    {
        stopDistance = distance > 0f ? distance : 0f;
    }

    public void SetVisible(bool visible)
    {
        if (isVisible == visible) return;

        isVisible = visible;

        if (bodyRenderers == null) bodyRenderers = GetComponentsInChildren<Renderer>(true);

        foreach (Renderer renderer in bodyRenderers)
        {
            //renderers are disabled rather than the object, so the body keeps its
            //transform, its route and its place in the manager's list while hidden
            if (renderer != null) renderer.enabled = visible;
        }
    }

    public bool HasCellInRemainingPath(Vector2Int pos)
    {
        if (path == null) return false;

        for (int i = pathIndex; i < path.Count; i++)
        {
            if (path[i] == pos) return true;
        }

        return false;
    }

    private void Update()
    {
        if (isIdle) return;

        if (isDwelling)
        {
            dwellRemaining -= Time.deltaTime;

            if (dwellRemaining <= 0f)
            {
                isDwelling = false;
                isIdle = true;
                ReachedDestination?.Invoke(this);
            }

            return;
        }

        if (path == null || path.Count == 0) return;

        float step = speed * Time.deltaTime;
        if (stopDistance < step) step = stopDistance;

        //no room to move: hold the line but keep the heading, so a released queue
        //pulls away in the direction it was already facing
        if (step <= 0f) return;

        transform.position = Vector3.MoveTowards(transform.position, currentTargetWorld, step);

        Vector3 dir = currentTargetWorld - transform.position;
        dir.y = 0f;

        if (dir.sqrMagnitude > MinDirLength * MinDirLength)
        {
            Quaternion look = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
        }

        if ((currentTargetWorld - transform.position).sqrMagnitude <
            WaypointReachDistance * WaypointReachDistance)
        {
            lastCell = path[pathIndex];
            pathIndex++;

            if (pathIndex < path.Count)
            {
                currentTargetWorld = WaypointWorld(pathIndex);
                return;
            }

            //a blocked body stops on the last cell it may reach; it must not report
            //arrival, or the manager would hand it a fresh route around the hole
            if (isBlocked)
            {
                path = null;
                currentTargetWorld = transform.position;
                return;
            }

            //last waypoint: nothing left to drive, report once after the dwell
            bool atHouse = destinationHouse != null;

            if (atHouse) SetVisible(false);

            float dwell = houseDwellSeconds > 0f ? houseDwellSeconds : 0f;

            if (dwell <= 0f)
            {
                isIdle = true;
                ReachedDestination?.Invoke(this);
                return;
            }

            isDwelling = true;
            dwellRemaining = dwell;
        }
    }

    //world point the body aims for on path[index]; index must be in range
    private Vector3 WaypointWorld(int index)
    {
        Vector2Int cell = path[index];

        if (index < path.Count - 1)
            return WorldPointFor(cell, path[index + 1]);

        if (index == 0)
            return WorldPointFor(cell, cell);

        //no next cell, so the heading comes from the cell behind: lift that cell's
        //lane point one cell forward instead of recomputing with a flipped axis,
        //otherwise the body swaps to the other lane on the last stretch
        Vector3 previous = WorldPointFor(path[index - 1], cell);
        return previous + (grid.GridToWorld(cell) - grid.GridToWorld(path[index - 1]));
    }

    //cell centre lifted by heightOffset and shifted into the right-hand lane
    private Vector3 WorldPointFor(Vector2Int cell, Vector2Int nextCell)
    {
        Vector3 pos = grid.GridToWorld(cell) + Vector3.up * heightOffset;

        Vector3 dir = grid.GridToWorld(nextCell) - grid.GridToWorld(cell);
        dir.y = 0f;

        if (dir.sqrMagnitude < MinDirLength * MinDirLength)
        {
            dir = transform.forward;
            dir.y = 0f;

            if (dir.sqrMagnitude < MinDirLength * MinDirLength)
                dir = Vector3.forward;
        }

        Vector3 right = Vector3.Cross(Vector3.up, dir.normalized).normalized;
        return pos + right * laneOffset;
    }

    //the prefab pivot is not the body, so the length comes from the renderer mesh
    //bounds; the mesh bounds are read in the renderer's own local space, so a read
    //taken while the body faces a corner gives the same size as one taken at spawn
    private void CacheLength()
    {
        measuredLength = 0f;
        hasMeasuredLength = false;

        if (bodyRenderers == null) bodyRenderers = GetComponentsInChildren<Renderer>(true);

        Bounds combined = new();
        bool hasBounds = false;

        foreach (Renderer renderer in bodyRenderers)
        {
            if (renderer == null) continue;

            //an unbuilt ProBuilder mesh reports an empty box, so nothing is measured yet
            Bounds local = renderer.localBounds;
            if (local.size.sqrMagnitude <= 0f) continue;

            Vector3 scale = renderer.transform.lossyScale;

            Bounds part = new Bounds(local.center, new Vector3(
                Mathf.Abs(local.size.x * scale.x),
                Mathf.Abs(local.size.y * scale.y),
                Mathf.Abs(local.size.z * scale.z)));

            if (!hasBounds) { combined = part; hasBounds = true; }
            else combined.Encapsulate(part);
        }

        if (hasBounds)
        {
            //shortest axis is the height of a car, so the longer ground axis is the
            //one that decides the gap it needs
            float length = Mathf.Max(combined.size.x, combined.size.z);

            //a body with no generated mesh reports a zero or meaningless box
            if (length > 0.01f)
            {
                measuredLength = length;
                hasMeasuredLength = true;
            }
        }

        if (measuredLength <= 0f) measuredLength = Mathf.Max(0.01f, fallbackLength);
    }
}
