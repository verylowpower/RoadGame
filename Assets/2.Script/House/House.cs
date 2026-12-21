using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class House : MonoBehaviour
{
    [SerializeField] private float spawnScaleSeconds = 0.3f;
    [SerializeField] private float unconnectedDarkness = 0.35f;

    public Vector2Int[] Footprint { get; private set; } = System.Array.Empty<Vector2Int>();
    public Vector2Int[] BorderCells { get; private set; } = System.Array.Empty<Vector2Int>();
    public Vector2Int AnchorCell { get; private set; }
    public Vector3 FootprintCenterWorld { get; private set; }
    public bool IsConnected { get; set; }
    public bool HasSpawnedSuccessor { get; set; }

    //one entry per renderer, so a model made of several materials still darkens
    //every part with its own base colour instead of one averaged tint
    private readonly List<Renderer> modelRenderers = new();
    private readonly List<string> colorProperties = new();
    private readonly List<Color> baseColors = new();
    private MaterialPropertyBlock propertyBlock;
    private bool hasTintProperty;
    private Vector3 originalScale;
    private Coroutine scaleRoutine;

    [System.Flags]
    public enum HouseDirection
    {
        Empty = 0,
        North = 1,
        East = 2,
        South = 4,
        West = 8
    }

    public HouseDirection HouseDirect { get; set; }

    //the footprint is the rectangle of grid cells this house owns and center is its
    //world middle; the model entry carries the baked bounds that place the visual,
    //since a Bricktown prefab pivot is not guaranteed to sit at its base centre
    public void Init(Vector2Int[] footprint, Vector3 footprintCenterWorld, bool isConnected,
    bool hasSpawnedSuccessor, GameObject modelPrefab, HouseModelEntry modelEntry)
    {
        Footprint = footprint ?? System.Array.Empty<Vector2Int>();
        AnchorCell = FindAnchorCell(Footprint);
        BorderCells = HouseFootprint.BorderCells(AnchorCell,
            ColumnCount(Footprint), RowCount(Footprint));
        FootprintCenterWorld = footprintCenterWorld;

        IsConnected = isConnected;
        HouseDirect = HouseDirection.Empty;
        HasSpawnedSuccessor = hasSpawnedSuccessor;
        gameObject.name = $"House_{AnchorCell.x}_{AnchorCell.y}";

        GameObject modelInstance = SpawnModel(modelPrefab, modelEntry);

        CacheVisuals(modelInstance);
        originalScale = transform.localScale;
        StartSpawnScale();
        ApplyConnectionVisual(isConnected);
    }

    //the model is a child so the spawn scale animation on the root carries it along;
    //its AABB is centred on the root and its base is put on the ground plane, so the
    //visual matches the cells the footprint claims whatever the prefab pivot is
    private GameObject SpawnModel(GameObject modelPrefab, HouseModelEntry modelEntry)
    {
        if (modelPrefab == null) return null;

        float scale = modelEntry != null && modelEntry.scale > 0f ? modelEntry.scale : 1f;
        Vector3 boundsSize = modelEntry != null ? modelEntry.boundsSize : Vector3.zero;
        Vector3 boundsCenter = modelEntry != null ? modelEntry.boundsCenter : Vector3.zero;

        GameObject instance = Instantiate(modelPrefab, transform);
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one * scale;
        instance.transform.localPosition = new Vector3(
            -boundsCenter.x * scale,
            (boundsSize.y * 0.5f - boundsCenter.y) * scale,
            -boundsCenter.z * scale);

        return instance;
    }

    //reads each shared material so a house that never changes tint allocates no clone
    private void CacheVisuals(GameObject modelInstance)
    {
        modelRenderers.Clear();
        colorProperties.Clear();
        baseColors.Clear();
        hasTintProperty = false;

        Renderer rootRenderer = GetComponent<Renderer>();

        if (modelInstance != null)
        {
            //the placeholder cube would poke through a real building
            if (rootRenderer != null) rootRenderer.enabled = false;
            modelRenderers.AddRange(modelInstance.GetComponentsInChildren<Renderer>(false));
        }
        else if (rootRenderer != null)
        {
            modelRenderers.Add(rootRenderer);
        }

        foreach (Renderer renderer in modelRenderers)
        {
            string colorProperty = null;
            Color baseColor = Color.white;

            if (renderer != null && renderer.sharedMaterial != null)
            {
                Material sharedMaterial = renderer.sharedMaterial;

                if (sharedMaterial.HasProperty("_BaseColor"))
                {
                    colorProperty = "_BaseColor";
                }
                else if (sharedMaterial.HasProperty("_Color"))
                {
                    colorProperty = "_Color";
                }

                if (colorProperty != null) baseColor = sharedMaterial.GetColor(colorProperty);
            }

            colorProperties.Add(colorProperty);
            baseColors.Add(baseColor);
            if (colorProperty != null) hasTintProperty = true;
        }
    }

    private void StartSpawnScale()
    {
        if (scaleRoutine != null)
        {
            StopCoroutine(scaleRoutine);
            scaleRoutine = null;
        }

        //non-positive duration means the house appears at full size; dividing by it would be undefined
        if (spawnScaleSeconds <= 0f)
        {
            transform.localScale = originalScale;
            return;
        }

        transform.localScale = Vector3.zero;
        scaleRoutine = StartCoroutine(ScaleInRoutine());
    }

    private IEnumerator ScaleInRoutine()
    {
        float elapsed = 0f;

        while (elapsed < spawnScaleSeconds)
        {
            yield return null;
            //unscaled so a paused frame cannot strand the house at zero scale
            elapsed += Time.unscaledDeltaTime;

            float factor = Mathf.Clamp01(elapsed / spawnScaleSeconds);
            transform.localScale = originalScale * factor;
        }

        //final frame snaps to the captured scale so float drift never accumulates
        transform.localScale = originalScale;
        scaleRoutine = null;
    }

    public bool ContainsCell(Vector2Int cell)
    {
        return HouseFootprint.Contains(Footprint, cell);
    }

    public void ApplyConnectionVisual(bool connected)
    {
        if (!hasTintProperty) return;

        for (int i = 0; i < modelRenderers.Count; i++)
        {
            Renderer renderer = modelRenderers[i];
            if (renderer == null) continue;

            string colorProperty = colorProperties[i];
            if (string.IsNullOrEmpty(colorProperty)) continue;

            if (connected)
            {
                //clearing the block hands the renderer back its plain material colour
                renderer.SetPropertyBlock(null);
                continue;
            }

            //one block reused across renderers: SetPropertyBlock copies the values,
            //so the block itself never has to be kept per renderer
            if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(propertyBlock);

            float darkness = Mathf.Clamp01(unconnectedDarkness);
            Color baseColor = baseColors[i];
            Color tint = new(baseColor.r * darkness, baseColor.g * darkness,
                baseColor.b * darkness, baseColor.a);

            propertyBlock.SetColor(colorProperty, tint);
            renderer.SetPropertyBlock(propertyBlock);
        }
    }

    private static Vector2Int FindAnchorCell(Vector2Int[] cells)
    {
        if (cells == null || cells.Length == 0) return Vector2Int.zero;

        Vector2Int anchor = cells[0];

        foreach (Vector2Int cell in cells)
        {
            if (cell.x < anchor.x) anchor.x = cell.x;
            if (cell.y < anchor.y) anchor.y = cell.y;
        }

        return anchor;
    }

    private static int ColumnCount(Vector2Int[] cells)
    {
        if (cells == null || cells.Length == 0) return 1;

        int min = int.MaxValue;
        int max = int.MinValue;

        foreach (Vector2Int cell in cells)
        {
            if (cell.x < min) min = cell.x;
            if (cell.x > max) max = cell.x;
        }

        return max - min + 1;
    }

    private static int RowCount(Vector2Int[] cells)
    {
        if (cells == null || cells.Length == 0) return 1;

        int min = int.MaxValue;
        int max = int.MinValue;

        foreach (Vector2Int cell in cells)
        {
            if (cell.y < min) min = cell.y;
            if (cell.y > max) max = cell.y;
        }

        return max - min + 1;
    }

    //the spawn coroutine and the tint block both belong to this object, so nothing
    //is left pointing at a destroyed house
    private void OnDestroy()
    {
        if (scaleRoutine != null)
        {
            StopCoroutine(scaleRoutine);
            scaleRoutine = null;
        }

        propertyBlock = null;
        modelRenderers.Clear();
        colorProperties.Clear();
        baseColors.Clear();
    }
}
