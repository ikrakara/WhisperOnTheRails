using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WhisperOnTheRails.AI;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Data;

namespace WhisperOnTheRails.Level
{
    // Editor tools for the contract-v4 noise AI.
    // Setup Noise Sandbox: in Sandbox_Sema wires OnNoise to every NPC, the test player and the test runner,
    //   and adds the owl (with its NPCData) if it is missing. Running it again is safe.
    // Wire Noise In Open Scene: only sets OnNoise on every NPCPerception of the open scene (for L1/L2).
    // Setup Letter Theft In Open Scene: letter icon + channels for every Hazel and a trigger on her burrow.
    public static class NoiseSandboxSetup
    {
        private const string SceneName = "Sandbox_Sema";
        private const string OwlDataPath = "Assets/_Project/Data/NPC/Owl_NPCData.asset";
        private const string OwlArt = "Assets/_Project/Art/Characters/Owl/";

        [MenuItem("Tools/WhisperOnTheRails/NPC/Setup Noise Sandbox")]
        private static void SetupSandbox()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.name != SceneName)
            {
                Debug.LogError("Open " + SceneName + " first. This tool never edits other scenes.");
                return;
            }

            NoiseEventChannel onNoise = FindAsset<NoiseEventChannel>("OnNoise");
            GridBuilder grid = Object.FindFirstObjectByType<GridBuilder>();
            if (onNoise == null || grid == null)
            {
                Debug.LogError("Need the OnNoise asset (Core/Events) and a GridBuilder in the scene.");
                return;
            }

            grid.Build();
            int wired = WireNoise(onNoise);

            TrainDummy dummy = Object.FindFirstObjectByType<TrainDummy>();
            if (dummy != null)
                SetFields(dummy, ("onNoise", onNoise));

            OwlNPC owl = Object.FindFirstObjectByType<OwlNPC>();
            if (owl == null)
                owl = CreateOwl(grid, onNoise);

            SandboxTestRunner runner = Object.FindFirstObjectByType<SandboxTestRunner>();
            if (runner != null)
                SetFields(runner, ("onNoise", onNoise), ("owl", owl));
            else
                Debug.LogWarning("No SandboxTestRunner in the scene; run NPC > Setup Sandbox NPCs first.");

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Noise sandbox ready: " + wired + " NPCPerception wired, owl " + (owl != null ? "ok" : "missing") +
                      ". Save the scene, press Play, then T for the tests (WASD moves, V whispers).");
        }

        [MenuItem("Tools/WhisperOnTheRails/NPC/Wire Noise In Open Scene")]
        private static void WireOpenScene()
        {
            NoiseEventChannel onNoise = FindAsset<NoiseEventChannel>("OnNoise");
            if (onNoise == null)
            {
                Debug.LogError("OnNoise asset not found (Core/Events/OnNoise.asset).");
                return;
            }

            int wired = WireNoise(onNoise);
            foreach (OwlNPC owl in Object.FindObjectsByType<OwlNPC>(FindObjectsSortMode.None))
                SetFields(owl, ("onNoise", onNoise));

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("OnNoise set on " + wired + " NPCPerception. NPCs now hear noise events only. Save the scene.");
        }

        // For every Hazel in the open scene: a hidden letter icon over her head, the OnLetterStolen channel,
        // and a trigger on her burrow (with OnLetterReturned) so the player can take letters back.
        [MenuItem("Tools/WhisperOnTheRails/NPC/Setup Letter Theft In Open Scene")]
        private static void SetupLetterTheft()
        {
            VoidEventChannel stolen = FindOptional<VoidEventChannel>("OnLetterStolen");
            VoidEventChannel returned = FindOptional<VoidEventChannel>("OnLetterReturned");
            Sprite letter = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Proto/Sprites/bubble_letter.png");
            int count = 0;

            foreach (EnemyNPC hazel in Object.FindObjectsByType<EnemyNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Transform iconTf = hazel.transform.Find("LetterIcon");
                if (iconTf == null)
                {
                    GameObject iconGo = new GameObject("LetterIcon");
                    Undo.RegisterCreatedObjectUndo(iconGo, "Create LetterIcon");
                    iconGo.transform.SetParent(hazel.transform, false);
                    iconGo.transform.localPosition = new Vector3(0f, 0.7f, 0f);
                    iconGo.transform.localScale = Vector3.one * 0.6f;
                    SpriteRenderer sr = iconGo.AddComponent<SpriteRenderer>();
                    sr.sprite = letter;
                    sr.sortingLayerName = "Characters";
                    sr.sortingOrder = 20;
                    sr.enabled = false;
                    iconTf = iconGo.transform;
                }

                SetFields(hazel, ("onLetterStolen", stolen), ("letterIcon", iconTf.GetComponent<SpriteRenderer>()));

                Burrow burrow = hazel.HomeBurrow;
                if (burrow != null)
                {
                    CircleCollider2D trigger = burrow.GetComponent<CircleCollider2D>();
                    if (trigger == null)
                        trigger = Undo.AddComponent<CircleCollider2D>(burrow.gameObject);
                    trigger.isTrigger = true;
                    trigger.radius = 0.6f;
                    SetFields(burrow, ("onLetterReturned", returned));
                }
                count++;
            }

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("Letter theft set up on " + count + " Hazel(s)" +
                      (stolen == null || returned == null ? ". OnLetterStolen/OnLetterReturned assets not found yet; run again once they exist." : ".") +
                      " Save the scene.");
        }

        private static T FindOptional<T>(string name) where T : Object
        {
            foreach (string guid in AssetDatabase.FindAssets(name + " t:" + typeof(T).Name))
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && asset.name == name)
                    return asset;
            }
            return null;
        }

        private static int WireNoise(NoiseEventChannel onNoise)
        {
            NPCPerception[] all = Object.FindObjectsByType<NPCPerception>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (NPCPerception perception in all)
                SetFields(perception, ("onNoise", onNoise));
            return all.Length;
        }

        private static OwlNPC CreateOwl(GridBuilder grid, NoiseEventChannel onNoise)
        {
            // The owl sits by Hazel's second waypoint (on her route), at least 6 cells from Mino.
            EnemyNPC hazel = Object.FindFirstObjectByType<EnemyNPC>();
            ShyNPC mino = Object.FindFirstObjectByType<ShyNPC>();
            Vector3 start = Vector3.zero;
            if (hazel != null)
            {
                SerializedProperty points = new SerializedObject(hazel).FindProperty("patrolWaypoints");
                if (points != null && points.arraySize > 0)
                {
                    Object wp = points.GetArrayElementAtIndex(Mathf.Min(1, points.arraySize - 1)).objectReferenceValue;
                    if (wp is Transform t)
                        start = t.position;
                }
            }

            Vector3Int cell = FindOwlCell(grid, grid.WorldToCell(start + Vector3.up * 2f), mino);

            GameObject go = new GameObject("Owl");
            Undo.RegisterCreatedObjectUndo(go, "Create Owl");
            go.transform.position = grid.CellToWorld(cell);
            go.transform.localScale = Vector3.one * 1.5f;
            go.layer = LayerMask.NameToLayer("NPC");

            Sprite[] sleep = Frames("owl_sleep");
            SpriteRenderer body = go.AddComponent<SpriteRenderer>();
            body.sprite = sleep.Length > 0 ? sleep[0] : null;
            body.sortingLayerName = "Characters";

            NPCPerception perception = go.AddComponent<NPCPerception>();
            SetFields(perception, ("anchor", FindAsset<TrainAnchor>("TrainAnchor")), ("onNoise", onNoise));
            SerializedObject so = new SerializedObject(perception);
            so.FindProperty("sightMask").intValue = LayerMask.GetMask("Obstacle", "Train");
            so.ApplyModifiedProperties();

            OwlNPC owl = go.AddComponent<OwlNPC>();
            SetFields(owl,
                ("data", OwlData()),
                ("perception", perception),
                ("debugRegistry", FindAsset<NpcDebugRegistry>("NpcDebugRegistry")),
                ("onNoise", onNoise),
                ("body", body));
            SetArray(owl, "sleepFrames", sleep);
            SetArray(owl, "awakeFrames", Frames("owl_awake"));
            SetArray(owl, "alarmFrames", Frames("owl_alarm"));
            return owl;
        }

        private static Vector3Int FindOwlCell(GridBuilder grid, Vector3Int center, ShyNPC mino)
        {
            for (int r = 0; r <= 8; r++)
                for (int dx = -r; dx <= r; dx++)
                    for (int dy = -r; dy <= r; dy++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r)
                            continue;
                        Vector3Int cell = center + new Vector3Int(dx, dy, 0);
                        bool farFromMino = mino == null || Vector3.Distance(grid.CellToWorld(cell), mino.transform.position) >= 6f;
                        if (grid.IsWalkable(cell) && farFromMino)
                            return cell;
                    }
            return center;
        }

        private static NPCData OwlData()
        {
            NPCData data = AssetDatabase.LoadAssetAtPath<NPCData>(OwlDataPath);
            if (data != null)
                return data;

            data = ScriptableObject.CreateInstance<NPCData>();
            data.displayName = "Owl";
            data.moveSpeed = 0f;
            data.sightRange = 4f;
            AssetDatabase.CreateAsset(data, OwlDataPath);
            AssetDatabase.SaveAssets();
            return data;
        }

        private static Sprite[] Frames(string prefix)
        {
            Sprite one = AssetDatabase.LoadAssetAtPath<Sprite>(OwlArt + prefix + "_1.png");
            Sprite two = AssetDatabase.LoadAssetAtPath<Sprite>(OwlArt + prefix + "_2.png");
            if (one == null || two == null)
                Debug.LogWarning("Owl frames missing: " + OwlArt + prefix + "_1/_2.png");
            return one != null && two != null ? new[] { one, two } : one != null ? new[] { one } : new Sprite[0];
        }

        private static T FindAsset<T>(string name) where T : Object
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

        private static void SetFields(Object target, params (string field, Object value)[] fields)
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

        private static void SetArray(Object target, string field, Object[] values)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty array = so.FindProperty(field);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedProperties();
        }
    }
}
