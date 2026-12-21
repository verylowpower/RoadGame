using System.Collections.Generic;
using UnityEngine;

//pure geometry for a rectangular house footprint: the cells it covers, the cells
//on its edge, containment, and the border-to-border gap the spawner and the jam
//rules measure with. No 3D presentation, no grid lookup.

public static class HouseFootprint
{
    //anchor is the min corner, so every caller keeps one cell as the house address
    public static Vector2Int[] BuildCells(Vector2Int anchor, int columns, int rows)
    {
        columns = Mathf.Max(1, columns);
        rows = Mathf.Max(1, rows);

        Vector2Int[] cells = new Vector2Int[columns * rows];
        int index = 0;

        for (int x = 0; x < columns; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                cells[index] = anchor + new Vector2Int(x, y);
                index++;
            }
        }

        return cells;
    }

    //the ring around the rectangle: a road touching any face of any of these cells
    //connects the house, so GetHouse4Face and the camera scan this list
    public static Vector2Int[] BorderCells(Vector2Int anchor, int columns, int rows)
    {
        columns = Mathf.Max(1, columns);
        rows = Mathf.Max(1, rows);

        //a one-cell-wide rectangle is all border; the ring loop would list its cells twice
        if (columns == 1 || rows == 1) return BuildCells(anchor, columns, rows);

        List<Vector2Int> border = new();

        for (int x = 0; x < columns; x++)
        {
            border.Add(anchor + new Vector2Int(x, 0));
            border.Add(anchor + new Vector2Int(x, rows - 1));
        }

        for (int y = 1; y < rows - 1; y++)
        {
            border.Add(anchor + new Vector2Int(0, y));
            border.Add(anchor + new Vector2Int(columns - 1, y));
        }

        return border.ToArray();
    }

    public static bool Contains(IReadOnlyList<Vector2Int> cells, Vector2Int cell)
    {
        if (cells == null) return false;

        for (int i = 0; i < cells.Count; i++)
        {
            if (cells[i] == cell) return true;
        }

        return false;
    }

    //empty cell between two sets returns 1, touching sets return 0; int.MaxValue
    //means one side is empty, which no caller may treat as "close enough"
    public static int RectDistance(IReadOnlyList<Vector2Int> a, IReadOnlyList<Vector2Int> b)
    {
        if (a == null || b == null || a.Count == 0 || b.Count == 0) return int.MaxValue;

        GetBounds(a, out int minAx, out int minAy, out int maxAx, out int maxAy);
        GetBounds(b, out int minBx, out int minBy, out int maxBx, out int maxBy);

        int gapX = Mathf.Max(0, Mathf.Max(minBx - maxAx, minAx - maxBx));
        int gapY = Mathf.Max(0, Mathf.Max(minBy - maxAy, minAy - maxBy));

        return gapX + gapY;
    }

    private static void GetBounds(IReadOnlyList<Vector2Int> cells,
        out int minX, out int minY, out int maxX, out int maxY)
    {
        minX = int.MaxValue;
        minY = int.MaxValue;
        maxX = int.MinValue;
        maxY = int.MinValue;

        for (int i = 0; i < cells.Count; i++)
        {
            Vector2Int cell = cells[i];

            if (cell.x < minX) minX = cell.x;
            if (cell.x > maxX) maxX = cell.x;
            if (cell.y < minY) minY = cell.y;
            if (cell.y > maxY) maxY = cell.y;
        }
    }
}
