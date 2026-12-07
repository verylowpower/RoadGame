using System.Collections.Generic;
using UnityEngine;

public class HouseSpawner : MonoBehaviour
{
    public IReadOnlyList<House> SpawnedHouses => spawnedHouse;
    [SerializeField] private GridManager gridManager;
    [SerializeField] private House housePrefab;
    private readonly List<House> spawnedHouse = new();

    [SerializeField] private int minSpawnRadius = 3;
    [SerializeField] private int maxSpawnRadius = 7;
    [SerializeField] private int minDistanceBetweenHouses = 2;
    [SerializeField] private int maxAttempts = 50;

    public void Start()
    {
        SpawnInitialHouses();
    }

    public void SpawnHouseAt(Vector2Int pos, bool isConnected, bool hasSpawnedSuccessor)
    {

        House newHouse = Instantiate(housePrefab, gridManager.GridToWorld(pos), Quaternion.identity);

        newHouse.Init(pos, isConnected, hasSpawnedSuccessor);

        gridManager.SetCell(pos, CellType.House, newHouse, null);

        spawnedHouse.Add(newHouse);
    }

    public bool TryFindValidSpawnCell(Vector2Int center, out Vector2Int result)
    {
        int maxExpansion = 5;
        int currentMaxRadius = maxSpawnRadius;

        for (int e = 0; e < maxExpansion; e++)
        {
            for (int i = 0; i < maxAttempts; i++)
            {
                int offsetX = Random.Range(-currentMaxRadius, currentMaxRadius + 1);
                int offsetY = Random.Range(-currentMaxRadius, currentMaxRadius + 1);
                Vector2Int offset = new Vector2Int(offsetX, offsetY);

                float distance = Vector2Int.Distance(Vector2Int.zero, offset);

                Vector2Int candidate = center + offset;

                if (!gridManager.IsCellEmpty(candidate))
                    continue;

                if (distance < minSpawnRadius || distance > currentMaxRadius)
                    continue;

                bool tooClose = false;

                foreach (House h in spawnedHouse)
                {
                    if (Vector2.Distance(candidate, h.GridPos) <
                    minDistanceBetweenHouses)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose)
                    continue;

                result = candidate;
                return true;
            }
            currentMaxRadius += 2;
        }

        result = Vector2Int.zero;
        return false;
    }

    //if TryFindValidSpawnCell = true 
    //spawnHouseAt pos
    public void SpawnHouseNear(Vector2Int center)
    {
        if (TryFindValidSpawnCell(center, out Vector2Int validPos))
        {
            SpawnHouseAt(validPos, false, false);
        }
    }

    public void SpawnInitialHouses()
    {
        SpawnHouseAt(Vector2Int.zero, true, true);
        SpawnHouseNear(Vector2Int.zero);
    }
}