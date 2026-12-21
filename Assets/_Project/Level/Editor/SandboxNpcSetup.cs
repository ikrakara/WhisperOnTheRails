using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using WhisperOnTheRails.AI;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Data;
using WhisperOnTheRails.DebugTools;

namespace WhisperOnTheRails.Level
{
    // Editor tool: adds Mino with its markers and bush, RecipientDummies for the other stations,
    // the F1 AI overlay and the test runner to Sandbox_Sema. Adds only missing parts; Ctrl+Z undoes it.
    public static class SandboxNpcSetup
    {
        private const string SceneName = "Sandbox_Sema";

        [MenuItem("Tools/WhisperOnTheRails/NPC/Setup Sandbox NPCs")]
        private static void Run()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.name != SceneName)
            {
                Debug.LogError("Open " + SceneName + " first. This tool never edits other scenes.");
                return;
            }

            GridBuilder grid = Object.FindFirstObjectByType<GridBuilder>();
            Tilemap obstacles = FindTilemap("Obstacles");
            if (grid == null || obstacles == null)
            {
                Debug.LogError("Sandbox needs a GridBuilder and an Obstacles tilemap.");
                return;
            }

            grid.Build();
            Undo.SetCurrentGroupName("Setup Sandbox NPCs");
            int undoGroup = Undo.GetCurrentGroup();

            // Every StationZone in L1_Rails holds a StationId; the rightmost one gets Mino.
            List<MonoBehaviour> zones = FindStationZones();
            if (zones.Count == 0)
            {
                Debug.LogError("No StationZone found. Is L1_Rails in the scene?");
                return;
            }
            zones.Sort((a, b) => b.transform.position.x.CompareTo(a.transform.position.x));

            // Each part is added only if it is missing, so running the tool again is safe.
            if (Object.FindFirstObjectByType<ShyNPC>() == null)
                CreateMino(zones[0], grid, obstacles);
            for (int i = 1; i < zones.Count; i++)
                if (!HasRecipientDummy(GetStationId(zones[i])))
                    CreateRecipientDummy(zones[i]);

            CreateOverlay();
            CreateTestRunner();
            WidenCamera();

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Sandbox NPC setup done. Run GridBuilder > Validate, save the scene, then press Play and T to run the tests.");
        }

        private static void CreateMino(MonoBehaviour zone, GridBuilder grid, Tilemap obstacles)
        {
            StationId station = GetStationId(zone);
            Vector3Int railCell = grid.WorldToCell(zone.transform.position);

            // The station sits on the right rail, so the room is to the left (-x).
            Vector3Int approachCell = FirstWalkable(grid, railCell, Vector3Int.left, 4);
            Vector3Int waitCell = NearestWalkable(grid, approachCell + Vector3Int.left * 3, 3);

            // Hide spot two cells above or below the wait point, with a one-cell bush behind it.
            Vector3Int hideCell = waitCell + Vector3Int.up * 2;
            Vector3Int bushCell = hideCell + Vector3Int.up;
            if (!grid.IsWalkable(hideCell) || !grid.IsWalkable(bushCell))
            {
                hideCell = waitCell + Vector3Int.down * 2;
                bushCell = hideCell + Vector3Int.down;
            }

            Tile bushTile = AssetDatabase.LoadAssetAtPath<Tile>("Assets/_Project/Art/Tiles/Grey_Tile.asset");
            Undo.RecordObject(obstacles, "Paint bush");
            obstacles.SetTile(bushCell, bushTile);

            GameObject markers = NewObject("Mino_Markers", null, Vector3.zero);
            Transform waitPoint = NewObject("WaitPoint", markers.transform, grid.CellToWorld(waitCell)).transform;
            ApproachPoint approach = NewObject("ApproachPoint", markers.transform, grid.CellToWorld(approachCell)).AddComponent<ApproachPoint>();
            HidePoint hide = NewObject("HidePoint", markers.transform, grid.CellToWorld(hideCell)).AddComponent<HidePoint>();

            GameObject mino = NewObject("Mino", null, waitPoint.position);
            mino.layer = LayerMask.NameToLayer("NPC");
            SpriteRenderer sprite = mino.AddComponent<SpriteRenderer>();
            sprite.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Tiles/Grey_Square.png");
            sprite.color = new Color(0.55f, 0.85f, 0.55f);
            sprite.sortingLayerName = "Characters";
            mino.transform.localScale = Vector3.one * 0.7f;

            mino.AddComponent<NPCMover>();
            NPCPerception perception = mino.AddComponent<NPCPerception>();
            SetFields(perception,
                ("anchor", FindAsset<TrainAnchor>("TrainAnchor")));
            SetMask(perception, "sightMask", LayerMask.GetMask("Obstacle", "Train"));

            ShyNPC shy = mino.AddComponent<ShyNPC>();
            SetFields(shy,
                ("data", FindAsset<NPCData>("Mino_NPCData")),
                ("grid", grid),
                ("debugRegistry", FindAsset<NpcDebugRegistry>("NpcDebugRegistry")),
                ("stationId", station),
                ("waitPoint", waitPoint),
                ("approachPoint", approach),
                ("onHorn", FindAsset<VoidEventChannel>("OnHorn")));
            SetArray(shy, "hidePoints", hide);

            AddMarkers(grid, waitPoint, approach.transform, hide.transform);

            // Q on TrainDummy "stops at" its test station, so point it at Mino's station.
            TrainDummy trainDummy = Object.FindFirstObjectByType<TrainDummy>();
            if (trainDummy != null)
                SetFields(trainDummy, ("testStation", station));
        }

        private static void CreateRecipientDummy(MonoBehaviour zone)
        {
            GameObject go = NewObject("RecipientDummy_" + GetStationId(zone).name, null, zone.transform.position);
            RecipientDummy dummy = go.AddComponent<RecipientDummy>();
            SetFields(dummy, ("station", GetStationId(zone)));
        }

        private static bool HasRecipientDummy(StationId station)
        {
            foreach (RecipientDummy dummy in Object.FindObjectsByType<RecipientDummy>(FindObjectsSortMode.None))
                if (GetStationId(dummy) == station)
                    return true;
            return false;
        }

        private static void CreateTestRunner()
        {
            if (Object.FindFirstObjectByType<SandboxTestRunner>() != null)
                return;

            TrainDummy trainDummy = Object.FindFirstObjectByType<TrainDummy>();
            SandboxTestRunner runner = NewObject("TestRunner", null, Vector3.zero).AddComponent<SandboxTestRunner>();
            SetFields(runner,
                ("mino", Object.FindFirstObjectByType<ShyNPC>()),
                ("hazel", Object.FindFirstObjectByType<EnemyNPC>()),
                ("trainDummy", trainDummy),
                ("train", trainDummy != null ? trainDummy.GetComponent<TrainRuntimeState>() : null),
                ("onHorn", FindAsset<VoidEventChannel>("OnHorn")));
        }

        private static void CreateOverlay()
        {
            if (Object.FindFirstObjectByType<AIDebugOverlay>() != null)
                return;

            GameObject canvasGo = NewObject("OverlayCanvas", null, Vector3.zero);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();

            GameObject textGo = NewObject("TrainLine", canvasGo.transform, Vector3.zero);
            TextMeshProUGUI text = textGo.AddComponent<TextMeshProUGUI>();
            text.fontSize = 20;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(16f, -16f);
            rect.sizeDelta = new Vector2(700f, 60f);

            AIDebugOverlay overlay = NewObject("AIDebugOverlay", null, Vector3.zero).AddComponent<AIDebugOverlay>();
            SetFields(overlay,
                ("registry", FindAsset<NpcDebugRegistry>("NpcDebugRegistry")),
                ("anchor", FindAsset<TrainAnchor>("TrainAnchor")),
                ("lineMaterial", FindAsset<Material>("Sprite-Unlit-Default")),
                ("trainLine", text));
            SerializedObject so = new SerializedObject(overlay);
            so.FindProperty("visibleOnStart").boolValue = true;
            so.ApplyModifiedProperties();
        }

        private static void WidenCamera()
        {
            Camera cam = Camera.main;
            if (cam == null || cam.orthographicSize >= 8f)
                return;
            Undo.RecordObject(cam, "Widen camera");
            cam.orthographicSize = 8f;
        }

        // ---------- helpers ----------

        internal static GameObject NewObject(string name, Transform parent, Vector3 position)
        {
            GameObject go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            if (parent != null)
                go.transform.SetParent(parent, false);
            go.transform.position = position;
            return go;
        }

        internal static Vector3Int FirstWalkable(GridBuilder grid, Vector3Int from, Vector3Int step, int maxSteps)
        {
            for (int i = 1; i <= maxSteps; i++)
            {
                Vector3Int cell = from + step * i;
                if (grid.IsWalkable(cell))
                    return cell;
            }
            return from + step;
        }

        // Searches outward ring by ring for the closest walkable cell.
        internal static Vector3Int NearestWalkable(GridBuilder grid, Vector3Int center, int radius)
        {
            for (int r = 0; r <= radius; r++)
                for (int dx = -r; dx <= r; dx++)
                    for (int dy = -r; dy <= r; dy++)
                    {
                        Vector3Int cell = center + new Vector3Int(dx, dy, 0);
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) == r && grid.IsWalkable(cell))
                            return cell;
                    }
            return center;
        }

        internal static List<MonoBehaviour> FindStationZones()
        {
            List<MonoBehaviour> zones = new List<MonoBehaviour>();
            foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (mb.GetType().Name == "StationZone" && GetStationId(mb) != null)
                    zones.Add(mb);
            return zones;
        }

        // Reads the StationId reference from a StationZone without depending on its field name.
        internal static StationId GetStationId(MonoBehaviour zone)
        {
            SerializedProperty prop = new SerializedObject(zone).GetIterator();
            while (prop.NextVisible(true))
                if (prop.propertyType == SerializedPropertyType.ObjectReference && prop.objectReferenceValue is StationId id)
                    return id;
            return null;
        }

        internal static Tilemap FindTilemap(string name)
        {
            foreach (Tilemap map in Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
                if (map.name == name)
                    return map;
            return null;
        }

        internal static T FindAsset<T>(string name) where T : Object
        {
            foreach (string guid in AssetDatabase.FindAssets(name + " t:" + typeof(T).Name))
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && asset.name == name)
                    return asset;
            }
            Debug.LogWarning("Asset not found: " + name);
            return null;
        }

        internal static void SetFields(Object target, params (string field, Object value)[] fields)
        {
            SerializedObject so = new SerializedObject(target);
            foreach ((string field, Object value) in fields)
            {
                SerializedProperty prop = so.FindProperty(field);
                if (prop == null)
                    Debug.LogWarning(target.GetType().Name + " has no field '" + field + "'.", target);
                else
                    prop.objectReferenceValue = value;
            }
            so.ApplyModifiedProperties();
        }

        internal static void SetMask(Object target, string field, int mask)
        {
            SerializedObject so = new SerializedObject(target);
            so.FindProperty(field).intValue = mask;
            so.ApplyModifiedProperties();
        }

        internal static void SetArray(Object target, string field, params Object[] values)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty array = so.FindProperty(field);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedProperties();
        }

        // Appends new markers to GridBuilder's Validate list, keeping the existing ones.
        internal static void AddMarkers(GridBuilder grid, params Transform[] newMarkers)
        {
            SerializedObject so = new SerializedObject(grid);
            SerializedProperty array = so.FindProperty("markers");
            foreach (Transform marker in newMarkers)
            {
                array.arraySize++;
                array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = marker;
            }
            so.ApplyModifiedProperties();
        }
    }
}
