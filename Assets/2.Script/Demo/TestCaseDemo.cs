#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

//one-button scenario runner for the road network: reads TestCases.json, wipes the
//board, rebuilds one case from scratch and replays its timed actions, so the same
//behaviour can be eyeballed after every change instead of clicked together by hand
[DefaultExecutionOrder(1000)]
public class TestCaseDemo : MonoBehaviour
{
    private const int NoScenario = -2;
    private const int ResetSettleFrames = 2;
    private const float CountRefreshSeconds = 0.25f;
    private const float PanelWidth = 380f;

    private enum DemoPhase
    {
        Idle,
        Resetting,
        Running,
        Finished
    }

    [Serializable]
    public class TestCaseFile
    {
        public int version;
        public List<TestCaseDef> testCases;
    }

    [Serializable]
    public class TestCaseDef
    {
        public string id;
        public string name;
        public string description;
        public string expect;
        public float durationSeconds;
        public List<HouseDef> houses;
        public List<CellDef> roads;
        public List<ActionDef> actions;
        public List<string> nullReferences;
    }

    [Serializable]
    public class HouseDef
    {
        public int x;
        public int y;
        public bool isConnected;
        public bool hasSpawnedSuccessor;
    }

    [Serializable]
    public class CellDef
    {
        public int x;
        public int y;
    }

    [Serializable]
    public class ActionDef
    {
        public float at;
        public string action;
        public List<CellDef> cells;
    }

    //an error string means the case cannot be run; null means it can
    private class CaseEntry
    {
        public TestCaseDef def;
        public string label;
        public string error;
        public bool IsValid => error == null;
    }

    private GridManager gridManager;
    private HouseSpawner houseSpawner;
    private RoadBuilder roadBuilder;
    private PathFinder pathFinder;
    private TrafficManager trafficManager;
    private GameController gameController;

    private readonly List<CaseEntry> cases = new();
    private readonly Dictionary<FieldInfo, object> nullBackup = new();
    private readonly Dictionary<FieldInfo, Component> nullOwner = new();
    private readonly List<string> warnings = new();

    private string loadError;
    private string missingComponents;
    private DemoPhase phase = DemoPhase.Idle;
    private int pendingScenario = NoScenario;
    private int currentScenario = NoScenario;
    private int nextAction;
    private int skippedCells;
    private int resetFrame;
    private float startTime;
    private float nextCountTime;
    private int cachedVehicles;
    private int cachedRoads;
    private Vector2 scroll;
    private bool pointerOverPanel;

    private bool ComponentsReady => missingComponents == null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindAnyObjectByType<TestCaseDemo>() != null) return;

        //nothing in the scene file references the demo and the scene is not ours to
        //edit, so it has to put itself in the scene
        GameObject host = new GameObject("TestCaseDemo");
        host.AddComponent<TestCaseDemo>();
    }

    private void Awake()
    {
        gridManager = FindAnyObjectByType<GridManager>();
        houseSpawner = FindAnyObjectByType<HouseSpawner>();
        roadBuilder = FindAnyObjectByType<RoadBuilder>();
        pathFinder = FindAnyObjectByType<PathFinder>();
        trafficManager = FindAnyObjectByType<TrafficManager>();
        gameController = FindAnyObjectByType<GameController>();

        missingComponents = BuildMissingComponentList();
        LoadTestCases();
    }

    private void Update()
    {
        RefreshCounts();

        //a case that cannot run must never reset the board: the player keeps
        //whatever they were building when they pressed Play
        if (!ComponentsReady) return;
        if (loadError != null) return;

        //RoadBuilder reads the pointer in its own Update and this panel sits over the
        //board, so while the builder is under demo control a click on a button must
        //not also drop or erase a tile behind it
        if (roadBuilder != null && (phase == DemoPhase.Idle || phase == DemoPhase.Finished))
            roadBuilder.enabled = !pointerOverPanel;

        switch (phase)
        {
            case DemoPhase.Resetting:
                if (Time.frameCount < resetFrame + ResetSettleFrames) break;

                if (pendingScenario < 0)
                {
                    pendingScenario = NoScenario;
                    currentScenario = NoScenario;
                    roadBuilder.enabled = true;
                    phase = DemoPhase.Idle;
                    break;
                }

                BuildScene();
                break;

            case DemoPhase.Running:
                RunActions();

                if (Time.time - startTime >= cases[currentScenario].def.durationSeconds)
                {
                    //a finished run leaves the board as the case left it, so anything
                    //the case nulled has to come back before the player touches it
                    RestoreNulls();
                    phase = DemoPhase.Finished;
                    roadBuilder.enabled = true;
                }

                break;
        }
    }

    private string BuildMissingComponentList()
    {
        List<string> missing = new();

        if (gridManager == null) missing.Add("GridManager");
        if (houseSpawner == null) missing.Add("HouseSpawner");
        if (roadBuilder == null) missing.Add("RoadBuilder");
        if (pathFinder == null) missing.Add("PathFinder");
        if (trafficManager == null) missing.Add("TrafficManager");
        if (gameController == null) missing.Add("GameController");

        return missing.Count == 0 ? null : string.Join(", ", missing);
    }

    private void LoadTestCases()
    {
        TextAsset asset = Resources.Load<TextAsset>("TestCases");
        if (asset == null)
        {
            loadError = "khong tim thay Assets/2.Script/Demo/Resources/TestCases.json";
            return;
        }

        TestCaseFile file;
        try
        {
            file = JsonUtility.FromJson<TestCaseFile>(asset.text);
        }
        catch (ArgumentException)
        {
            loadError = "TestCases.json khong dung dinh dang JSON";
            return;
        }

        if (file == null || file.testCases == null || file.testCases.Count == 0)
        {
            loadError = "TestCases.json khong co test case nao";
            return;
        }

        foreach (TestCaseDef def in file.testCases)
        {
            CaseEntry entry = new() { def = def };
            entry.label = BuildLabel(def);
            entry.error = ValidateCase(def);
            cases.Add(entry);
        }
    }

    private static string BuildLabel(TestCaseDef def)
    {
        if (def == null) return "(case rong)";
        if (!string.IsNullOrEmpty(def.name)) return def.name;
        if (!string.IsNullOrEmpty(def.id)) return def.id;
        return "(case khong ten)";
    }

    //every rule here is about keeping the run reproducible: a case that breaks one
    //of them either cannot build its grid or asserts a vehicle count the game
    //cannot actually produce
    private static string ValidateCase(TestCaseDef def)
    {
        if (def == null) return "case rong";
        if (string.IsNullOrEmpty(def.id)) return "id rong";
        if (string.IsNullOrEmpty(def.name)) return "name rong";
        if (!(def.durationSeconds > 0f)) return "durationSeconds phai > 0";

        List<HouseDef> houses = def.houses ?? new List<HouseDef>();
        if (houses.Count == 0) return "houses rong";

        HashSet<Vector2Int> houseCells = new();

        foreach (HouseDef house in houses)
        {
            if (house == null) return "co house rong";

            Vector2Int cell = new(house.x, house.y);
            if (!houseCells.Add(cell))
                return "trung toa do nha " + Format(cell);
        }

        List<Vector2Int> houseList = new(houseCells);

        for (int i = 0; i < houseList.Count; i++)
        {
            for (int j = i + 1; j < houseList.Count; j++)
            {
                if (Vector2.Distance(houseList[i], houseList[j]) < 2f)
                    return "hai nha qua gan nhau " + Format(houseList[i]);
            }
        }

        HashSet<Vector2Int> roadCells = new();

        foreach (CellDef road in def.roads ?? new List<CellDef>())
        {
            if (road == null) return "co o duong rong";

            Vector2Int cell = new(road.x, road.y);
            if (houseCells.Contains(cell))
                return "o duong trung o nha " + Format(cell);
            if (!roadCells.Add(cell))
                return "trung toa do duong " + Format(cell);
        }

        float latestAt = 0f;

        foreach (ActionDef action in def.actions ?? new List<ActionDef>())
        {
            if (action == null) return "co action rong";
            if (action.action != "placeRoads" && action.action != "removeRoads")
                return "action khong hop le: " + (action.action ?? "(rong)");
            if (action.cells == null || action.cells.Count == 0)
                return "action " + action.action + " khong co o nao";
            if (action.at < 0f) return "action co at < 0";

            foreach (CellDef cell in action.cells)
            {
                if (cell == null) return "action " + action.action + " co o rong";

                Vector2Int cellPos = new(cell.x, cell.y);
                if (houseCells.Contains(cellPos))
                    return "o duong trung o nha " + Format(cellPos);
            }

            if (action.at > latestAt) latestAt = action.at;
        }

        if (latestAt > def.durationSeconds)
            return "action at " + latestAt.ToString("0.0") + " vuot durationSeconds";

        foreach (string reference in def.nullReferences ?? new List<string>())
        {
            if (string.IsNullOrEmpty(reference)) return "nullReferences co chuoi rong";

            int dot = reference.IndexOf('.');
            if (dot <= 0 || dot >= reference.Length - 1)
                return "nullReferences sai dang componentKey.field: " + reference;
        }

        return null;
    }

    private static string Format(Vector2Int cell)
    {
        return "(" + cell.x + "," + cell.y + ")";
    }

    private Component ResolveComponent(string key)
    {
        switch (key)
        {
            case "gridManager": return gridManager;
            case "houseSpawner": return houseSpawner;
            case "roadBuilder": return roadBuilder;
            case "pathFinder": return pathFinder;
            case "trafficManager": return trafficManager;
            case "gameController": return gameController;
            default: return null;
        }
    }

    private void SelectScenario(int index)
    {
        if (!ComponentsReady) return;
        if (loadError != null) return;

        if (index >= cases.Count) return;
        if (index >= 0 && !cases[index].IsValid) return;

        pendingScenario = index;
        phase = DemoPhase.Resetting;
        PerformReset();
    }

    //order matters: bodies first, then houses, then the tiles they sat on, then the
    //grid map that still points at the destroyed objects
    private void PerformReset()
    {
        trafficManager.ClearVehicles();
        houseSpawner.ClearSpawnedHouses();

        foreach (RoadTile tile in FindObjectsByType<RoadTile>(FindObjectsInactive.Include))
        {
            if (tile != null) Destroy(tile.gameObject);
        }

        gridManager.ClearAllCells();
        RestoreNulls();

        roadBuilder.enabled = false;

        nextAction = 0;
        nextCountTime = 0f;
        skippedCells = 0;
        warnings.Clear();

        //Destroy lands at the end of the frame, so the next build waits for the
        //destroyed bodies to be gone instead of talking to them
        resetFrame = Time.frameCount;
    }

    private void BuildScene()
    {
        //the pending index is consumed before anything is built: a throw halfway
        //through would otherwise keep the phase in Resetting and rebuild every frame
        int index = pendingScenario;
        pendingScenario = NoScenario;

        try
        {
            TestCaseDef def = cases[index].def;

            foreach (HouseDef house in def.houses)
            {
                houseSpawner.SpawnHouseAt(new Vector2Int(house.x, house.y), house.isConnected, house.hasSpawnedSuccessor);
            }

            foreach (CellDef road in def.roads ?? new List<CellDef>())
            {
                PlaceRoadIfEmpty(new Vector2Int(road.x, road.y));
            }

            //nulls land after the houses and the seeded roads already exist, so a case
            //with seeded roads can still spawn a body before the field goes null; T12
            //asserts zero vehicles only because its seed list is empty
            ApplyNulls(def);
        }
        catch (Exception error)
        {
            Warning("dung canh loi: " + error.GetType().Name + ": " + error.Message);
            currentScenario = NoScenario;
            phase = DemoPhase.Idle;
            roadBuilder.enabled = true;
            return;
        }

        currentScenario = index;
        nextAction = 0;
        startTime = Time.time;
        phase = DemoPhase.Running;
        roadBuilder.enabled = false;
    }

    private void PlaceRoadIfEmpty(Vector2Int pos)
    {
        //a house or a tile already there wins: overwriting it would leave a house
        //cell marked as road and take the network apart
        if (gridManager.IsCellEmpty(pos))
        {
            roadBuilder.PlaceRoad(pos);
        }
        else
        {
            skippedCells++;
        }
    }

    private void RunActions()
    {
        TestCaseDef def = cases[currentScenario].def;
        List<ActionDef> actions = def.actions ?? new List<ActionDef>();

        bool ranAny = false;

        while (nextAction < actions.Count && Time.time - startTime >= actions[nextAction].at)
        {
            ActionDef action = actions[nextAction];

            foreach (CellDef cell in action.cells)
            {
                Vector2Int pos = new(cell.x, cell.y);

                if (action.action == "placeRoads")
                    PlaceRoadIfEmpty(pos);
                else
                    roadBuilder.RemoveRoad(pos);
            }

            nextAction++;
            ranAny = true;
        }

        //an action just moved vehicles, so the number on screen must not wait out the
        //rest of the refresh interval to show it
        if (ranAny) nextCountTime = 0f;
    }

    private void ApplyNulls(TestCaseDef def)
    {
        foreach (string reference in def.nullReferences ?? new List<string>())
        {
            int dot = reference.IndexOf('.');
            if (dot <= 0 || dot >= reference.Length - 1) continue;

            string componentKey = reference.Substring(0, dot);
            string fieldName = reference.Substring(dot + 1);

            Component owner = ResolveComponent(componentKey);
            if (owner == null)
            {
                Warning("nullReferences: khong co component " + componentKey);
                continue;
            }

            //the fields the game reads are private serialized ones, so non-public
            //instance fields are the search space; a property would not be found
            FieldInfo field = null;
            foreach (FieldInfo candidate in owner.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic))
            {
                if (candidate.Name == fieldName) { field = candidate; break; }
            }

            if (field == null)
            {
                Warning("nullReferences: " + owner.GetType().Name + " khong co field " + fieldName);
                continue;
            }

            //a value-typed field cannot hold null; SetValue would throw
            //ArgumentException and take the whole build down with it
            if (field.FieldType.IsValueType)
            {
                Warning("nullReferences: " + fieldName + " la kieu gia tri, bo qua");
                continue;
            }

            //a field already nulled by an earlier entry keeps its original value:
            //overwriting the backup with null would restore a null permanently
            if (nullBackup.ContainsKey(field)) continue;

            nullBackup[field] = field.GetValue(owner);
            nullOwner[field] = owner;
            field.SetValue(owner, null);
        }
    }

    private void RestoreNulls()
    {
        if (nullBackup.Count == 0) return;

        foreach (KeyValuePair<FieldInfo, object> pair in nullBackup)
        {
            Component owner = nullOwner[pair.Key];

            //a destroyed component cannot take its value back; Unity reports that as
            //a fake null, so this check is not the plain reference check it looks like
            if (owner == null) continue;

            pair.Key.SetValue(owner, pair.Value);
        }

        nullBackup.Clear();
        nullOwner.Clear();
    }

    private void Warning(string message)
    {
        if (!warnings.Contains(message)) warnings.Add(message);
    }

    private void RefreshCounts()
    {
        if (Time.time < nextCountTime) return;

        //rescanning every frame for two full object lists is wasted work; a quarter
        //second is fast enough to read and slow enough to stay cheap
        nextCountTime = Time.time + CountRefreshSeconds;
        cachedVehicles = FindObjectsByType<Vehicle>(FindObjectsInactive.Exclude).Length;
        cachedRoads = FindObjectsByType<RoadTile>(FindObjectsInactive.Exclude).Length;
    }

    private string PhaseLabel()
    {
        switch (phase)
        {
            case DemoPhase.Resetting: return "dang reset";
            case DemoPhase.Running: return "dang chay";
            case DemoPhase.Finished: return "da xong";
            default: return "cho lenh";
        }
    }

    private void DrawCaseButton(int index, bool canRun)
    {
        CaseEntry entry = cases[index];

        bool wasEnabled = GUI.enabled;
        GUI.enabled = canRun && entry.IsValid;

        if (GUILayout.Button(entry.label))
            SelectScenario(index);

        GUI.enabled = wasEnabled;

        if (!entry.IsValid)
            GUILayout.Label("   khong chay duoc: " + entry.error);
    }

    private void DrawStatus()
    {
        GUILayout.Label("Trang thai: " + PhaseLabel());

        if (currentScenario >= 0 && currentScenario < cases.Count)
        {
            TestCaseDef def = cases[currentScenario].def;

            GUILayout.Label("Case: " + def.id);
            GUILayout.Label("Mo ta: " + def.description);
            GUILayout.Label("Ky vong: " + def.expect);

            float elapsed = 0f;
            if (phase == DemoPhase.Running || phase == DemoPhase.Finished)
                elapsed = Mathf.Max(0f, Time.time - startTime);

            GUILayout.Label("Thoi gian: " + elapsed.ToString("0.0") + " / " +
                cases[currentScenario].def.durationSeconds.ToString("0.0") + "s");
        }

        GUILayout.Label("Houses: " + (houseSpawner != null ? houseSpawner.SpawnedHouses.Count : 0));
        GUILayout.Label("Vehicles: " + cachedVehicles);
        GUILayout.Label("Roads: " + cachedRoads);
        GUILayout.Label("O bo qua (khong con trong): " + skippedCells);
        GUILayout.Label("Canh bao: " + (warnings.Count == 0 ? "khong co" : string.Join(" | ", warnings)));
    }

    private void OnGUI()
    {
        float width = Mathf.Min(PanelWidth, Mathf.Max(200f, Screen.width - 20f));
        Rect area = new(10f, 10f, width, Mathf.Max(120f, Screen.height - 20f));
        pointerOverPanel = area.Contains(Event.current.mousePosition);

        GUILayout.BeginArea(area, GUI.skin.box);
        scroll = GUILayout.BeginScrollView(scroll);

        GUILayout.Label("TEST CASE DEMO");

        if (loadError != null)
            GUILayout.Label("LOI JSON: " + loadError);

        if (!ComponentsReady)
            GUILayout.Label("THIEU COMPONENT: " + missingComponents);

        bool canRun = ComponentsReady && loadError == null && cases.Count > 0;

        //without every component a case cannot be built at all, so the list is not
        //drawn instead of offering names that can never run
        if (ComponentsReady)
        {
            for (int i = 0; i < cases.Count; i++)
                DrawCaseButton(i, canRun);

            //the wipe button belongs with the case list: with a component missing
            //there is nothing it could safely clear
            bool wasEnabled = GUI.enabled;
            GUI.enabled = canRun;
            if (GUILayout.Button("Don sach (ve luoi trong)"))
                SelectScenario(-1);
            GUI.enabled = wasEnabled;

            //roads go and the houses stay, so the network can be cleared without re-running a case;
            //Idle and Finished pass since a finished case leaves a board the player may still edit, while Resetting or Running would falsify the running case
            bool wasRoadsEnabled = GUI.enabled;
            GUI.enabled = canRun && (phase == DemoPhase.Idle || phase == DemoPhase.Finished);
            if (GUILayout.Button("Xoa duong (giu nha)"))
            {
                roadBuilder.ClearAllRoads();
                nextCountTime = 0f;
            }
            GUI.enabled = wasRoadsEnabled;
        }

        GUILayout.Space(8f);
        DrawStatus();

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
}
#endif
