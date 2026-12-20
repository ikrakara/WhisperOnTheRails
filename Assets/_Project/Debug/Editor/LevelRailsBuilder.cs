using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Delivery;
using WhisperOnTheRails.Interactables;
using WhisperOnTheRails.Rail;

namespace WhisperOnTheRails.DebugTools
{
    // Editor-only tool: rebuilds L1_Rails and L2_Rails in place (prefab GUIDs stay) with the rough rail layout
    // from the plan: RailPath segments, two-exit junctions (Level 1: 1, Level 2: 2), the Rail tilemap
    // (trigger TilemapCollider2D on the Rail layer, Collider Type = Grid) painted from the same waypoints the train
    // follows, level crossings (RailCrossing tile, no collider), stations, switch barriers, falling branch and acorns.
    // It also moves the temporary recipients in L1/L2 next to the new stations.
    public static class LevelRailsBuilder
    {
        private const string RailsFolder = "Assets/_Project/Rail/Prefabs";
        private const string TilesFolder = "Assets/_Project/Rail/Tiles";
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string PlaceholderSpritePath = TilesFolder + "/rail_placeholder.png";
        private const string UnlitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string TempRecipientsName = "TEMP_RecipientDummies_RemoveWhenWorldIsIn";

        // ---------- Layout data (cell coordinates; a cell's centre is cell + 0.5) ----------

        private class PathDef
        {
            public string Name;
            public Vector2Int[] Cells;     // corners only; segments must be horizontal or vertical
            public string Next;            // following path (no junction)
            public string Junction;        // junction at the last cell
            public float StartDistance;
        }

        private class JunctionDef
        {
            public string Name;
            public string Left;
            public string Right;
            public JunctionExit Default;
        }

        private class ItemDef
        {
            public string Path;
            public Vector2Int Cell;
        }

        private class LevelDef
        {
            public string SceneName;
            public string RailsName;
            public string StartPath;
            public PathDef[] Paths;
            public JunctionDef[] Junctions;
            public Vector2Int[] Stations;
            public ItemDef[] Barriers;
            public Vector2Int[] Branches;
            public Vector2Int[] Acorns;
            public Vector2Int[] Crossings;
        }

        private static Vector2Int C(int x, int y) => new Vector2Int(x, y);

        // Level 1 - Blossom Village: one junction (tutorial, single choice), 3 stations, switch barrier, acorn.
        // Path_A ends at the junction; Left = straight on along the outer loop, Right = turn into the middle line.
        private static readonly LevelDef Level1 = new LevelDef
        {
            SceneName = "L1",
            RailsName = "L1_Rails",
            StartPath = "Path_A",
            Paths = new[]
            {
                new PathDef { Name = "Path_A", Cells = new[] { C(-1, -8), C(-16, -8), C(-16, 5), C(-2, 5) }, Junction = "Junction_1", StartDistance = 3f },
                new PathDef { Name = "Path_B", Cells = new[] { C(-2, 5), C(-1, 5), C(15, 5), C(15, -8), C(-1, -8) }, Next = "Path_A" },
                new PathDef { Name = "Path_C", Cells = new[] { C(-2, 5), C(-1, 5), C(-1, -8) }, Next = "Path_A" }
            },
            Junctions = new[]
            {
                new JunctionDef { Name = "Junction_1", Left = "Path_B", Right = "Path_C", Default = JunctionExit.Left }
            },
            Stations = new[] { C(-16, 0), C(-1, -3), C(15, 0) },
            Barriers = new[] { new ItemDef { Path = "Path_B", Cell = C(8, 5) } },
            Branches = new Vector2Int[0],
            Acorns = new[] { C(-9, -8) },
            Crossings = new[] { C(-16, -4), C(-8, 5), C(-1, 1), C(15, -4), C(7, -8) }
        };

        // Level 2 - Mushroom Forest: two junctions, tighter bends, 4 stations, falling branch, 2 switch barriers, acorn.
        private static readonly LevelDef Level2 = new LevelDef
        {
            SceneName = "L2",
            RailsName = "L2_Rails",
            StartPath = "Path_A",
            Paths = new[]
            {
                new PathDef { Name = "Path_A", Cells = new[] { C(-7, -8), C(-17, -8), C(-17, 6), C(-8, 6) }, Junction = "Junction_1", StartDistance = 3f },
                new PathDef { Name = "Path_B", Cells = new[] { C(-8, 6), C(-7, 6), C(6, 6) }, Junction = "Junction_2" },
                new PathDef { Name = "Path_C", Cells = new[] { C(-8, 6), C(-7, 6), C(-7, -8) }, Next = "Path_A" },
                new PathDef { Name = "Path_D", Cells = new[] { C(6, 6), C(7, 6), C(12, 6), C(12, 2), C(17, 2), C(17, -8), C(7, -8) }, Next = "Path_E" },
                new PathDef { Name = "Path_F", Cells = new[] { C(6, 6), C(7, 6), C(7, -8) }, Next = "Path_E" },
                new PathDef { Name = "Path_E", Cells = new[] { C(7, -8), C(-7, -8) }, Next = "Path_A" }
            },
            Junctions = new[]
            {
                new JunctionDef { Name = "Junction_1", Left = "Path_B", Right = "Path_C", Default = JunctionExit.Left },
                new JunctionDef { Name = "Junction_2", Left = "Path_D", Right = "Path_F", Default = JunctionExit.Left }
            },
            Stations = new[] { C(-17, 1), C(-7, -2), C(7, 1), C(17, -4) },
            Barriers = new[] { new ItemDef { Path = "Path_B", Cell = C(0, 6) }, new ItemDef { Path = "Path_D", Cell = C(17, 0) } },
            Branches = new[] { C(2, -8) },
            Acorns = new[] { C(10, 6) },
            Crossings = new[] { C(-17, -4), C(-13, 6), C(-7, 2), C(3, 6), C(-3, -8), C(7, -3), C(14, 2), C(17, -6) }
        };

        private static Sprite square;
        private static Material unlit;

        [MenuItem("Tools/WhisperOnTheRails/Build/Rebuild Rails Prefabs with Junctions and Rail Tilemap (L1, L2)")]
        private static void RebuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            if (!EditorUtility.DisplayDialog("Rebuild rails",
                "This rebuilds L1_Rails and L2_Rails in place (GUIDs stay) and moves the temporary recipients in L1 and L2. Continue?",
                "Rebuild", "Cancel"))
            {
                return;
            }

            square = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);

            Sprite tileSprite = EnsurePlaceholderSprite();
            Tile railTile = EnsureTile("RailTile", tileSprite, new Color(0.36f, 0.31f, 0.28f), Tile.ColliderType.Grid);
            Tile crossingTile = EnsureTile("RailCrossing", tileSprite, new Color(0.78f, 0.70f, 0.60f), Tile.ColliderType.None);
            AssetDatabase.SaveAssets();

            foreach (LevelDef level in new[] { Level1, Level2 })
            {
                RebuildRailsPrefab(level, railTile, crossingTile);
                MoveTemporaryRecipients(level);
            }

            Debug.Log("[LevelRailsBuilder] Done: L1_Rails (1 junction) and L2_Rails (2 junctions) rebuilt with the Rail tilemap and level crossings.");
        }

        // ---------- Tiles ----------

        private static Sprite EnsurePlaceholderSprite()
        {
            if (!File.Exists(PlaceholderSpritePath))
            {
                Directory.CreateDirectory(TilesFolder);
                Texture2D texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                Color32 edge = new Color32(170, 170, 170, 255);
                Color32 fill = new Color32(255, 255, 255, 255);
                for (int y = 0; y < 16; y++)
                {
                    for (int x = 0; x < 16; x++)
                    {
                        bool border = x == 0 || y == 0 || x == 15 || y == 15;
                        texture.SetPixel(x, y, border ? edge : fill);
                    }
                }
                File.WriteAllBytes(PlaceholderSpritePath, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(PlaceholderSpritePath);
            }

            // Plan import settings: PPU 16, Filter Point, Compression None.
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(PlaceholderSpritePath);
            if (importer.textureType != TextureImporterType.Sprite || importer.spritePixelsPerUnit != 16f || importer.filterMode != FilterMode.Point)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 16f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderSpritePath);
        }

        private static Tile EnsureTile(string tileName, Sprite sprite, Color color, Tile.ColliderType colliderType)
        {
            string path = $"{TilesFolder}/{tileName}.asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.sprite = sprite;
            tile.color = color;
            tile.colliderType = colliderType;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        // ---------- Rails prefab ----------

        private static void RebuildRailsPrefab(LevelDef level, Tile railTile, Tile crossingTile)
        {
            string prefabPath = $"{RailsFolder}/{level.RailsName}.prefab";
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
            GameObject root = exists ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject(level.RailsName);

            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            }

            DeliveryTracker tracker = root.GetComponent<DeliveryTracker>();
            if (tracker == null)
            {
                tracker = root.AddComponent<DeliveryTracker>();
                Set(tracker, "onDeliveryCompleted", Asset<IntEventChannel>("OnDeliveryCompleted"));
            }
            RailNetwork network = root.GetComponent<RailNetwork>();
            if (network == null)
            {
                network = root.AddComponent<RailNetwork>();
            }

            // Paths first, then junctions, then the links between them.
            Transform pathsParent = Child(root.transform, "Paths");
            Dictionary<string, RailPath> paths = new Dictionary<string, RailPath>();
            foreach (PathDef def in level.Paths)
            {
                GameObject pathGo = new GameObject(def.Name);
                pathGo.transform.SetParent(pathsParent, false);
                for (int i = 0; i < def.Cells.Length; i++)
                {
                    GameObject waypoint = new GameObject($"WP_{i}");
                    waypoint.transform.SetParent(pathGo.transform, false);
                    waypoint.transform.position = CellCentre(def.Cells[i]);
                }
                RailPath railPath = pathGo.AddComponent<RailPath>();
                SetBool(railPath, "loop", false);
                SetFloat(railPath, "trainStartDistance", def.StartDistance);
                paths[def.Name] = railPath;
            }

            Transform junctionsParent = Child(root.transform, "Junctions");
            Dictionary<string, Junction> junctions = new Dictionary<string, Junction>();
            foreach (JunctionDef def in level.Junctions)
            {
                PathDef incoming = System.Array.Find(level.Paths, p => p.Junction == def.Name);
                GameObject junctionGo = new GameObject(def.Name);
                junctionGo.transform.SetParent(junctionsParent, false);
                junctionGo.transform.position = CellCentre(incoming.Cells[incoming.Cells.Length - 1]);
                Junction junction = junctionGo.AddComponent<Junction>();
                Set(junction, "leftExit", paths[def.Left]);
                Set(junction, "rightExit", paths[def.Right]);
                SetInt(junction, "defaultExit", (int)def.Default);
                SetFloat(junction, "sharedLength", 1f);
                junctions[def.Name] = junction;
            }

            foreach (PathDef def in level.Paths)
            {
                if (!string.IsNullOrEmpty(def.Next))
                {
                    Set(paths[def.Name], "next", paths[def.Next]);
                }
                if (!string.IsNullOrEmpty(def.Junction))
                {
                    Set(paths[def.Name], "junctionAtEnd", junctions[def.Junction]);
                }
            }
            Set(network, "startPath", paths[level.StartPath]);

            BuildRailTilemap(root.transform, level, railTile, crossingTile);
            BuildItems(root.transform, level, paths, tracker);

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            if (exists)
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            else
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildRailTilemap(Transform parent, LevelDef level, Tile railTile, Tile crossingTile)
        {
            GameObject gridGo = new GameObject("Grid");
            gridGo.transform.SetParent(parent, false);
            gridGo.transform.position = Vector3.zero;
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            GameObject railGo = new GameObject("Rail");
            railGo.transform.SetParent(gridGo.transform, false);
            railGo.layer = LayerMask.NameToLayer("Rail");
            Tilemap tilemap = railGo.AddComponent<Tilemap>();
            TilemapRenderer tilemapRenderer = railGo.AddComponent<TilemapRenderer>();
            tilemapRenderer.sortingLayerName = "Rails";
            TilemapCollider2D tilemapCollider = railGo.AddComponent<TilemapCollider2D>();
            tilemapCollider.isTrigger = true;

            // Paint every cell between consecutive corners, so the tiles sit exactly under the train's path.
            foreach (PathDef def in level.Paths)
            {
                for (int i = 0; i < def.Cells.Length - 1; i++)
                {
                    Vector2Int from = def.Cells[i];
                    Vector2Int to = def.Cells[i + 1];
                    if (from.x != to.x && from.y != to.y)
                    {
                        Debug.LogError($"[LevelRailsBuilder] {level.RailsName}/{def.Name}: segment {from} -> {to} is not horizontal or vertical.");
                        continue;
                    }
                    Vector2Int step = new Vector2Int(System.Math.Sign(to.x - from.x), System.Math.Sign(to.y - from.y));
                    Vector2Int cell = from;
                    tilemap.SetTile(new Vector3Int(cell.x, cell.y, 0), railTile);
                    while (cell != to)
                    {
                        cell += step;
                        tilemap.SetTile(new Vector3Int(cell.x, cell.y, 0), railTile);
                    }
                }
            }

            foreach (Vector2Int crossing in level.Crossings)
            {
                Vector3Int position = new Vector3Int(crossing.x, crossing.y, 0);
                if (tilemap.GetTile(position) == null)
                {
                    Debug.LogError($"[LevelRailsBuilder] {level.RailsName}: crossing {crossing} is not on a rail.");
                }
                tilemap.SetTile(position, crossingTile);
            }
        }

        private static void BuildItems(Transform parent, LevelDef level, Dictionary<string, RailPath> paths, DeliveryTracker tracker)
        {
            for (int i = 0; i < level.Stations.Length; i++)
            {
                GameObject station = Box($"Station_{i + 1}", parent, CellCentre(level.Stations[i]), new Vector2(2.5f, 2.5f),
                    new Color(0.56f, 0.70f, 0.60f, 0.6f), "Sensor", "Rails");
                StationZone zone = station.AddComponent<StationZone>();
                Set(zone, "station", Asset<StationId>($"Station_{i + 1}"));
                Set(zone, "onTrainStoppedAtStation", Asset<StationEventChannel>("OnTrainStoppedAtStation"));
                Set(zone, "tracker", tracker);
            }

            for (int i = 0; i < level.Barriers.Length; i++)
            {
                ItemDef def = level.Barriers[i];
                PathDef pathDef = System.Array.Find(level.Paths, p => p.Name == def.Path);
                CreateBarrier($"SwitchBarrier_{i + 1}", parent, def.Cell, TravelDirection(pathDef, def.Cell), paths[def.Path]);
            }

            for (int i = 0; i < level.Branches.Length; i++)
            {
                GameObject branch = Box($"FallingBranch_{i + 1}", parent, CellCentre(level.Branches[i]), new Vector2(1.6f, 0.4f),
                    new Color(0.64f, 0.34f, 0.23f), "Hazard", "Characters");
                FallingBranch falling = branch.AddComponent<FallingBranch>();
                Set(falling, "anchor", Asset<TrainAnchor>("TrainAnchor"));
            }

            for (int i = 0; i < level.Acorns.Length; i++)
            {
                GameObject acorn = Box($"Acorn_{i + 1}", parent, CellCentre(level.Acorns[i]), new Vector2(0.7f, 0.7f),
                    new Color(0.90f, 0.80f, 0.69f), "Interactable", "Characters");
                AcornPickup pickup = acorn.AddComponent<AcornPickup>();
                Set(pickup, "onPickup", Asset<VoidEventChannel>("OnPickup"));
            }
        }

        // The stop zone sits on the side the train comes from; the gate lies across the track.
        private static void CreateBarrier(string objectName, Transform parent, Vector2Int cell, Vector2 travel, RailPath railPath)
        {
            bool horizontal = Mathf.Abs(travel.x) > Mathf.Abs(travel.y);

            GameObject barrier = new GameObject(objectName);
            barrier.transform.SetParent(parent, false);
            barrier.transform.position = CellCentre(cell);
            barrier.layer = LayerMask.NameToLayer("Hazard");

            BoxCollider2D zone = barrier.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.offset = -travel * 0.9f;
            zone.size = horizontal ? new Vector2(1.8f, 1.2f) : new Vector2(1.2f, 1.8f);

            GameObject gate = new GameObject("Gate");
            gate.layer = barrier.layer;
            gate.transform.SetParent(barrier.transform, false);
            SpriteRenderer gateRenderer = AddSprite(gate, horizontal ? new Vector2(0.4f, 1.8f) : new Vector2(1.8f, 0.4f), Color.white, "Characters");

            SwitchBarrier switchBarrier = barrier.AddComponent<SwitchBarrier>();
            Set(switchBarrier, "railPath", railPath);
            Set(switchBarrier, "gateRenderer", gateRenderer);
        }

        // Direction the train moves through a cell on the given path.
        private static Vector2 TravelDirection(PathDef def, Vector2Int cell)
        {
            for (int i = 0; i < def.Cells.Length - 1; i++)
            {
                Vector2Int from = def.Cells[i];
                Vector2Int to = def.Cells[i + 1];
                bool onSegment = (from.x == to.x && cell.x == from.x && cell.y >= Mathf.Min(from.y, to.y) && cell.y <= Mathf.Max(from.y, to.y))
                    || (from.y == to.y && cell.y == from.y && cell.x >= Mathf.Min(from.x, to.x) && cell.x <= Mathf.Max(from.x, to.x));
                if (onSegment)
                {
                    return new Vector2(to.x - from.x, to.y - from.y).normalized;
                }
            }
            Debug.LogError($"[LevelRailsBuilder] Cell {cell} is not on {def.Name}.");
            return Vector2.right;
        }

        // ---------- Level scenes ----------

        private static void MoveTemporaryRecipients(LevelDef level)
        {
            string scenePath = $"{ScenesFolder}/{level.SceneName}.unity";
            if (!File.Exists(scenePath))
            {
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameObject temp = GameObject.Find(TempRecipientsName);
            if (temp != null)
            {
                for (int i = 0; i < temp.transform.childCount && i < level.Stations.Length; i++)
                {
                    temp.transform.GetChild(i).position = CellCentre(level.Stations[i]);
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        // ---------- Helpers ----------

        private static Vector2 CellCentre(Vector2Int cell)
        {
            return new Vector2(cell.x + 0.5f, cell.y + 0.5f);
        }

        private static Transform Child(Transform parent, string childName)
        {
            GameObject go = new GameObject(childName);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static GameObject Box(string objectName, Transform parent, Vector2 position, Vector2 size, Color color,
            string layerName, string sortingLayer)
        {
            GameObject go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.layer = LayerMask.NameToLayer(layerName);
            AddSprite(go, size, color, sortingLayer);
            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = size;
            return go;
        }

        private static SpriteRenderer AddSprite(GameObject go, Vector2 size, Color color, string sortingLayer)
        {
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = square;
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = size;
            renderer.color = color;
            renderer.sortingLayerName = sortingLayer;
            if (unlit != null)
            {
                renderer.sharedMaterial = unlit;
            }
            return renderer;
        }

        private static SerializedProperty Property(Object target, string property, out SerializedObject so)
        {
            so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null)
            {
                Debug.LogWarning($"[LevelRailsBuilder] Property '{property}' not found on {target.GetType().Name}.");
            }
            return prop;
        }

        private static void Set(Object target, string property, Object value)
        {
            SerializedProperty prop = Property(target, property, out SerializedObject so);
            if (prop == null) { return; }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetBool(Object target, string property, bool value)
        {
            SerializedProperty prop = Property(target, property, out SerializedObject so);
            if (prop == null) { return; }
            prop.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(Object target, string property, float value)
        {
            SerializedProperty prop = Property(target, property, out SerializedObject so);
            if (prop == null) { return; }
            prop.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(Object target, string property, int value)
        {
            SerializedProperty prop = Property(target, property, out SerializedObject so);
            if (prop == null) { return; }
            prop.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static readonly Dictionary<string, Object> AssetCache = new Dictionary<string, Object>();

        private static T Asset<T>(string assetName) where T : Object
        {
            string key = typeof(T).Name + "/" + assetName;
            if (AssetCache.TryGetValue(key, out Object cached) && cached != null)
            {
                return (T)cached;
            }
            foreach (string guid in AssetDatabase.FindAssets($"t:{typeof(T).Name} {assetName}"))
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && asset.name == assetName)
                {
                    AssetCache[key] = asset;
                    return asset;
                }
            }
            Debug.LogWarning($"[LevelRailsBuilder] Asset '{assetName}' ({typeof(T).Name}) not found.");
            return null;
        }
    }
}
