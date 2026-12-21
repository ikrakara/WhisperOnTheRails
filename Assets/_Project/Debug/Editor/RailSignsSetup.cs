using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WhisperOnTheRails.Delivery;
using WhisperOnTheRails.Rail;

namespace WhisperOnTheRails.DebugTools
{
    // Editor-only tool: text-free guidance in the Rails prefabs (plan: icon signs at stations, rail arrows).
    // - A sign next to every station, on the inner side of the loop: envelope in Level 1, envelope / parcel alternating in Level 2.
    // - Small arrows along every RailPath showing the travel direction; the first arrow of each junction exit
    //   shows the player where each choice leads.
    // Everything goes under one "Guidance" child, rebuilt on every run (safe to run again; prefab GUIDs stay).
    public static class RailSignsSetup
    {
        private const string SpritesFolder = "Assets/_Project/Rail/Sprites";
        private const string GuidanceName = "Guidance";
        private const string UnlitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const float ArrowStart = 2f;      // first arrow after the start of a path (past the shared junction tile)
        private const float ArrowSpacing = 6f;
        private const float StationClearance = 1.8f;
        private const float SignOffset = 2.2f;
        private const float ArrowScale = 0.6f;

        private static readonly string[] RailsPrefabs =
        {
            "Assets/_Project/Rail/Prefabs/L1_Rails.prefab",
            "Assets/_Project/Rail/Prefabs/L2_Rails.prefab"
        };

        [MenuItem("Tools/WhisperOnTheRails/Build/Setup Rail Signs and Arrows (L1_Rails, L2_Rails)")]
        private static void Setup()
        {
            if (!EditorUtility.DisplayDialog("Setup rail signs",
                "This adds station signs and rail arrows to L1_Rails and L2_Rails (under a 'Guidance' child). Continue?",
                "Setup", "Cancel"))
            {
                return;
            }

            Sprite arrow = ImportSprite("rail_arrow");
            Sprite envelope = ImportSprite("sign_envelope");
            Sprite parcel = ImportSprite("sign_parcel");

            for (int level = 0; level < RailsPrefabs.Length; level++)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(RailsPrefabs[level]);
                try
                {
                    Transform old = root.transform.Find(GuidanceName);
                    if (old != null)
                    {
                        Object.DestroyImmediate(old.gameObject);
                    }
                    GameObject guidance = new GameObject(GuidanceName);
                    guidance.transform.SetParent(root.transform, false);

                    RailPath[] paths = root.GetComponentsInChildren<RailPath>(true);
                    foreach (RailPath path in paths)
                    {
                        path.Rebuild();   // Awake has not run inside prefab contents
                    }
                    List<Vector2> stations = AddStationSigns(root, guidance.transform, paths, envelope, level == 0 ? null : parcel);
                    AddArrows(paths, guidance.transform, arrow, stations);

                    PrefabUtility.SaveAsPrefabAsset(root, RailsPrefabs[level]);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            Debug.Log("[RailSignsSetup] Done: station signs and rail arrows in L1_Rails and L2_Rails.");
        }

        // Returns the station centres so arrows are not drawn on top of a station.
        private static List<Vector2> AddStationSigns(GameObject root, Transform parent, RailPath[] paths, Sprite envelope, Sprite parcel)
        {
            List<Vector2> centres = new List<Vector2>();
            StationZone[] zones = root.GetComponentsInChildren<StationZone>(true);
            for (int i = 0; i < zones.Length; i++)
            {
                Vector2 centre = zones[i].transform.position;
                centres.Add(centre);

                // Beside the rail, never on it: step perpendicular to the rail at the station, towards the map centre.
                Vector2 tangent = RailTangentNear(paths, centre);
                Vector2 side = new Vector2(-tangent.y, tangent.x);
                if (Vector2.Dot(side, -centre) < 0f)
                {
                    side = -side;
                }

                Sprite sprite = parcel != null && i % 2 == 1 ? parcel : envelope;
                PlaceSprite($"Sign_{zones[i].name}", parent, sprite, centre + side * SignOffset, 0f, 1f, "Characters", 0);
            }
            return centres;
        }

        // Direction of the rail closest to a point (sampled every 0.5 units on every path).
        private static Vector2 RailTangentNear(RailPath[] paths, Vector2 point)
        {
            float best = float.MaxValue;
            Vector2 tangent = Vector2.right;
            foreach (RailPath path in paths)
            {
                for (float d = 0f; d < path.Length; d += 0.5f)
                {
                    Vector2 p = path.GetPoint(d);
                    float distance = (p - point).sqrMagnitude;
                    if (distance < best)
                    {
                        Vector2 next = path.GetPoint(Mathf.Min(d + 0.25f, path.Length)) - p;
                        if (next.sqrMagnitude > 0.0001f)
                        {
                            best = distance;
                            tangent = next.normalized;
                        }
                    }
                }
            }
            return tangent;
        }

        private static void AddArrows(RailPath[] paths, Transform parent, Sprite arrow, List<Vector2> stations)
        {
            foreach (RailPath path in paths)
            {
                int index = 0;
                for (float d = ArrowStart; d < path.Length - 1f; d += ArrowSpacing)
                {
                    Vector2 point = path.GetPoint(d);
                    if (NearStation(point, stations))
                    {
                        continue;
                    }
                    Vector2 direction = path.GetPoint(d + 0.25f) - point;
                    if (direction.sqrMagnitude < 0.0001f)
                    {
                        continue;
                    }
                    float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                    PlaceSprite($"Arrow_{path.name}_{index++}", parent, arrow, point, angle, ArrowScale, "Characters", -1);
                }
            }
        }

        private static bool NearStation(Vector2 point, List<Vector2> stations)
        {
            foreach (Vector2 station in stations)
            {
                if (Vector2.Distance(point, station) < StationClearance)
                {
                    return true;
                }
            }
            return false;
        }

        private static GameObject PlaceSprite(string objectName, Transform parent, Sprite sprite, Vector2 position, float angle,
            float scale, string sortingLayer, int order)
        {
            GameObject go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingLayerName = sortingLayer;
            renderer.sortingOrder = order;
            Material unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);
            if (unlit != null)
            {
                renderer.sharedMaterial = unlit;   // same look with or without 2D lights, like the other grey-box sprites
            }
            return go;
        }

        // 16x16 pixel art: PPU 16 (one tile), Point filter, no compression.
        private static Sprite ImportSprite(string spriteName)
        {
            string path = $"{SpritesFolder}/{spriteName}.png";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[RailSignsSetup] Sprite not found: {path}");
                return null;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
