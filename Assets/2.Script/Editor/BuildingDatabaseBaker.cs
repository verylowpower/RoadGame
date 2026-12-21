#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

//bakes the house model bounds into the JSON the runtime reads. Every prefab under a
//Resources folder is measured at identity pose, because the prefab pivot of a
//Bricktown building is not at its base centre and the game has to place the visual
//from bounds, not from the pivot.

public class BuildingDatabaseBaker : EditorWindow
{
    [SerializeField] private List<string> sourceFolders = new()
    {
        "Assets/4.Resources/Model/Bricktown/prefabs/Buildings"
    };

    //the scale the game applies to every house model, matched by HouseModelDatabase
    //so the baked cell counts and the placed model agree
    [SerializeField] private float modelScale = 0.2f;

    private const string OutputPath = "Assets/5.Database/Resources/HouseDatabase.json";
    private const string ResourcesMarker = "/Resources/";

    [MenuItem("Tools/Bake House Database")]
    private static void OpenWindow()
    {
        BuildingDatabaseBaker window = GetWindow<BuildingDatabaseBaker>("Bake House Database");
        window.minSize = new Vector2(420f, 180f);
    }

    //edited in the window rather than the inspector because this class is a tool, not a
    //scene object; fields are only kept by the open window instance
    private void OnGUI()
    {
        EditorGUILayout.LabelField("Source Folders", EditorStyles.boldLabel);

        for (int i = 0; i < sourceFolders.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            sourceFolders[i] = EditorGUILayout.TextField("Folder " + i, sourceFolders[i]);

            if (GUILayout.Button("-", GUILayout.Width(24f)))
            {
                sourceFolders.RemoveAt(i);
                EditorGUILayout.EndHorizontal();
                break;
            }

            EditorGUILayout.EndHorizontal();
        }

        if (GUILayout.Button("Add Folder")) sourceFolders.Add(string.Empty);

        EditorGUILayout.Space();

        modelScale = EditorGUILayout.FloatField("Model Scale", modelScale);

        EditorGUILayout.Space();

        if (GUILayout.Button("Bake House Database", GUILayout.Height(30f))) Bake();
    }

    private void Bake()
    {
        List<string> prefabPaths = CollectPrefabPaths();

        if (prefabPaths.Count == 0)
        {
            Debug.LogWarning("Bake House Database: no prefab found under the configured Resources folders.", this);
            return;
        }

        HouseDatabaseFile file = new()
        {
            version = 1,
            entries = new List<HouseModelEntry>()
        };

        foreach (string path in prefabPaths)
        {
            HouseModelEntry entry = Measure(path);

            //an entry without a Resources path cannot be loaded at runtime, and one
            //without geometry would claim a footprint it does not fill
            if (entry == null) continue;

            file.entries.Add(entry);
        }

        if (file.entries.Count == 0)
        {
            Debug.LogWarning("Bake House Database: every prefab was skipped; nothing written.", this);
            return;
        }

        WriteJson(file);
    }

    private List<string> CollectPrefabPaths()
    {
        List<string> paths = new();

        foreach (string folder in sourceFolders)
        {
            if (string.IsNullOrEmpty(folder)) continue;

            //t:GameObject catches prefabs only; the asset extension check below drops
            //anything that is not a prefab asset
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                if (string.IsNullOrEmpty(path)) continue;
                if (!path.EndsWith(".prefab")) continue;
                if (!path.Contains(ResourcesMarker)) continue;
                if (paths.Contains(path)) continue;

                paths.Add(path);
            }
        }

        paths.Sort();
        return paths;
    }

    private HouseModelEntry Measure(string assetPath)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (source == null) return null;

        //the measurement is done on a throwaway copy: the prefab asset itself is
        //never modified, and the copy is destroyed whatever the measurement finds
        GameObject instance = Instantiate(source);
        instance.transform.position = Vector3.zero;
        instance.transform.rotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;

        //an inactive prefab root would report every child as inactive, so the copy is
        //switched on for the measurement only
        bool wasActive = instance.activeSelf;
        if (!wasActive) instance.SetActive(true);

        Bounds bounds = default;
        bool hasBounds = false;

        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            //inactive or disabled parts are decoration the game never shows, so they
            //must not widen the footprint
            if (renderer == null || !renderer.enabled) continue;
            if (!renderer.gameObject.activeInHierarchy) continue;

            if (!hasBounds) { bounds = renderer.bounds; hasBounds = true; }
            else bounds.Encapsulate(renderer.bounds);
        }

        DestroyImmediate(instance);

        if (!hasBounds || bounds.size.x <= 0f || bounds.size.z <= 0f)
        {
            Debug.LogWarning("Bake House Database: skipped " + assetPath + " (no usable renderer bounds).", this);
            return null;
        }

        string resourcePath = ToResourcePath(assetPath);

        if (resourcePath == null)
        {
            Debug.LogWarning("Bake House Database: skipped " + assetPath + " (not under a Resources folder).", this);
            return null;
        }

        return new HouseModelEntry
        {
            name = Path.GetFileNameWithoutExtension(assetPath),
            resourcePath = resourcePath,
            boundsSize = bounds.size,
            boundsCenter = bounds.center,
            scale = modelScale > 0f ? modelScale : 1f
        };
    }

    //Resources.Load takes the path after the folder name and without the extension
    private static string ToResourcePath(string assetPath)
    {
        int marker = assetPath.IndexOf(ResourcesMarker, System.StringComparison.Ordinal);
        if (marker < 0) return null;

        string relative = assetPath.Substring(marker + ResourcesMarker.Length);
        int dot = relative.LastIndexOf('.');

        return dot > 0 ? relative.Substring(0, dot) : relative;
    }

    private void WriteJson(HouseDatabaseFile file)
    {
        string directory = Path.GetDirectoryName(OutputPath);

        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            Directory.CreateDirectory(directory);

        File.WriteAllText(OutputPath, JsonUtility.ToJson(file, true));

        //the file sits inside Assets, so the database has to be reimported before
        //Resources.Load can see it in the same Editor session
        AssetDatabase.ImportAsset(OutputPath);

        Debug.Log("Bake House Database: wrote " + file.entries.Count + " entries to " + OutputPath, this);
    }
}
#endif
