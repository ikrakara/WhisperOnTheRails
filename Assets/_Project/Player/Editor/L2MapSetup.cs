using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using WhisperOnTheRails.Delivery;
using WhisperOnTheRails.Player;

namespace WhisperOnTheRails.PlayerEditor
{
    // One click:
    //  - L1 and L2: the "Shh! Be quiet!" badge, envelopes on Pip's back and flying letters (LetterFx),
    //    and PipTerrain on Pip (ice and deep snow).
    //  - L2 only: a new map. The houses move, the brook freezes (ice, no bridge), a frozen pond shortcut,
    //    snowdrifts (slow, but you can hide in them), a pine wall with one narrow gap next to Hazel's
    //    burrow, a new path with lanterns, new zone names and signs. Sema's foxes and owls stay put.
    public static class L2MapSetup
    {
        private const string Sprites = "Assets/_Project/Proto/Sprites/";

        // New homes in L2, by station name.
        private static readonly Dictionary<string, Vector2> NewStations = new Dictionary<string, Vector2>
        {
            { "Station_1", new Vector2(-4f, -14f) },  // Mino: across the frozen brook
            { "Station_3", new Vector2(24f, 11f) },   // Grandpa Turtle: behind the pine wall
            { "Station_2", new Vector2(-22f, 12f) },  // Mother Owl: back near the village
        };

        private static readonly Vector2 PondCenter = new Vector2(7f, -6f);
        private static readonly Vector2 PondRadius = new Vector2(6f, 3.5f);
        private const float WallY = 2.5f;
        private const float WallFromX = -5f, WallToX = 22f, GapFromX = 7.5f, GapToX = 10.5f;

        private static readonly Vector2[][] PathLines =
        {
            new[] { new Vector2(-20f, -12.5f), new Vector2(-15f, -12f), new Vector2(-9f, -13.6f), new Vector2(-4f, -14.9f) },
            new[] { new Vector2(-4f, -14.9f), new Vector2(4f, -14.6f), new Vector2(14f, -13.8f), new Vector2(20f, -12f),
                    new Vector2(26f, -8f), new Vector2(26f, 0f), new Vector2(25f, 6f), new Vector2(24f, 9.6f) },
            new[] { new Vector2(24f, 9.6f), new Vector2(20f, 10.2f), new Vector2(18f, 15.5f), new Vector2(8f, 16.8f), new Vector2(0f, 17f),
                    new Vector2(-8f, 16f), new Vector2(-17f, 14f), new Vector2(-22f, 10.6f) },
            new[] { new Vector2(-22f, 10.6f), new Vector2(-20f, 6f), new Vector2(-20f, 0f), new Vector2(-21f, -6f), new Vector2(-20f, -12.5f) },
        };

        private static readonly Vector2[] Drifts =
        {
            new Vector2(-6f, -7f), new Vector2(1f, -17f), new Vector2(15f, -10f), new Vector2(21f, -15.5f),
            new Vector2(18f, 7f), new Vector2(-3f, 9f), new Vector2(-17f, 6f), new Vector2(27f, 3f),
        };

        [MenuItem("Tools/WhisperOnTheRails/Proto/L2 New Map, Shh Badge, Letter FX")]
        public static void Run()
        {
            EditorSceneManager.SaveOpenScenes();
            ImportSprites();
            foreach (string name in new[] { "L1", "L2" })
            {
                var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/" + name + ".unity", OpenSceneMode.Single);
                PipFx();
                Badge();
                HouseWalls();
                if (name == "L2")
                {
                    Map();
                    L2Builder.Cards();
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/L2.unity", OpenSceneMode.Single);
            Debug.Log("[L2Map] Shh badge + letter FX in L1 and L2; new L2 map (ice, pond, drifts, pine wall, moved houses) saved.");
        }

        // ---------- sprites ----------

        private static void ImportSprites()
        {
            foreach (string n in new[] { "ice_pond", "ice_tile", "snowdrift", "alert_mark", "sparkle" })
                Import(n, 32f, FilterMode.Point, n == "ice_tile");
            foreach (string n in new[] { "sign_brook", "sign_meadow", "sign_pines" })
                Import(n, 64f, FilterMode.Point, false);
            Import("shh_cat", 100f, FilterMode.Point, false);
        }

        private static void Import(string name, float ppu, FilterMode filter, bool fullRect)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Sprites + name + ".png");
            if (importer == null)
            {
                Debug.LogWarning("[L2Map] missing sprite " + name);
                return;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = filter;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = fullRect ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static Sprite Spr(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Sprites + name + ".png");

        // ---------- Pip: terrain + letter effects ----------

        private static void PipFx()
        {
            var motor = Object.FindFirstObjectByType<PipMotor>();
            if (motor == null)
                return;
            GameObject pip = motor.gameObject;
            var terrain = pip.GetComponent<PipTerrain>();
            if (terrain == null)
                terrain = pip.AddComponent<PipTerrain>();
            PipPrototypeSetup.Set(motor, "terrain", terrain);

            var fx = pip.GetComponent<LetterFx>();
            if (fx == null)
                fx = pip.AddComponent<LetterFx>();
            PipPrototypeSetup.Set(fx, "bag", pip.GetComponent<LetterBag>());
            PipPrototypeSetup.Set(fx, "motor", motor);
            var hiding = pip.GetComponent<PipHiding>();
            if (hiding != null)
            {
                var body = new SerializedObject(hiding).FindProperty("body").objectReferenceValue;
                if (body != null)
                    PipPrototypeSetup.Set(fx, "body", body);
            }
            PipPrototypeSetup.Set(fx, "envelope", Spr("envelope_full"));
            PipPrototypeSetup.Set(fx, "sparkle", Spr("sparkle"));
            PipPrototypeSetup.Set(fx, "alert", Spr("alert_mark"));
        }

        // The cottages get a solid base so Pip (and the foxes) walk around them, not through them.
        private static void HouseWalls()
        {
            GameObject tree = FindWorldTree("tree_round") ?? FindWorldTree("tree_pine");
            int layer = tree != null ? tree.layer : 0;
            foreach (StationZone zone in Object.FindObjectsByType<StationZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Transform cottage = zone.transform.Find("Cottage");
                if (cottage == null)
                    continue;
                cottage.gameObject.layer = layer;
                var box = cottage.GetComponent<BoxCollider2D>();
                if (box == null)
                    box = cottage.gameObject.AddComponent<BoxCollider2D>();
                box.isTrigger = false;
                var sr = cottage.GetComponent<SpriteRenderer>();
                float w = sr != null && sr.sprite != null ? sr.sprite.bounds.size.x : 2.2f;
                float h = sr != null && sr.sprite != null ? sr.sprite.bounds.size.y : 2f;
                float bottom = sr != null && sr.sprite != null ? sr.sprite.bounds.min.y : -h * 0.5f;
                box.size = new Vector2(w * 0.85f, h * 0.35f);
                box.offset = new Vector2(0f, bottom + h * 0.35f);
            }
        }

        // ---------- "Shh! Be quiet!" badge ----------

        private static void Badge()
        {
            GameObject canvas = GameObject.Find("UI Canvas");
            if (canvas == null)
                return;
            Transform old = canvas.transform.Find("ShhBadge");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            var root = new GameObject("ShhBadge", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(canvas.transform, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            root.gameObject.AddComponent<CanvasGroup>();
            var shh = root.gameObject.AddComponent<ShhBadge>();
            var cards = Object.FindFirstObjectByType<IntroCards>(FindObjectsInactive.Include);
            if (cards != null && cards.transform.parent == canvas.transform)
                root.SetSiblingIndex(cards.transform.GetSiblingIndex() + 1);

            RectTransform badge = Box("Badge", root, Vector2.zero, new Vector2(720f, 300f));
            var frame = badge.gameObject.AddComponent<Image>();
            frame.sprite = Spr("ui_wood_frame");
            frame.type = Image.Type.Sliced;
            frame.pixelsPerUnitMultiplier = 1.2f;
            frame.raycastTarget = false;
            badge.anchoredPosition = new Vector2(0f, 80f);

            RectTransform cat = Box("Cat", badge, new Vector2(-205f, 0f), new Vector2(230f, 230f));
            var img = cat.gameObject.AddComponent<Image>();
            img.sprite = Spr("shh_cat");
            img.preserveAspect = true;
            img.raycastTarget = false;

            Label(badge, "Title", "Shh! Be quiet!", 60, new Color(0.62f, 0.18f, 0.25f), new Vector2(110f, 42f));
            Label(badge, "Tip", "Hazel hears every noise", 32, new Color(0.36f, 0.18f, 0.12f), new Vector2(110f, -42f));
            PipPrototypeSetup.Set(shh, "badge", badge);
        }

        private static RectTransform Box(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        private static void Label(RectTransform parent, string name, string text, float size, Color color, Vector2 pos)
        {
            RectTransform r = Box(name, parent, pos, new Vector2(420f, 80f));
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.enableWordWrapping = false;
            t.enableAutoSizing = true;
            t.fontSizeMin = 24f;
            t.fontSizeMax = size;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyles.Bold;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
        }

        // ---------- L2 map ----------

        private static void Map()
        {
            MoveStations();
            FreezeBrook();

            GameObject old = GameObject.Find("L2Map");
            if (old != null)
                Object.DestroyImmediate(old);
            Transform root = new GameObject("L2Map").transform;

            Pond(root);
            FillBridgeGap(root);
            List<Vector2> wall = PineWall(root);
            foreach (Vector2 d in Drifts)
                Drift(root, d);
            NewPath(root);
            Clear(wall);
            Lanterns();
            Signs(root);
            Zones(root);
            Guide();
        }

        private static void MoveStations()
        {
            GameObject npcs = GameObject.Find("NPCs");
            foreach (var pair in NewStations)
            {
                GameObject station = GameObject.Find(pair.Key);
                if (station == null)
                    continue;
                Vector2 delta = pair.Value - (Vector2)station.transform.position;
                if (delta.sqrMagnitude < 0.01f)
                    continue;
                string mino = "Mino_" + pair.Key.Substring(pair.Key.Length - 1);
                Transform markers = npcs != null ? npcs.transform.Find(mino + "_Markers") : null;
                Transform recipient = npcs != null ? npcs.transform.Find(mino) : null;
                if (markers != null && npcs != null)
                {
                    Transform hide = markers.Find("HidePoint");
                    if (hide != null)
                        foreach (Transform t in npcs.transform)
                            if (t.name == "HideBush" && Vector2.Distance(t.position, hide.position) < 1.2f)
                                t.position += (Vector3)delta;
                    markers.position += (Vector3)delta;
                }
                if (recipient != null)
                    recipient.position += (Vector3)delta;
                station.transform.position += (Vector3)delta;
            }
        }

        private static void FreezeBrook()
        {
            GameObject stream = GameObject.Find("Stream");
            if (stream == null)
                return;
            foreach (Transform t in stream.transform)
            {
                if (t.name == "Water")
                {
                    var sr = t.GetComponent<SpriteRenderer>();
                    if (sr != null)
                    {
                        sr.sprite = Spr("ice_tile");
                        sr.color = Color.white;
                    }
                    var water = t.GetComponent<WaterZone>();
                    if (water != null)
                        Object.DestroyImmediate(water);
                    if (t.GetComponent<IceZone>() == null)
                        t.gameObject.AddComponent<IceZone>();
                }
                else if (t.name == "Bridge" || t.name == "Stone")
                    t.gameObject.SetActive(false);
            }
        }

        // Where the bridge was there is no water: put ice there too, so the brook is ice all the way.
        private static void FillBridgeGap(Transform root)
        {
            GameObject stream = GameObject.Find("Stream");
            if (stream == null)
                return;
            Transform water = null, bridge = null;
            foreach (Transform t in stream.transform)
            {
                if (t.name == "Water" && water == null) water = t;
                if (t.name == "Bridge") bridge = t;
            }
            if (water == null || bridge == null)
                return;
            GameObject ice = Object.Instantiate(water.gameObject, root);
            ice.name = "IceGap";
            ice.transform.position = new Vector3(water.position.x, bridge.position.y, water.position.z);
            var sr = ice.GetComponent<SpriteRenderer>();
            var box = ice.GetComponent<BoxCollider2D>();
            float w = box != null ? box.size.x : 2.6f;
            if (sr != null && sr.drawMode != SpriteDrawMode.Simple)
                sr.size = new Vector2(sr.size.x, 3.4f);
            else if (sr != null)
                ice.transform.localScale = new Vector3(ice.transform.localScale.x, ice.transform.localScale.y * 3.4f / Mathf.Max(0.1f, sr.bounds.size.y), 1f);
            if (box != null)
            {
                box.offset = Vector2.zero;
                box.size = new Vector2(w, 3.4f / Mathf.Abs(ice.transform.localScale.y));
            }
        }

        private static int TriggerLayer()
        {
            GameObject stream = GameObject.Find("Stream");
            return stream != null && stream.transform.childCount > 0 ? stream.transform.GetChild(0).gameObject.layer : 0;
        }

        private static void Pond(Transform root)
        {
            var go = new GameObject("FrozenPond");
            go.transform.SetParent(root, false);
            go.transform.position = PondCenter;
            go.layer = TriggerLayer();
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Spr("ice_pond");
            SpriteRenderer pathRef = PathTemplate();
            if (pathRef != null)
            {
                sr.sortingLayerID = pathRef.sortingLayerID;
                sr.sortingOrder = pathRef.sortingOrder + 1;
            }
            var col = go.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = new Vector2(PondRadius.x * 2f - 1f, PondRadius.y * 2f - 1f);
            col.isTrigger = true;
            go.AddComponent<IceZone>();
        }

        private static List<Vector2> PineWall(Transform root)
        {
            var spots = new List<Vector2>();
            GameObject pine = FindWorldTree("tree_pine");
            if (pine == null)
                return spots;
            Transform wall = new GameObject("PineWall").transform;
            wall.SetParent(root, false);
            int i = 0;
            for (float x = WallFromX; x <= WallToX; x += 1.25f, i++)
            {
                if (x > GapFromX && x < GapToX)
                    continue;
                Vector2 p = new Vector2(x, WallY + (i % 2 == 0 ? 0f : 0.35f));
                GameObject t = Object.Instantiate(pine, wall);
                t.name = "WallPine";
                t.transform.position = p;
                t.SetActive(true);
                spots.Add(p);
            }
            return spots;
        }

        private static GameObject FindWorldTree(string sprite)
        {
            GameObject world = GameObject.Find("World");
            if (world == null)
                return null;
            foreach (Transform t in world.transform)
            {
                var sr = t.GetComponent<SpriteRenderer>();
                if (t.name == "Tree" && sr != null && sr.sprite != null && sr.sprite.name == sprite)
                    return t.gameObject;
            }
            return null;
        }

        private static void Drift(Transform root, Vector2 at)
        {
            var go = new GameObject("Snowdrift");
            go.transform.SetParent(root, false);
            go.transform.position = at;
            GameObject bushRef = null;
            foreach (Bush b in Object.FindObjectsByType<Bush>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                bushRef = b.gameObject;
                break;
            }
            go.layer = bushRef != null ? bushRef.layer : TriggerLayer();
            var col = go.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = new Vector2(2.6f, 1.1f);
            col.offset = new Vector2(0f, 0.3f);
            col.isTrigger = true;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = Spr("snowdrift");
            SpriteRenderer bushSr = bushRef != null ? bushRef.GetComponentInChildren<SpriteRenderer>() : null;
            if (bushSr != null)
            {
                sr.sortingLayerID = bushSr.sortingLayerID;
                sr.sharedMaterial = bushSr.sharedMaterial;
            }
            visual.AddComponent<SortByY>();
            var bush = go.AddComponent<Bush>();
            PipPrototypeSetup.Set(bush, "visual", visual.transform);
            go.AddComponent<SlowZone>();
        }

        private static SpriteRenderer PathTemplate()
        {
            GameObject world = GameObject.Find("World");
            Transform path = world != null ? world.transform.Find("Path") : null;
            if (path == null || path.childCount == 0)
                return null;
            return path.GetChild(0).GetComponent<SpriteRenderer>();
        }

        private static void NewPath(Transform root)
        {
            GameObject world = GameObject.Find("World");
            Transform oldPath = world != null ? world.transform.Find("Path") : null;
            if (oldPath == null || oldPath.childCount < 2)
                return;
            Transform a = oldPath.GetChild(0);
            float spacing = float.MaxValue;
            for (int i = 1; i < Mathf.Min(oldPath.childCount, 12); i++)
                spacing = Mathf.Min(spacing, Vector2.Distance(a.position, oldPath.GetChild(i).position));
            spacing = Mathf.Clamp(spacing, 0.4f, 1.5f);

            Transform path = new GameObject("Path").transform;
            path.SetParent(root, false);
            foreach (Vector2[] line in PathLines)
                for (int s = 0; s < line.Length - 1; s++)
                {
                    float len = Vector2.Distance(line[s], line[s + 1]);
                    for (float d = 0f; d < len; d += spacing)
                    {
                        Vector2 p = Vector2.Lerp(line[s], line[s + 1], d / len);
                        if (OnIce(p, 0.3f))
                            continue;
                        GameObject piece = Object.Instantiate(a.gameObject, path);
                        piece.name = "PathPiece";
                        piece.transform.position = new Vector3(p.x, p.y, a.position.z);
                        piece.SetActive(true);
                    }
                }
            oldPath.gameObject.SetActive(false);
        }

        private static bool OnIce(Vector2 p, float margin)
        {
            if (p.x > -14f - margin && p.x < -11f + margin)
                return true;
            Vector2 q = p - PondCenter;
            float rx = PondRadius.x + margin, ry = PondRadius.y + margin;
            return q.x * q.x / (rx * rx) + q.y * q.y / (ry * ry) <= 1f;
        }

        private static float DistToPath(Vector2 p)
        {
            float best = float.MaxValue;
            foreach (Vector2[] line in PathLines)
                for (int s = 0; s < line.Length - 1; s++)
                {
                    Vector2 ab = line[s + 1] - line[s];
                    float k = Mathf.Clamp01(Vector2.Dot(p - line[s], ab) / ab.sqrMagnitude);
                    best = Mathf.Min(best, Vector2.Distance(p, line[s] + ab * k));
                }
            return best;
        }

        // Switches off trees, rocks, logs, crates and bushes that would block the new layout.
        private static void Clear(List<Vector2> wall)
        {
            var keep = new List<Vector2>();
            foreach (Vector2 s in NewStations.Values)
                keep.Add(s);
            GameObject npcs = GameObject.Find("NPCs");
            if (npcs != null)
                foreach (Transform t in npcs.transform)
                    if (t.name.StartsWith("Mino_") && t.name.EndsWith("_Markers"))
                        foreach (Transform m in t)
                            keep.Add(m.position);

            var roots = new List<Transform>();
            GameObject world = GameObject.Find("World");
            if (world != null)
                roots.Add(world.transform);
            GameObject decor = GameObject.Find("Decor");
            if (decor != null)
                roots.Add(decor.transform);
            foreach (Transform r in roots)
                foreach (Transform t in r)
                {
                    if (t.name == "Path" || t.name == "Border" || t.name == "Ground" || !t.gameObject.activeSelf)
                        continue;
                    Vector2 p = t.position;
                    bool off = OnIce(p, 1.2f) || DistToPath(p) < 1.4f;
                    foreach (Vector2 k in keep)
                        off |= Vector2.Distance(p, k) < (NewStations.ContainsValue(k) ? 3.2f : 1.5f);
                    foreach (Vector2 d in Drifts)
                        off |= Vector2.Distance(p, d) < 1.8f;
                    foreach (Vector2 w in wall)
                        off |= Vector2.Distance(p, w) < 1.1f;
                    off |= p.x > GapFromX - 0.5f && p.x < GapToX + 0.5f && p.y > WallY - 2.5f && p.y < WallY + 2.5f;
                    if (off)
                        t.gameObject.SetActive(false);
                }
        }

        private static void Lanterns()
        {
            GameObject lp = GameObject.Find("LanternPath");
            if (lp == null || lp.transform.childCount == 0)
                return;
            var points = new List<Vector2>();
            var sides = new List<Vector2>();
            float total = 0f;
            foreach (Vector2[] line in PathLines)
                for (int s = 0; s < line.Length - 1; s++)
                    total += Vector2.Distance(line[s], line[s + 1]);
            int n = lp.transform.childCount;
            float step = total / n, next = step * 0.5f, walked = 0f;
            foreach (Vector2[] line in PathLines)
                for (int s = 0; s < line.Length - 1; s++)
                {
                    float len = Vector2.Distance(line[s], line[s + 1]);
                    Vector2 dir = (line[s + 1] - line[s]).normalized;
                    while (next <= walked + len && points.Count < n)
                    {
                        Vector2 p = Vector2.Lerp(line[s], line[s + 1], (next - walked) / len);
                        points.Add(p);
                        sides.Add(new Vector2(-dir.y, dir.x) * (points.Count % 2 == 0 ? 1.3f : -1.3f));
                        next += step;
                    }
                    walked += len;
                }
            for (int i = 0; i < n && i < points.Count; i++)
            {
                Vector2 p = points[i] + sides[i];
                if (OnIce(p, 0.5f))
                    p = points[i] - sides[i];
                lp.transform.GetChild(i).position = p;
            }
        }

        private static void Signs(Transform root)
        {
            GameObject zones = GameObject.Find("Zones");
            if (zones == null)
                return;
            Transform village = zones.transform.Find("Sign sign_village");
            Transform stream = zones.transform.Find("Sign sign_stream");
            Transform grove = zones.transform.Find("Sign sign_grove");
            if (village != null)
                village.position = new Vector2(-17.5f, -10.3f);
            if (stream != null)
            {
                stream.GetComponent<SpriteRenderer>().sprite = Spr("sign_brook");
                stream.position = new Vector2(-15.2f, -7.9f);
            }
            if (grove != null)
            {
                grove.GetComponent<SpriteRenderer>().sprite = Spr("sign_pines");
                grove.position = new Vector2(24f, 3.6f);
            }
            if (village != null)
            {
                GameObject meadow = Object.Instantiate(village.gameObject, root);
                meadow.name = "Sign sign_meadow";
                meadow.GetComponent<SpriteRenderer>().sprite = Spr("sign_meadow");
                meadow.transform.position = new Vector2(-8f, -10.4f);
            }
        }

        private static void Zones(Transform root)
        {
            GameObject zones = GameObject.Find("Zones");
            if (zones == null)
                return;
            ZoneArea village = null, meadow = null, pines = null;
            foreach (ZoneArea z in zones.GetComponentsInChildren<ZoneArea>(true))
            {
                if (z.name.Contains("Lantern")) village = z;
                else if (z.name.Contains("Stream") || z.name.Contains("Meadow")) meadow = z;
                else if (z.name.Contains("Grove") || z.name.Contains("Pines")) pines = z;
            }
            if (village != null)
            {
                Zone(village, new Vector2(-22f, 0f), new Vector2(16f, 40f), "Lantern Village",
                    "A second fox prowls the village tonight. Sneak past her!");
                GameObject brook = Object.Instantiate(village.gameObject, root);
                brook.name = "Zone 4 Frozen Brook";
                Zone(brook.GetComponent<ZoneArea>(), new Vector2(-11f, 0f), new Vector2(6f, 40f), "Frozen Brook",
                    "The brook is frozen! On ice Pip slides and can't stop fast.");
            }
            if (meadow != null)
            {
                meadow.name = "Zone 2 Snowy Meadow";
                Zone(meadow, new Vector2(11f, -9f), new Vector2(38f, 22f), "Snowy Meadow",
                    "Snowdrifts slow you down, but you can hide in them.\nThe frozen pond is a fast, slippery shortcut.");
            }
            if (pines != null)
            {
                pines.name = "Zone 3 Moonlit Pines";
                Zone(pines, new Vector2(11f, 11f), new Vector2(38f, 18f), "Moonlit Pines",
                    "The pine wall has one narrow gap, right by Hazel's burrow.\nThe long way round is safer.");
            }
            Transform dark = zones.transform.Find("GroveDarkness");
            if (dark != null)
                dark.position = new Vector2(11f, 11.5f);
        }

        private static void Zone(ZoneArea z, Vector2 center, Vector2 size, string title, string tip)
        {
            z.transform.position = center;
            var box = z.GetComponent<BoxCollider2D>();
            if (box != null)
            {
                box.offset = Vector2.zero;
                box.size = size;
            }
            var so = new SerializedObject(z);
            so.FindProperty("zoneName").stringValue = title;
            so.FindProperty("tip").stringValue = tip;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Guide()
        {
            var guide = Object.FindFirstObjectByType<ObjectiveGuide>(FindObjectsInactive.Include);
            if (guide == null)
                return;
            var so = new SerializedObject(guide);
            SerializedProperty stations = so.FindProperty("stations");
            SerializedProperty names = so.FindProperty("recipientNames");
            if (stations == null || names == null)
                return;
            names.arraySize = stations.arraySize;
            for (int i = 0; i < stations.arraySize; i++)
            {
                var zone = stations.GetArrayElementAtIndex(i).objectReferenceValue as StationZone;
                string n = zone == null ? "" : zone.name;
                names.GetArrayElementAtIndex(i).stringValue =
                    n == "Station_1" ? "Mino (Snowy Meadow)" :
                    n == "Station_3" ? "Grandpa Turtle (Moonlit Pines)" :
                    n == "Station_2" ? "Mother Owl (Lantern Village)" : names.GetArrayElementAtIndex(i).stringValue;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
