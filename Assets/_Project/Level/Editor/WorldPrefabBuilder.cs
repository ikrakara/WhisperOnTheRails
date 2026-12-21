using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using WhisperOnTheRails.AI;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Data;
using S = WhisperOnTheRails.Level.SandboxNpcSetup;

namespace WhisperOnTheRails.Level
{
    // Editor tool: builds Level/Prefabs/L1_World.prefab from Sandbox_Sema.
    // Copies World (ground, obstacles, GridBuilder) and Hazel with its markers, then adds one Mino
    // per station, each registered to its own StationId. Dummies, the test runner and the overlay
    // stay in the sandbox. The sandbox itself is left unchanged.
    public static class WorldPrefabBuilder
    {
        private const string SourceScene = "Sandbox_Sema";
        private const string PrefabFolder = "Assets/_Project/Level/Prefabs";

        // Soft mushroom pink, so the grey placeholders are not mistaken for Unity's missing-material magenta.
        private static readonly Color ObstacleColor = new Color(0.93f, 0.62f, 0.76f);

        // Recipients are colour variants of Mino: natural, light blue, light green.
        private static readonly Color[] MinoTints =
        {
            Color.white, new Color(0.78f, 0.86f, 1f), new Color(0.82f, 1f, 0.82f)
        };

        [MenuItem("Tools/WhisperOnTheRails/NPC/Build L1_World")]
        private static void BuildL1() => Build("L1");

        private static void Build(string level)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.name != SourceScene)
            {
                Debug.LogError("Open " + SourceScene + " first; L1_World is built from it.");
                return;
            }

            GameObject rails = FindRoot(scene, level + "_Rails");
            if (rails == null || rails.transform.position != Vector3.zero)
            {
                Debug.LogError(level + "_Rails must be in the scene at (0,0,0), because " + level + "_World is placed at (0,0,0) too.");
                return;
            }

            GameObject world = FindRoot(scene, "World");
            GameObject hazel = FindRoot(scene, "Hazel");
            GameObject hazelMarkers = FindRoot(scene, "Hazel_Markers");
            if (world == null || hazel == null || hazelMarkers == null)
            {
                Debug.LogError("Sandbox needs World, Hazel and Hazel_Markers.");
                return;
            }

            GameObject root = CloneTogether(level + "_World", world, hazel, hazelMarkers);
            try
            {
                FillWorld(root, rails);
                SavePrefab(root, level);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // Instantiates the objects as one hierarchy so references between them (Hazel -> grid,
        // Hazel -> markers) point to the copies. The originals go back to where they were.
        private static GameObject CloneTogether(string name, params GameObject[] sources)
        {
            GameObject temp = new GameObject(name);
            int[] siblings = new int[sources.Length];
            for (int i = 0; i < sources.Length; i++)
            {
                siblings[i] = sources[i].transform.GetSiblingIndex();
                sources[i].transform.SetParent(temp.transform, true);
            }

            GameObject clone = Object.Instantiate(temp);
            clone.name = name;

            for (int i = 0; i < sources.Length; i++)
            {
                sources[i].transform.SetParent(null, true);
                sources[i].transform.SetSiblingIndex(siblings[i]);
            }
            Object.DestroyImmediate(temp);
            return clone;
        }

        private static void FillWorld(GameObject root, GameObject rails)
        {
            GridBuilder grid = root.GetComponentInChildren<GridBuilder>();
            Tilemap obstacles = FindChildTilemap(root, "Obstacles");
            obstacles.color = ObstacleColor;
            grid.Build();

            // Cells Mino's markers and bushes must not use: the station signs (and the cells around them).
            HashSet<Vector3Int> blocked = SignCells(rails, grid);

            List<Transform> markers = new List<Transform>();
            foreach (Transform t in root.transform.Find("Hazel_Markers").GetComponentsInChildren<Transform>())
                if (t.name != "Hazel_Markers")
                    markers.Add(t);

            List<MonoBehaviour> zones = S.FindStationZones();
            zones.Sort((a, b) => S.GetStationId(a).name.CompareTo(S.GetStationId(b).name));
            Vector3 center = GroundCenter(root);
            Tile bushTile = AssetDatabase.LoadAssetAtPath<Tile>("Assets/_Project/Art/Tiles/Grey_Tile.asset");

            for (int i = 0; i < zones.Count; i++)
            {
                if (!TryPlaceMino(grid, zones[i], center, blocked, out Vector3Int approach, out Vector3Int wait,
                                  out Vector3Int hide, out Vector3Int bush))
                {
                    Debug.LogWarning("No free spot found for the recipient of " + S.GetStationId(zones[i]).name, zones[i]);
                    continue;
                }

                obstacles.SetTile(bush, bushTile);
                blocked.Add(bush);
                markers.AddRange(CreateMino(root.transform, grid, S.GetStationId(zones[i]), MinoTints[i % MinoTints.Length],
                                            approach, wait, hide));
            }

            S.SetArray(grid, "markers", markers.ToArray());
            RefreshColliders(obstacles);
            RunValidate(grid);
        }

        private static bool TryPlaceMino(GridBuilder grid, MonoBehaviour zone, Vector3 center, HashSet<Vector3Int> blocked,
                                         out Vector3Int approach, out Vector3Int wait, out Vector3Int hide, out Vector3Int bush)
        {
            approach = wait = hide = bush = default;
            Vector3Int railCell = grid.WorldToCell(zone.transform.position);

            // Prefer walking into the map (towards its centre); a middle station can use either side.
            int towardsCenter = center.x >= zone.transform.position.x ? 1 : -1;
            Vector3Int[] directions =
            {
                new Vector3Int(towardsCenter, 0, 0), new Vector3Int(-towardsCenter, 0, 0), Vector3Int.up, Vector3Int.down
            };

            foreach (Vector3Int dir in directions)
            {
                if (!FirstFree(grid, blocked, railCell, dir, 4, out approach))
                    continue;
                if (!Free(grid, blocked, wait = approach + dir * 3))
                    continue;

                Vector3Int side = new Vector3Int(dir.y, dir.x, 0);
                foreach (Vector3Int perp in new[] { side, -side })
                {
                    hide = wait + perp * 2;
                    bush = hide + perp;
                    if (Free(grid, blocked, hide) && Free(grid, blocked, bush) && Free(grid, blocked, wait + perp))
                        return true;
                }
            }
            return false;
        }

        private static Transform[] CreateMino(Transform root, GridBuilder grid, StationId station, Color tint,
                                              Vector3Int approachCell, Vector3Int waitCell, Vector3Int hideCell)
        {
            GameObject markers = New("Mino_Markers_" + station.name, root, Vector3.zero);
            Transform waitPoint = New("WaitPoint", markers.transform, grid.CellToWorld(waitCell)).transform;
            ApproachPoint approach = New("ApproachPoint", markers.transform, grid.CellToWorld(approachCell)).AddComponent<ApproachPoint>();
            HidePoint hide = New("HidePoint", markers.transform, grid.CellToWorld(hideCell)).AddComponent<HidePoint>();

            GameObject mino = New("Mino_" + station.name, root, waitPoint.position);
            mino.layer = LayerMask.NameToLayer("NPC");
            mino.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            SpriteRenderer sprite = mino.AddComponent<SpriteRenderer>();
            sprite.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Characters/Mino/mino_walk_1.png");
            sprite.color = tint;
            sprite.sortingLayerName = "Characters";

            mino.AddComponent<NPCMover>();
            NPCPerception perception = mino.AddComponent<NPCPerception>();
            S.SetFields(perception, ("anchor", S.FindAsset<TrainAnchor>("TrainAnchor")));
            S.SetMask(perception, "sightMask", LayerMask.GetMask("Obstacle", "Train"));

            ShyNPC shy = mino.AddComponent<ShyNPC>();
            S.SetFields(shy,
                ("data", S.FindAsset<NPCData>("Mino_NPCData")),
                ("grid", grid),
                ("debugRegistry", S.FindAsset<NpcDebugRegistry>("NpcDebugRegistry")),
                ("stationId", station),
                ("waitPoint", waitPoint),
                ("approachPoint", approach),
                ("onHorn", S.FindAsset<VoidEventChannel>("OnHorn")),
                ("spriteRoot", mino.transform));
            S.SetArray(shy, "hidePoints", hide);

            SpriteFacing facing = mino.AddComponent<SpriteFacing>();
            S.SetFields(facing, ("target", sprite));

            return new[] { waitPoint, approach.transform, hide.transform };
        }

        private static void SavePrefab(GameObject root, string level)
        {
            if (!AssetDatabase.IsValidFolder(PrefabFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Level", "Prefabs");

            root.transform.position = Vector3.zero;
            string path = PrefabFolder + "/" + level + "_World.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            if (saved)
                Debug.Log(level + "_World saved to " + path + ". Commit it; the sandbox was not changed (choose Don't Save).");
            else
                Debug.LogError("Could not save " + path);
        }

        // ---------- helpers ----------

        private static HashSet<Vector3Int> SignCells(GameObject rails, GridBuilder grid)
        {
            HashSet<Vector3Int> cells = new HashSet<Vector3Int>();
            foreach (SpriteRenderer sr in rails.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.sprite == null || !sr.sprite.name.StartsWith("sign_"))
                    continue;
                Vector3Int c = grid.WorldToCell(sr.bounds.center);
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        cells.Add(c + new Vector3Int(dx, dy, 0));
            }
            return cells;
        }

        private static bool Free(GridBuilder grid, HashSet<Vector3Int> blocked, Vector3Int cell)
        {
            return grid.IsWalkable(cell) && !blocked.Contains(cell);
        }

        private static bool FirstFree(GridBuilder grid, HashSet<Vector3Int> blocked, Vector3Int from, Vector3Int step,
                                      int maxSteps, out Vector3Int cell)
        {
            for (int i = 1; i <= maxSteps; i++)
            {
                cell = from + step * i;
                if (Free(grid, blocked, cell))
                    return true;
            }
            cell = from;
            return false;
        }

        private static Vector3 GroundCenter(GameObject root)
        {
            Tilemap ground = FindChildTilemap(root, "Ground");
            ground.CompressBounds();
            return ground.localBounds.center + ground.transform.position;
        }

        private static void RefreshColliders(Tilemap obstacles)
        {
            TilemapCollider2D tileCollider = obstacles.GetComponent<TilemapCollider2D>();
            if (tileCollider != null)
                tileCollider.ProcessTilemapChanges();
            CompositeCollider2D composite = obstacles.GetComponent<CompositeCollider2D>();
            if (composite != null)
                composite.GenerateGeometry();
            Physics2D.SyncTransforms();
        }

        // GridBuilder.Validate is a private [ContextMenu]; call it so the log shows OK or the problem marker.
        private static void RunValidate(GridBuilder grid)
        {
            MethodInfo validate = typeof(GridBuilder).GetMethod("Validate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (validate != null)
                validate.Invoke(grid, null);
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == name)
                    return go;
            return null;
        }

        private static Tilemap FindChildTilemap(GameObject root, string name)
        {
            foreach (Tilemap map in root.GetComponentsInChildren<Tilemap>(true))
                if (map.name == name)
                    return map;
            return null;
        }

        private static GameObject New(string name, Transform parent, Vector3 position)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            return go;
        }
    }
}
