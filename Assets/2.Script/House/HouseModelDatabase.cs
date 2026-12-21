using System;
using System.Collections.Generic;
using UnityEngine;

//one baked building prefab: the renderer AABB measured at identity pose, the scale
//the game applies to it, the footprint that follows from both, and the Resources
//path the runtime loads the prefab by

[Serializable]
public class HouseModelEntry
{
    public string name;
    public string resourcePath;
    public Vector3 boundsSize;
    public Vector3 boundsCenter;
    public float scale = 1f;
    public int columns;
    public int rows;
}

[Serializable]
public class HouseDatabaseFile
{
    public int version;
    public List<HouseModelEntry> entries;
}

//reads Assets/5.Database/Resources/HouseDatabase.json and turns a baked bounds size
//into the cell count a footprint needs. A missing or broken file is not an error:
//the spawner falls back to a single cell with no model.

public class HouseModelDatabase
{
    public const string DefaultResourcePath = "HouseDatabase";

    //measurement noise from a bounds read is far below this, so a 2.0000001 span
    //still rounds to two cells instead of three
    private const float CellEpsilon = 1e-4f;

    private readonly List<HouseModelEntry> entries = new();

    public IReadOnlyList<HouseModelEntry> Entries => entries;

    public bool Load(string resourcePath, float cellSize)
    {
        entries.Clear();

        string path = string.IsNullOrEmpty(resourcePath) ? DefaultResourcePath : resourcePath;

        TextAsset asset = Resources.Load<TextAsset>(path);
        if (asset == null) return false;

        HouseDatabaseFile file;
        try
        {
            file = JsonUtility.FromJson<HouseDatabaseFile>(asset.text);
        }
        catch (ArgumentException)
        {
            return false;
        }

        if (file == null || file.entries == null) return false;

        foreach (HouseModelEntry entry in file.entries)
        {
            //an entry with no path cannot be loaded, so it cannot place a house either
            if (entry == null || string.IsNullOrEmpty(entry.resourcePath)) continue;

            ComputeFootprint(entry, cellSize);
            entries.Add(entry);
        }

        return entries.Count > 0;
    }

    //cells the entry covers when anchored at anchor; false when the entry is unusable
    public bool TryGetFootprintCells(HouseModelEntry entry, Vector2Int anchor, out Vector2Int[] cells)
    {
        if (entry == null || entry.columns < 1 || entry.rows < 1)
        {
            cells = Array.Empty<Vector2Int>();
            return false;
        }

        cells = HouseFootprint.BuildCells(anchor, entry.columns, entry.rows);
        return true;
    }

    //the model is loaded per spawn; Resources.Load already keeps the asset in memory
    public GameObject LoadModel(HouseModelEntry entry)
    {
        if (entry == null || string.IsNullOrEmpty(entry.resourcePath)) return null;
        return Resources.Load<GameObject>(entry.resourcePath);
    }

    private static void ComputeFootprint(HouseModelEntry entry, float cellSize)
    {
        float size = cellSize > 0f ? cellSize : 1f;
        float modelScale = entry.scale > 0f ? entry.scale : 1f;

        entry.columns = CellsForSpan(entry.boundsSize.x * modelScale, size);
        entry.rows = CellsForSpan(entry.boundsSize.z * modelScale, size);
    }

    private static int CellsForSpan(float span, float cellSize)
    {
        //a rounded-up count with the epsilon already removed, so a span that lands
        //exactly on a cell boundary does not claim an extra row of cells
        return Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(span) / cellSize - CellEpsilon));
    }
}
