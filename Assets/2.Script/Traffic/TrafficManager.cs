using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

//owns every vehicle body: spawns one when a house joins the road network,
//hands out the next house to drive to, keeps bodies apart on the same lane,
//and reroutes whatever the road edit broke

public class TrafficManager : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;
    [SerializeField] private PathFinder pathFinder;
    [SerializeField] private RoadBuilder roadBuilder;
    [SerializeField] private GameController gameController;
    [SerializeField] private HouseSpawner houseSpawner;
    [SerializeField] private Vehicle vehiclePrefab;

    //clear space kept between the nose of a body and the tail of the one ahead,
    //in world units, so a queue stands apart instead of overlapping
    [SerializeField] private float vehicleGap = 0.5f;

    //this many bodies queueing behind one cut is enough to give up on that route
    [SerializeField] private int jamReleaseCount = 5;

    //leaves the measured prefab bounds in charge when 0
    [SerializeField] private float vehicleLengthOverride = 0f;

    private List<Vehicle> vehicles = new();

    //reused so a walk over bodies never allocates a list per frame
    private List<Vehicle> affectedVehicles = new();

    //stalled counts per cut cell, cleared and refilled each frame instead of allocated
    private readonly Dictionary<Vector2Int, int> stalledCounts = new();

    //one entry per cut already released, so a standing jam is not rerouted every frame
    private readonly HashSet<Vector2Int> releasedJams = new();

    //root object every spawned body hangs under, found or made on first spawn
    private const string VehicleParentName = "Vehicles";
    private GameObject vehicleParent;

    //shorter than this a heading carries no usable direction
    private const float MinDirLength = 0.0001f;

    //a body counts as travelling the same way only when its heading agrees this much,
    //which keeps opposite-direction traffic on the other lane from braking each other
    private const float SameHeadingDot = 0.5f;

    void OnEnable()
    {
        if (gameController != null)
            gameController.HaveConnectHouse += OnHouseConnected;

        if (roadBuilder != null)
        {
            roadBuilder.OnRoadChanged += OnRoadChangedRetry;
            roadBuilder.OnRoadRemoved += OnRoadRemoved;
        }
    }

    void OnDisable()
    {
        if (gameController != null)
            gameController.HaveConnectHouse -= OnHouseConnected;

        if (roadBuilder != null)
        {
            roadBuilder.OnRoadChanged -= OnRoadChangedRetry;
            roadBuilder.OnRoadRemoved -= OnRoadRemoved;
        }
    }

    //unhooks each body before destroying it so a pending invoke cannot land on a
    //vehicle that is already gone
    public void ClearVehicles()
    {
        foreach (Vehicle vehicle in vehicles)
        {
            if (vehicle == null) continue;
            vehicle.ReachedDestination -= OnVehicleReached;
            Destroy(vehicle.gameObject);
        }

        vehicles.Clear();
        affectedVehicles.Clear();
        releasedJams.Clear();
    }

    private static GameObject FindRootByName(string rootName)
    {
        GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();

        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == rootName) return roots[i];
        }

        return null;
    }

    //a container already standing in the scene is reused, so clearing and rebuilding
    //traffic does not stack a second one beside it
    private Transform GetVehicleParent()
    {
        if (vehicleParent != null) return vehicleParent.transform;

        vehicleParent = FindRootByName(VehicleParentName);

        if (vehicleParent == null) vehicleParent = new GameObject(VehicleParentName);

        return vehicleParent.transform;
    }

    public void SpawnVehicleFor(House house)
    {
        if (house == null || vehiclePrefab == null || gridManager == null ||
            houseSpawner == null) return;

        //the body is born on the house it serves, so that house is never its own
        //first destination
        TryPickDestination(house, house, out House target, out List<Vector2Int> path);

        Vehicle vehicle = Instantiate(vehiclePrefab);

        //parented before Init so the body reports its world position the same way as
        //an unparented spawn; the container sits at the origin with no rotation
        vehicle.transform.SetParent(GetVehicleParent(), true);

        vehicle.Init(gridManager, path, house, target);

        if (target == null || path == null || path.Count == 0)
            vehicle.ParkAtHouse(house);

        vehicle.ReachedDestination += OnVehicleReached;
        vehicles.Add(vehicle);
    }

    //true when a visible body has its centre inside this cell, which is what
    //RoadBuilder asks before letting the player erase a road out from under it
    public bool IsCellOccupiedByVehicle(Vector2Int pos)
    {
        if (gridManager == null) return false;

        foreach (Vehicle vehicle in vehicles)
        {
            if (vehicle == null || !vehicle.IsVisible) continue;

            if (gridManager.WorldToGrid(vehicle.transform.position) == pos) return true;
        }

        return false;
    }

    //every body goes back inside the house it serves: used only by ClearAllRoads,
    //where the whole network disappears and a body stopped mid-road has nowhere to
    //stand. A body whose home is gone keeps its cell and stays visible
    public void SendAllVehiclesHome()
    {
        foreach (Vehicle vehicle in vehicles)
        {
            if (vehicle == null) continue;

            House home = vehicle.HomeHouse;

            if (home != null)
            {
                vehicle.ParkAtHouse(home);
                continue;
            }

            vehicle.ParkAt(vehicle.BodyCell);
        }

        releasedJams.Clear();
    }

    //fromHouse is the house the route starts at and excluded is the one just left,
    //so a body cannot pick the house it is parked inside as its next stop
    private bool TryPickDestination(House fromHouse, House excluded, out House target,
        out List<Vector2Int> path)
    {
        target = null;
        path = null;

        if (pathFinder == null || houseSpawner == null || fromHouse == null) return false;

        List<House> candidates = new();
        List<List<Vector2Int>> candidatePaths = new();

        foreach (House candidate in houseSpawner.SpawnedHouses)
        {
            if (candidate == null || candidate == excluded) continue;

            List<Vector2Int> candidatePath = pathFinder.FindPath(fromHouse, candidate);

            //an empty list is the pathfinder's "no route", not a route of length zero
            if (candidatePath == null || candidatePath.Count == 0) continue;

            candidates.Add(candidate);
            candidatePaths.Add(candidatePath);
        }

        if (candidates.Count == 0) return false;

        int pick = Random.Range(0, candidates.Count);
        target = candidates[pick];
        path = candidatePaths[pick];
        return true;
    }

    //same picker from a bare cell, for a body standing mid-road with no house of its
    //own to seed from
    private bool TryPickDestination(Vector2Int fromCell, House excluded, out House target,
        out List<Vector2Int> path)
    {
        target = null;
        path = null;

        if (pathFinder == null || houseSpawner == null) return false;

        List<House> candidates = new();
        List<List<Vector2Int>> candidatePaths = new();

        foreach (House candidate in houseSpawner.SpawnedHouses)
        {
            if (candidate == null || candidate == excluded) continue;

            List<Vector2Int> candidatePath = pathFinder.FindPath(fromCell, candidate);

            if (candidatePath == null || candidatePath.Count == 0) continue;

            candidates.Add(candidate);
            candidatePaths.Add(candidatePath);
        }

        if (candidates.Count == 0) return false;

        int pick = Random.Range(0, candidates.Count);
        target = candidates[pick];
        path = candidatePaths[pick];
        return true;
    }

    private void OnHouseConnected(House house)
    {
        SpawnVehicleFor(house);
    }

    private void OnVehicleReached(Vehicle vehicle)
    {
        if (vehicle == null) return;

        House reached = vehicle.DestinationHouse;

        //no house under the body means the cell it drove to is gone, so it stays
        //parked where it stands instead of starting from a target it lost
        if (reached == null)
        {
            vehicle.ParkAt(vehicle.BodyCell);
            return;
        }

        if (TryPickDestination(reached, reached, out House target, out List<Vector2Int> path))
        {
            //a body that dwelled inside the house was hidden, so SetPath shows it
            //again as it pulls out for the next leg
            vehicle.SetPath(path, target);
            return;
        }

        vehicle.ParkAtHouse(reached);
    }

    //a cut never destroys a body: one whose remaining route used the cell stops in
    //front of the hole and waits, and one that already stands on or past it drives
    //its current leg out because nothing ahead of it changed
    private void OnRoadRemoved(Vector2Int pos)
    {
        foreach (Vehicle vehicle in vehicles)
        {
            if (vehicle == null) continue;
            if (!vehicle.HasCellInRemainingPath(pos)) continue;
            if (vehicle.BodyCell == pos) continue;

            vehicle.BlockBefore(pos);
        }
    }

    private void OnRoadChangedRetry()
    {
        foreach (Vehicle vehicle in vehicles)
        {
            if (vehicle == null) continue;

            //a blocked body was stopped by a cut and never reported arrival, so it is
            //not idle; a moving body keeps the route it committed to
            if (!vehicle.IsIdle && !vehicle.IsBlocked) continue;

            House excluded = vehicle.DestinationHouse;

            if (TryPickDestination(vehicle.BodyCell, excluded, out House target,
                out List<Vector2Int> path))
                vehicle.SetPath(path, target);
        }
    }

    private void Update()
    {
        if (vehicles.Count == 0) return;

        ApplyQueueSpacing();
        ReleaseJamsIfNeeded();
    }

    //every body is given the free distance to the tail of the one ahead on its lane;
    //a body with nothing ahead gets an unbounded allowance and rolls on
    private void ApplyQueueSpacing()
    {
        foreach (Vehicle vehicle in vehicles)
        {
            if (vehicle == null || !vehicle.IsVisible) continue;

            vehicle.SetStopDistance(FreeDistanceAhead(vehicle));
        }
    }

    //measured along the subject's own heading, so the gap is the clear road between
    //two bodies travelling the same way, not the straight-line distance between them
    private float FreeDistanceAhead(Vehicle subject)
    {
        Vector3 origin = subject.transform.position;
        Vector3 forward = subject.transform.forward;
        forward.y = 0f;

        if (forward.sqrMagnitude < MinDirLength * MinDirLength) forward = Vector3.forward;
        forward.Normalize();

        float halfOwn = EffectiveLength(subject) * 0.5f;
        float free = float.PositiveInfinity;

        foreach (Vehicle other in vehicles)
        {
            if (other == null || other == subject || !other.IsVisible) continue;

            //only a body standing on the route ahead can block: a vehicle on a parallel
            //road one cell over shares the heading and sits inside one body length
            //sideways, but never occupies the cells this one is about to drive through
            Vector2Int otherCell = other.BodyCell;
            if (otherCell != subject.BodyCell && !subject.HasCellInRemainingPath(otherCell)) continue;

            Vector3 heading = other.transform.forward;
            heading.y = 0f;

            //opposite-direction traffic in the other lane is not in the way
            if (heading.sqrMagnitude >= MinDirLength * MinDirLength &&
                Vector3.Dot(forward, heading.normalized) < SameHeadingDot) continue;

            Vector3 delta = other.transform.position - origin;
            delta.y = 0f;

            float along = Vector3.Dot(delta, forward);

            //behind or level: this body is not looking at it
            if (along <= 0f) continue;

            float lateral = (delta - forward * along).magnitude;

            //a body across the road on the other half of the lane is past this one
            if (lateral > halfOwn + EffectiveLength(other) * 0.5f) continue;

            float clear = along - halfOwn - EffectiveLength(other) * 0.5f - Mathf.Max(0f, vehicleGap);

            if (clear < free) free = clear;
        }

        return free;
    }

    //a jam is counted per cut cell: every body stopped in front of the same hole is
    //one queue, whatever its route
    private void ReleaseJamsIfNeeded()
    {
        Dictionary<Vector2Int, int> stalled = new();

        foreach (Vehicle vehicle in vehicles)
        {
            if (vehicle == null || !vehicle.IsVisible || !vehicle.IsBlocked) continue;

            Vector2Int cell = vehicle.BlockedAtCell;

            stalled.TryGetValue(cell, out int count);
            stalled[cell] = count + 1;
        }

        if (stalled.Count == 0) return;

        foreach (KeyValuePair<Vector2Int, int> pair in stalled)
        {
            if (pair.Value < Mathf.Max(1, jamReleaseCount)) continue;

            //released once per cut: the counter would otherwise fire every frame and
            //reroute the whole map repeatedly while the jam stands
            if (!releasedJams.Add(pair.Key)) continue;

            RerouteAround(pair.Key);
        }
    }

    //every body whose route still runs through the jam tries another way; a body with
    //no alternative keeps its place, because a stopped body beats a vanished one
    private void RerouteAround(Vector2Int jamCell)
    {
        affectedVehicles.Clear();

        foreach (Vehicle vehicle in vehicles)
        {
            if (vehicle == null) continue;

            //a blocked body already had its route truncated, so it no longer carries
            //the jam cell; it still has to be offered the way around
            if (!vehicle.IsBlocked && !vehicle.HasCellInRemainingPath(jamCell)) continue;

            affectedVehicles.Add(vehicle);
        }

        foreach (Vehicle vehicle in affectedVehicles)
        {
            if (vehicle == null) continue;

            if (!TryPickDestination(vehicle.BodyCell, vehicle.DestinationHouse,
                out House target, out List<Vector2Int> path)) continue;

            //a route that still runs through the jam releases nothing
            if (ContainsCell(path, jamCell)) continue;

            vehicle.SetPath(path, target);
        }

        affectedVehicles.Clear();
    }

    private static bool ContainsCell(List<Vector2Int> path, Vector2Int cell)
    {
        if (path == null) return false;

        for (int i = 0; i < path.Count; i++)
        {
            if (path[i] == cell) return true;
        }

        return false;
    }

    private float EffectiveLength(Vehicle vehicle)
    {
        if (vehicleLengthOverride > 0f) return vehicleLengthOverride;
        return Mathf.Max(0.01f, vehicle.VehicleLength);
    }
}
