using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WhisperOnTheRails.AI;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Data;
using WhisperOnTheRails.Player;

namespace WhisperOnTheRails.Level
{
    // One-click NPC placement for any level scene (L1, L2 ...).
    // Position: the selected object's position, or the centre of the Scene view if nothing is selected.
    // Add Owl Here: an owl with perception, noise and frames, under "NPCs".
    // Add Hazel Here: a Hazel on the AI grid with 4 patrol waypoints, a burrow (letter theft) and 2 flee points.
    // Both use the same object layout as the forest L1 (child "Sprite" with SortByY). Ctrl+Z undoes it.
    public static class NpcPlacementTools
    {
        private const string Art = "Assets/_Project/Art/Characters/";

        [MenuItem("Tools/WhisperOnTheRails/NPC/Add Owl Here")]
        private static void AddOwl()
        {
            Vector3 pos = PlacePosition();
            NoiseEventChannel onNoise = Find<NoiseEventChannel>("OnNoise", true);
            NPCData data = Find<NPCData>("Owl_NPCData", true);
            if (onNoise == null || data == null)
                return;

            Undo.SetCurrentGroupName("Add Owl Here");
            GameObject owlGo = NpcObject(UniqueName("Owl"), pos, Load("Owl/owl_sleep_1"), onNoise, out SpriteRenderer body);

            OwlNPC owl = owlGo.AddComponent<OwlNPC>();
            Set(owl, ("data", data), ("perception", owlGo.GetComponent<NPCPerception>()),
                ("debugRegistry", Find<NpcDebugRegistry>("NpcDebugRegistry", true)),
                ("onNoise", onNoise), ("onOwlAlarm", Find<VoidEventChannel>("OnOwlAlarm", false)), ("body", body));
            SetArray(owl, "sleepFrames", Load("Owl/owl_sleep_1"), Load("Owl/owl_sleep_2"));
            SetArray(owl, "awakeFrames", Load("Owl/owl_awake_1"), Load("Owl/owl_awake_2"));
            SetArray(owl, "alarmFrames", Load("Owl/owl_alarm_1"), Load("Owl/owl_alarm_2"));

            Finish(owlGo, "Owl placed at " + Round(pos) + ". It sleeps until it hears a noise; sight range comes from Owl_NPCData.");
        }

        [MenuItem("Tools/WhisperOnTheRails/NPC/Add Hazel Here")]
        private static void AddHazel()
        {
            GridBuilder grid = Object.FindFirstObjectByType<GridBuilder>();
            NoiseEventChannel onNoise = Find<NoiseEventChannel>("OnNoise", true);
            NPCData data = Find<NPCData>("Hazel_NPCData", true);
            if (grid == null || onNoise == null || data == null)
            {
                if (grid == null)
                    Debug.LogError("Add Hazel Here needs a GridBuilder (AI grid) in the scene.");
                return;
            }

            grid.Build();
            Undo.SetCurrentGroupName("Add Hazel Here");
            Vector3Int center = Nearest(grid, grid.WorldToCell(PlacePosition()), 6);
            string name = UniqueName("Hazel");

            Transform markerRoot = new GameObject(name + "_Markers").transform;
            Undo.RegisterCreatedObjectUndo(markerRoot.gameObject, "Create markers");
            markerRoot.SetParent(NpcsRoot(), false);
            var newMarkers = new List<Transform>();

            // Patrol: a loop of 4 cells around the chosen spot.
            Vector3Int[] loop = { new Vector3Int(-4, 3, 0), new Vector3Int(4, 3, 0), new Vector3Int(4, -3, 0), new Vector3Int(-4, -3, 0) };
            var waypoints = new Object[loop.Length];
            for (int i = 0; i < loop.Length; i++)
            {
                Transform w = Marker("Waypoint_" + (i + 1), markerRoot, grid.CellToWorld(Nearest(grid, center + loop[i], 3)));
                waypoints[i] = w;
                newMarkers.Add(w);
            }

            // Burrow: where stolen letters are kept; a trigger lets the player take them back.
            Burrow burrow = Marker("Burrow", markerRoot, grid.CellToWorld(Nearest(grid, center + new Vector3Int(-7, 0, 0), 4))).gameObject.AddComponent<Burrow>();
            CircleCollider2D trigger = burrow.gameObject.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.6f;
            Set(burrow, ("onLetterReturned", Find<VoidEventChannel>("OnLetterReturned", false)));
            newMarkers.Add(burrow.transform);

            // Flee points: the horn sends Hazel to the one farthest from the player.
            FleePointSet fleeSet = new GameObject("FleePoints").AddComponent<FleePointSet>();
            fleeSet.transform.SetParent(markerRoot, false);
            Vector3Int[] fleeOffsets = { new Vector3Int(8, 6, 0), new Vector3Int(-8, -6, 0) };
            var flee = new Object[fleeOffsets.Length];
            for (int i = 0; i < fleeOffsets.Length; i++)
            {
                FleePoint p = Marker("FleePoint_" + (i + 1), fleeSet.transform, grid.CellToWorld(Nearest(grid, center + fleeOffsets[i], 4))).gameObject.AddComponent<FleePoint>();
                flee[i] = p;
                newMarkers.Add(p.transform);
            }
            SetArray(fleeSet, "points", flee);

            GameObject hazelGo = NpcObject(name, grid.CellToWorld(Nearest(grid, center + loop[0], 3)), Load("Hazel/hazel_walk_1"), onNoise, out SpriteRenderer body);

            // Letter icon over her head (shown while she carries a stolen letter).
            GameObject icon = new GameObject("LetterIcon");
            icon.transform.SetParent(hazelGo.transform, false);
            icon.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            icon.transform.localScale = Vector3.one * 0.6f;
            SpriteRenderer iconSr = icon.AddComponent<SpriteRenderer>();
            iconSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Proto/Sprites/bubble_letter.png");
            iconSr.sortingLayerName = "Characters";
            iconSr.sortingOrder = 20;
            iconSr.enabled = false;

            EnemyNPC enemy = hazelGo.AddComponent<EnemyNPC>();
            Set(enemy, ("data", data), ("grid", grid), ("mover", hazelGo.GetComponent<NPCMover>()),
                ("perception", hazelGo.GetComponent<NPCPerception>()),
                ("debugRegistry", Find<NpcDebugRegistry>("NpcDebugRegistry", true)),
                ("spriteRoot", body.transform), ("burrow", burrow), ("fleePointSet", fleeSet),
                ("onHorn", Find<VoidEventChannel>("OnHorn", true)),
                ("onNpcAttackStarted", Find<VoidEventChannel>("OnNpcAttackStarted", true)),
                ("onLetterStolen", Find<VoidEventChannel>("OnLetterStolen", false)), ("letterIcon", iconSr));
            SetArray(enemy, "patrolWaypoints", waypoints);

            SpriteFrameAnimator anim = hazelGo.AddComponent<SpriteFrameAnimator>();
            Set(anim, ("body", body), ("npc", enemy));
            SetArray(anim, "walkFrames", Load("Hazel/hazel_walk_1"), Load("Hazel/hazel_walk_2"));
            SetArray(anim, "attackFrames", Load("Hazel/hazel_attack_1"), Load("Hazel/hazel_attack_2"));
            SerializedObject so = new SerializedObject(anim);
            so.FindProperty("walkFps").floatValue = 7f;
            so.ApplyModifiedProperties();

            AppendMarkers(grid, newMarkers);
            Finish(hazelGo, name + " placed near " + Round(PlacePosition()) +
                ". Move her Waypoint_1-4, Burrow and FleePoints if you like, then run GridBuilder > Validate.");
        }

        // ---------- helpers ----------

        private static Vector3 PlacePosition()
        {
            if (Selection.activeTransform != null)
                return Selection.activeTransform.position;
            SceneView view = SceneView.lastActiveSceneView;
            Vector3 p = view != null ? view.pivot : Vector3.zero;
            p.z = 0f;
            return p;
        }

        // Same layout as the forest L1: root on the NPC layer, sprite on a child with SortByY.
        private static GameObject NpcObject(string name, Vector3 position, Sprite sprite, NoiseEventChannel onNoise, out SpriteRenderer body)
        {
            GameObject go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(NpcsRoot(), false);
            go.transform.position = position;
            go.layer = LayerMask.NameToLayer("NPC");

            GameObject spriteGo = new GameObject("Sprite");
            spriteGo.transform.SetParent(go.transform, false);
            spriteGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            body = spriteGo.AddComponent<SpriteRenderer>();
            body.sprite = sprite;
            body.sortingLayerName = "Characters";
            SortByY sort = spriteGo.AddComponent<SortByY>();
            Set(sort, ("pivot", go.transform));

            go.AddComponent<NPCMover>();
            NPCPerception perception = go.AddComponent<NPCPerception>();
            Set(perception, ("anchor", Find<TrainAnchor>("TrainAnchor", true)), ("onNoise", onNoise));
            SerializedObject so = new SerializedObject(perception);
            so.FindProperty("sightMask").intValue = LayerMask.GetMask("Obstacle", "Train");
            so.ApplyModifiedProperties();
            SpriteFacing facing = go.AddComponent<SpriteFacing>();
            Set(facing, ("target", body));
            return go;
        }

        private static Transform NpcsRoot()
        {
            GameObject root = GameObject.Find("NPCs");
            if (root == null)
            {
                root = new GameObject("NPCs");
                Undo.RegisterCreatedObjectUndo(root, "Create NPCs");
            }
            return root.transform;
        }

        private static Transform Marker(string name, Transform parent, Vector3 position)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.position = position;
            return t;
        }

        private static string UniqueName(string baseName)
        {
            if (GameObject.Find(baseName) == null)
                return baseName;
            int i = 2;
            while (GameObject.Find(baseName + "_" + i) != null)
                i++;
            return baseName + "_" + i;
        }

        private static Vector3Int Nearest(GridBuilder grid, Vector3Int center, int radius)
        {
            for (int r = 0; r <= radius; r++)
                for (int dx = -r; dx <= r; dx++)
                    for (int dy = -r; dy <= r; dy++)
                    {
                        Vector3Int cell = center + new Vector3Int(dx, dy, 0);
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) == r && grid.IsWalkable(cell))
                            return cell;
                    }
            Debug.LogWarning("No walkable cell near " + center + "; using it anyway.");
            return center;
        }

        private static void AppendMarkers(GridBuilder grid, List<Transform> markers)
        {
            SerializedObject so = new SerializedObject(grid);
            SerializedProperty array = so.FindProperty("markers");
            if (array == null)
                return;
            foreach (Transform m in markers)
            {
                array.arraySize++;
                array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = m;
            }
            so.ApplyModifiedProperties();
        }

        private static void Finish(GameObject created, string message)
        {
            Selection.activeGameObject = created;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log(message + " Save the scene.");
        }

        private static T Find<T>(string name, bool required) where T : Object
        {
            foreach (string guid in AssetDatabase.FindAssets(name + " t:" + typeof(T).Name))
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && asset.name == name)
                    return asset;
            }
            if (required)
                Debug.LogError("Asset not found: " + name);
            return null;
        }

        private static Sprite Load(string name)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");
            if (sprite == null)
                Debug.LogWarning("Sprite not found: " + Art + name + ".png");
            return sprite;
        }

        private static void Set(Object target, params (string field, Object value)[] fields)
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

        private static void SetArray(Object target, string field, params Object[] values)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty array = so.FindProperty(field);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedProperties();
        }

        private static string Round(Vector3 p) => "(" + p.x.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + ", " +
                                                    p.y.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + ")";
    }
}
