using System.Collections;
using UnityEngine;

public class RoadTile : MonoBehaviour
{
    public Vector2Int GridPos { get; private set; }

    private MeshRenderer meshRenderer;
    private Material sharedMaterial;
    private string colorProperty;
    private Color baseColor;
    private Material instanceMaterial;
    private Coroutine flashRoutine;

    public void Init(Vector2Int pos)
    {
        GridPos = pos;
        gameObject.name = $"Road_{pos.x}_{pos.y}";
        CacheVisuals();
    }

    //reads the shared material so a tile that is never flashed allocates no clone
    private void CacheVisuals()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer == null || meshRenderer.sharedMaterial == null) return;

        sharedMaterial = meshRenderer.sharedMaterial;

        if (sharedMaterial.HasProperty("_BaseColor"))
        {
            colorProperty = "_BaseColor";
        }
        else if (sharedMaterial.HasProperty("_Color"))
        {
            colorProperty = "_Color";
        }
        else
        {
            colorProperty = null;
            return;
        }

        baseColor = sharedMaterial.GetColor(colorProperty);
    }

    public void Flash(Color color, float seconds)
    {
        if (string.IsNullOrEmpty(colorProperty)) return;

        if (instanceMaterial == null)
        {
            //assigned through sharedMaterial so the material getter never clones behind our back
            instanceMaterial = new Material(sharedMaterial);
            meshRenderer.sharedMaterial = instanceMaterial;
        }

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
        }

        instanceMaterial.SetColor(colorProperty, color);
        flashRoutine = StartCoroutine(RestoreAfterSeconds(seconds));
    }

    private IEnumerator RestoreAfterSeconds(float seconds)
    {
        float elapsed = 0f;

        //yields once before testing so a zero or negative duration still shows the flash for a frame
        do
        {
            yield return null;
            //unscaled so a paused frame cannot leave the tile red indefinitely
            elapsed += Time.unscaledDeltaTime;
        }
        while (elapsed < seconds);

        if (instanceMaterial != null)
        {
            instanceMaterial.SetColor(colorProperty, baseColor);
        }

        flashRoutine = null;
    }

    //the clone is owned by this object, so it has to die with it or every
    //removed or cleared tile leaks one material
    private void OnDestroy()
    {
        if (instanceMaterial != null)
        {
            Destroy(instanceMaterial);
            instanceMaterial = null;
        }
    }
}