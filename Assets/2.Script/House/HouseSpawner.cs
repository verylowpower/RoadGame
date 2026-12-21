using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class HouseSpawner : MonoBehaviour
{
    public IReadOnlyList<House> SpawnedHouses => spawnedHouse;
    public event System.Action<House> HouseSpawned;
    [SerializeField] private GridManager gridManager;
    [SerializeField] private House housePrefab;
    private readonly List<House> spawnedHouse = new();
    private readonly HouseModelDatabase database = new();

    //spawned houses go under one container so the scene hierarchy stays readable;
    //found by name instead of created in Awake, so a cleared scene can supply its own
    private const string HouseParentName = "Houses";

    //the base was lowered after the play test: at the prefab's own height it read as a
    //tower under the house, so every clone is flattened to a thin slab instead
    private const float BaseWorldHeight = 0.1f;

    private GameObject houseParent;

    [SerializeField] private int minSpawnRadius = 3;
    [SerializeField] private int maxSpawnRadius = 7;
    [SerializeField] private int minDistanceBetweenHouses = 2;
    [SerializeField] private int maxAttempts = 50;

    //the database is loaded once, before Start can spawn the opening pair; a missing
    //file leaves the entry list empty so houses fall back to one cell and the cube
    public void Awake()
    {
        if (gridManager == null) return;

        database.Load(HouseModelDatabase.DefaultResourcePath, ReadCellSize());
    }

    public void Start()
    {
        SpawnInitialHouses();
    }

    public void SpawnHouseAt(Vector2Int pos, bool isConnected, bool hasSpawnedSuccessor)
    {
        HouseModelEntry entry = PickRandomEntry();
        Vector2Int[] cells = BuildFootprintCells(entry, pos);

        SpawnHouse(cells, entry, isConnected, hasSpawnedSuccessor);
    }

    //core search: the whole rectangle must sit on empty cells and keep the required
    //gap from every other house edge to edge, so a wide model cannot grow across a road
    public bool TryFindValidSpawnCell(House source, out Vector2Int anchor, out HouseModelEntry model)
    {
        anchor = Vector2Int.zero;
        model = null;

        if (source == null || source.Footprint == null || source.Footprint.Length == 0) return false;

        return TryFindSpawnAnchor(source.Footprint, source.AnchorCell, out anchor, out model);
    }

    //kept for callers that only know a cell: it searches as if a one-cell house stood
    //there, which is what this overload did before houses had a footprint
    public bool TryFindValidSpawnCell(Vector2Int center, out Vector2Int result)
    {
        result = Vector2Int.zero;

        Vector2Int[] sourceCells = HouseFootprint.BuildCells(center, 1, 1);

        return TryFindSpawnAnchor(sourceCells, center, out result, out _);
    }

    //true when a house was spawned, so a caller can tell a full board from a spawn
    public bool SpawnHouseNear(House source)
    {
        if (source == null) return false;
        if (!TryFindValidSpawnCell(source, out Vector2Int anchor, out HouseModelEntry model)) return false;

        SpawnHouse(BuildFootprintCells(model, anchor), model, false, false);
        return true;
    }

    public void SpawnInitialHouses()
    {
        SpawnHouseAt(Vector2Int.zero, true, true);

        if (spawnedHouse.Count > 0) SpawnHouseNear(spawnedHouse[0]);
    }

    //destroys the house objects but leaves the grid alone, so the caller decides
    //whether the cells those houses occupied survive the reset
    public void ClearSpawnedHouses()
    {
        foreach (House h in spawnedHouse)
        {
            if (h == null) continue;
            Destroy(h.gameObject);
        }

        spawnedHouse.Clear();
    }

    //roots only, so a nested object that happens to share the name never captures the houses
    private static GameObject FindRootByName(string rootName)
    {
        GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();

        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == rootName) return roots[i];
        }

        return null;
    }

    //lazily resolved on the first spawn: a container the scene already provides is reused,
    //one created here is never destroyed, so the hierarchy keeps its order across clears
    private Transform GetHouseParent()
    {
        if (houseParent != null) return houseParent.transform;

        houseParent = FindRootByName(HouseParentName);

        if (houseParent == null) houseParent = new GameObject(HouseParentName);

        return houseParent.transform;
    }

    private bool TryFindSpawnAnchor(Vector2Int[] sourceFootprint, Vector2Int sourceAnchor,
        out Vector2Int anchor, out HouseModelEntry model)
    {
        anchor = Vector2Int.zero;
        model = null;

        if (gridManager == null) return false;

        int maxExpansion = 5;
        int currentMaxRadius = maxSpawnRadius;

        //the 2-cell floor is the anti-soft-lock rule: any closer and the new rectangle
        //can swallow the gap the road needs to reach the source house
        int minGap = Mathf.Max(2, minDistanceBetweenHouses);

        for (int e = 0; e < maxExpansion; e++)
        {
            for (int i = 0; i < maxAttempts; i++)
            {
                int offsetX = Random.Range(-currentMaxRadius, currentMaxRadius + 1);
                int offsetY = Random.Range(-currentMaxRadius, currentMaxRadius + 1);
                Vector2Int candidateAnchor = sourceAnchor + new Vector2Int(offsetX, offsetY);

                HouseModelEntry entry = PickRandomEntry();
                Vector2Int[] cells = BuildFootprintCells(entry, candidateAnchor);

                //radius is measured border to border, so a large model is pushed out by
                //its own size instead of landing with its corner on the source house
                int gap = HouseFootprint.RectDistance(sourceFootprint, cells);

                if (gap < minSpawnRadius || gap > currentMaxRadius)
                    continue;

                if (!IsFootprintClear(cells))
                    continue;

                if (!IsFarFromOtherHouses(cells, minGap))
                    continue;

                anchor = candidateAnchor;
                model = entry;
                return true;
            }
            currentMaxRadius += 2;
        }

        return false;
    }

    private void SpawnHouse(Vector2Int[] cells, HouseModelEntry entry, bool isConnected,
        bool hasSpawnedSuccessor)
    {
        Vector3 center = FootprintCenterWorld(cells);
        GameObject modelPrefab = LoadModel(entry);

        House newHouse = Instantiate(housePrefab, center, Quaternion.identity);

        //parented before Init so the scale-in animation measures against an identity parent
        newHouse.transform.SetParent(GetHouseParent(), true);

        //bases go in before Init and for every footprint, one cell included: Init zeroes the
        //root scale and animates it back, so the bases have to be measured and parented
        //while the root still stands at full size
        BuildFootprintBases(newHouse, cells, center, ReadCellSize());

        newHouse.Init(cells, center, isConnected, hasSpawnedSuccessor, modelPrefab, entry);

        //every cell of the rectangle points at the same House, so any cell lookup
        //that lands inside the footprint resolves to its owner
        foreach (Vector2Int cell in cells)
        {
            gridManager.SetCell(cell, CellType.House, newHouse, null);
        }

        spawnedHouse.Add(newHouse);

        //listeners get a house that is fully initialised, already in the grid and
        //already in SpawnedHouses, so a handler can read it without re-checking
        HouseSpawned?.Invoke(newHouse);
    }

    //the placeholder cube that used to stand under a house is repeated under every cell of
    //the footprint and the root is lifted onto the stack; a one-cell house follows the same
    //rule with a single cell, where the base shares the root's X/Z and the model bottom
    //rests on the slab top instead of on the ground
    private void BuildFootprintBases(House root, Vector2Int[] cells, Vector3 center, float cellWidth)
    {
        GameObject firstBase = Instantiate(housePrefab, gridManager.GridToWorld(cells[0]),
            Quaternion.identity).gameObject;

        //no measurable renderer means no base can be sized, so the house keeps its
        //single-cell look rather than floating over an unsized block
        if (!TryResolveBaseFill(firstBase, cellWidth, out float factor, out float _))
        {
            Destroy(firstBase);
            return;
        }

        //the scale is applied before the height is read, because the raise has to match
        //the base's real height and not the cell width
        firstBase.transform.localScale *= factor;

        //flattened after the horizontal fill so the slab keeps its one-cell footprint and
        //only loses thickness; the multiplier comes from the measured span instead of a
        //hand-divided prefab scale, which a rotated or nested child would break
        if (!TryMeasureWorldSpan(firstBase, out float _, out float filledHeight, out float _) ||
            filledHeight <= 0f)
        {
            Destroy(firstBase);
            return;
        }

        float verticalMultiplier = BaseWorldHeight / filledHeight;

        Vector3 baseScale = firstBase.transform.localScale;
        baseScale.y *= verticalMultiplier;
        firstBase.transform.localScale = baseScale;

        //measured again after the flatten, so the raise below is the slab that exists now
        if (!TryMeasureWorldSpan(firstBase, out float _, out float height, out float _) || height <= 0f)
        {
            Destroy(firstBase);
            return;
        }

        firstBase.transform.position = new Vector3(firstBase.transform.position.x, height * 0.5f,
            firstBase.transform.position.z);
        root.transform.position = new Vector3(center.x, height, center.z);

        AttachBase(root, firstBase, cells[0]);

        //built in the same frame as the first base: the root scale animation zeroes the
        //root right after this, so a base added later would be measured against zero
        for (int i = 1; i < cells.Length; i++)
        {
            GameObject extraBase = Instantiate(housePrefab, gridManager.GridToWorld(cells[i]),
                Quaternion.identity).gameObject;

            extraBase.transform.localScale *= factor;

            Vector3 extraScale = extraBase.transform.localScale;
            extraScale.y *= verticalMultiplier;
            extraBase.transform.localScale = extraScale;

            extraBase.transform.position = new Vector3(extraBase.transform.position.x, height * 0.5f,
                extraBase.transform.position.z);

            AttachBase(root, extraBase, cells[i]);
        }
    }

    //the base is decoration only: its House component is removed so nothing can treat a
    //base as a spawned house, and its renderer is never registered for the connection tint
    private void AttachBase(House root, GameObject baseObject, Vector2Int cell)
    {
        baseObject.transform.SetParent(root.transform, true);
        baseObject.name = $"Base_{cell.x}_{cell.y}";

        House strayHouse = baseObject.GetComponent<House>();

        if (strayHouse != null) Destroy(strayHouse);
    }

    //the fill factor comes from the measured span so a prefab of any size lands on
    //exactly one cell; a prefab already one cell wide yields 1 and needs no guess
    private static bool TryResolveBaseFill(GameObject clone, float cellWidth, out float factor,
        out float height)
    {
        factor = 0f;
        height = 0f;

        if (!TryMeasureWorldSpan(clone, out float spanX, out float spanY, out float spanZ)) return false;
        if (spanX <= 0f || spanZ <= 0f) return false;

        factor = cellWidth / Mathf.Max(spanX, spanZ);
        height = spanY;

        return factor > 0f;
    }

    //world-space extents of a clone as the player would see it: inactive children are
    //included because a model's hidden parts still sit inside the prefab, and renderers
    //are used instead of colliders so a prefab without one still measures
    private static bool TryMeasureWorldSpan(GameObject clone, out float spanX, out float spanY,
        out float spanZ)
    {
        spanX = 0f;
        spanY = 0f;
        spanZ = 0f;

        Bounds bounds = default;
        bool hasBounds = false;

        foreach (Renderer renderer in clone.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == null) continue;

            if (!hasBounds)
            {
                bounds = renderer.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        if (!hasBounds) return false;

        spanX = bounds.size.x;
        spanY = bounds.size.y;
        spanZ = bounds.size.z;

        return true;
    }

    //cellSize is a private serialized field on GridManager, so it is measured through
    //two grid points instead of widening that class's public surface
    private float ReadCellSize()
    {
        float size = (gridManager.GridToWorld(Vector2Int.right) - gridManager.GridToWorld(Vector2Int.zero)).x;
        return size > 0f ? size : 1f;
    }

    private HouseModelEntry PickRandomEntry()
    {
        if (database.Entries.Count == 0) return null;

        return database.Entries[Random.Range(0, database.Entries.Count)];
    }

    //no usable entry means the database is absent or empty, so the footprint collapses
    //to the single cell the house used to occupy and the root cube stays visible
    private Vector2Int[] BuildFootprintCells(HouseModelEntry entry, Vector2Int anchor)
    {
        if (entry != null && database.TryGetFootprintCells(entry, anchor, out Vector2Int[] cells))
            return cells;

        return HouseFootprint.BuildCells(anchor, 1, 1);
    }

    private GameObject LoadModel(HouseModelEntry entry)
    {
        if (entry == null) return null;

        return database.LoadModel(entry);
    }

    private bool IsFootprintClear(Vector2Int[] cells)
    {
        foreach (Vector2Int cell in cells)
        {
            if (!gridManager.IsCellEmpty(cell)) return false;
        }

        return true;
    }

    //the candidate rectangle itself is its border, so a gap below the floor anywhere
    //in the list rejects the whole placement
    private bool IsFarFromOtherHouses(Vector2Int[] cells, int minGap)
    {
        foreach (House h in spawnedHouse)
        {
            if (h == null) continue;

            if (HouseFootprint.RectDistance(cells, h.Footprint) < minGap) return false;
        }

        return true;
    }

    //the rectangle's world middle: an even span lands between cell centres, which is
    //why the model is placed from the centre instead of from a corner cell
    private Vector3 FootprintCenterWorld(Vector2Int[] cells)
    {
        if (cells == null || cells.Length == 0) return Vector3.zero;

        Vector2Int min = cells[0];
        Vector2Int max = cells[0];

        foreach (Vector2Int cell in cells)
        {
            if (cell.x < min.x) min.x = cell.x;
            if (cell.y < min.y) min.y = cell.y;
            if (cell.x > max.x) max.x = cell.x;
            if (cell.y > max.y) max.y = cell.y;
        }

        return (gridManager.GridToWorld(min) + gridManager.GridToWorld(max)) * 0.5f;
    }
}
