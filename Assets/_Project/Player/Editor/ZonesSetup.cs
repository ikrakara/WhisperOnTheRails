using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Delivery;
using WhisperOnTheRails.Player;

namespace WhisperOnTheRails.PlayerEditor
{
    // Splits L1 into three sections that get harder one by one, guided by a lantern path:
    // 1 Lantern Village (safe, Mino), 2 Willow Stream (broken bridge, hop the stones, Grandpa Turtle),
    // 3 Whisper Grove (dark, Hazel on guard, Mother Owl). The arrow follows this order.
    public static class ZonesSetup
    {
        private const string Root = "Zones";
        private const float StreamMinX = -14f, StreamMaxX = -11f;

        [MenuItem("Tools/WhisperOnTheRails/Proto/Build Level Zones")]
        public static void Run()
        {
            ImportSprites();
            GameObject hudGo = GameObject.Find("ProtoHud");
            if (hudGo == null || GameObject.Find("Pip") == null)
            {
                Debug.LogError("[Zones] Open L1 first.");
                return;
            }
            GameObject old = GameObject.Find(Root);
            if (old != null)
                Object.DestroyImmediate(old);
            Transform root = new GameObject(Root).transform;

            TMP_Text banner = ZoneBanner(hudGo.transform);
            GameObject bridge = FindInactive("Bridge");
            if (bridge != null)
                bridge.SetActive(true);
            Zone(root, "1 Lantern Village", new Rect(-30f, -20f, 16f, 40f), banner,
                "Lantern Village", "The mail train waits until midnight.\nFind Mino the squirrel and press E!");
            Zone(root, "2 Willow Stream", new Rect(-14f, -20f, 44f, 24f), banner,
                "Willow Stream", "Cross the bridge, or hop over the stones with SPACE.\nWalking in water is slow and noisy.");
            Zone(root, "3 Whisper Grove", new Rect(-10f, 4f, 40f, 16f), banner,
                "Whisper Grove", "Hazel guards this dark grove. Sneak with C,\nor throw an acorn with Q to lure her away.");
            Darkness(root, new Vector2(10f, 12.5f), new Vector2(46f, 19f));
            Sign(root, new Vector2(-17.5f, -10.5f), "sign_village");
            Sign(root, new Vector2(-16.2f, -0.8f), "sign_stream");
            Sign(root, new Vector2(15.5f, 3.2f), "sign_grove");
            Tag("Mino_1", "tag_mino");
            Tag("Mino_3", "tag_turtle");
            Tag("Mino_2", "tag_owl");
            GroundTilemap();
            LanternPath(root);
            Arrival();
            Recipients();
            OrderGuide();
            UpdateCards();

            EditorSceneManager.MarkSceneDirty(hudGo.scene);
            EditorSceneManager.SaveScene(hudGo.scene);
            Debug.Log("[Zones] Three level zones, lantern path and recipients set up. Scene saved.");
        }

        // ---------- sections ----------

        private static void Zone(Transform root, string name, Rect area, TMP_Text banner, string title, string tip)
        {
            var go = new GameObject("Zone " + name);
            go.transform.SetParent(root, false);
            go.transform.position = area.center;
            go.layer = 2; // Ignore Raycast: never blocks sight or the AI grid
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = area.size;
            var zone = go.AddComponent<ZoneArea>();
            PipPrototypeSetup.Set(zone, "zoneName", title);
            PipPrototypeSetup.Set(zone, "tip", tip);
            PipPrototypeSetup.Set(zone, "banner", banner);
        }

        // The bridge is gone: the gap becomes water with three stepping stones and two broken stubs.
        private static void BreakBridge(Transform root)
        {
            GameObject bridge = GameObject.Find("Bridge");
            if (bridge == null)
                return;
            Vector3 c = bridge.transform.position;
            float h = bridge.GetComponent<SpriteRenderer>() != null ? bridge.GetComponent<SpriteRenderer>().size.y : 2.4f;
            bridge.SetActive(false);

            var water = new GameObject("GapWater");
            water.transform.SetParent(root, false);
            water.transform.position = c;
            water.layer = LayerMask.NameToLayer("Obstacle");
            var r = water.AddComponent<SpriteRenderer>();
            r.sprite = PipPrototypeSetup.LoadSprite("water");
            r.drawMode = SpriteDrawMode.Tiled;
            r.size = new Vector2(StreamMaxX - StreamMinX, h);
            r.sortingOrder = -31796; // above the dirt path, so the water does not stop where the sand starts
            var box = water.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(StreamMaxX - StreamMinX - 0.4f, h);
            water.AddComponent<WaterZone>();

            foreach (float x in new[] { -13.3f, -12.5f, -11.7f })
            {
                var stone = new GameObject("Stone");
                stone.transform.SetParent(root, false);
                stone.transform.position = new Vector3(x, c.y + (x == -12.5f ? 0.25f : -0.1f), 0f);
                var sr = stone.AddComponent<SpriteRenderer>();
                sr.sprite = PipPrototypeSetup.LoadSprite("stone");
                sr.sortingOrder = -31790;
                var circle = stone.AddComponent<CircleCollider2D>();
                circle.isTrigger = true;
                circle.radius = 0.45f;
                stone.AddComponent<SafeGround>();
            }
            foreach (float x in new[] { StreamMinX - 0.1f, StreamMaxX + 0.1f })
            {
                var stub = new GameObject("BrokenBridge");
                stub.transform.SetParent(root, false);
                stub.transform.position = new Vector3(x, c.y, 0f);
                stub.transform.rotation = Quaternion.Euler(0f, 0f, x < c.x ? -8f : 8f);
                var sr = stub.AddComponent<SpriteRenderer>();
                sr.sprite = PipPrototypeSetup.LoadSprite("bridge");
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(0.9f, h * 0.8f);
                sr.color = new Color(0.75f, 0.65f, 0.6f);
                sr.sortingOrder = -31780;
            }
        }

        // Soft foam-and-sand edges along both banks, so water blends into the ground.
        private static void Shores(Transform root)
        {
            foreach (float x in new[] { StreamMinX, StreamMaxX })
            {
                var go = new GameObject("Shore");
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(x + (x == StreamMinX ? -0.05f : 0.05f), 0f, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = PipPrototypeSetup.LoadSprite("shore");
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(0.6f, 40f);
                sr.flipX = x == StreamMinX;
                sr.sortingOrder = -31794;
            }
        }

        private static void Darkness(Transform root, Vector2 center, Vector2 size)
        {
            var go = new GameObject("GroveDarkness");
            go.transform.SetParent(root, false);
            go.transform.position = center;
            Sprite sprite = PipPrototypeSetup.LoadSprite("soft_rect");
            go.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = new Color(0.02f, 0.02f, 0.09f, 0.5f);
            sr.sortingLayerName = "Overlay";
            sr.sortingOrder = 400;
            sr.sharedMaterial = Unlit();
        }

        private static void Sign(Transform root, Vector2 p, string sprite)
        {
            var go = new GameObject("Sign " + sprite);
            go.transform.SetParent(root, false);
            go.transform.position = p;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PipPrototypeSetup.LoadSprite(sprite);
            go.AddComponent<SortByY>();
        }

        // A small name tag that floats over a recipient so the player knows who lives where.
        private static void Tag(string npcName, string sprite)
        {
            GameObject npc = GameObject.Find(npcName);
            if (npc == null)
                return;
            Transform old = npc.transform.Find("NameTag");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var go = new GameObject("NameTag");
            go.transform.SetParent(npc.transform, false);
            go.transform.position = npc.transform.position + new Vector3(0f, 1.35f, 0f);
            Vector3 s = npc.transform.lossyScale;
            go.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, Mathf.Abs(s.x)), 1f / Mathf.Max(0.01f, Mathf.Abs(s.y)), 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PipPrototypeSetup.LoadSprite(sprite);
            sr.sortingLayerName = "Overlay";
            sr.sortingOrder = 300;
            sr.sharedMaterial = Unlit();
        }

        // The visible forest floor is the NavGrid Tilemap (one grass tile per cell), the same map the AI uses.
        private static void GroundTilemap()
        {
            var tile = AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.Tile>("Assets/_Project/Player/Data/NavTile.asset");
            GameObject nav = GameObject.Find("NavGrid");
            if (tile == null || nav == null)
                return;
            tile.sprite = PipPrototypeSetup.LoadSprite("ground_grass");
            tile.color = Color.white;
            EditorUtility.SetDirty(tile);
            var renderer = nav.GetComponentInChildren<UnityEngine.Tilemaps.TilemapRenderer>(true);
            if (renderer != null)
            {
                renderer.enabled = true;
                renderer.sortingOrder = -32000;
                EditorUtility.SetDirty(renderer);
            }
            var map = nav.GetComponentInChildren<UnityEngine.Tilemaps.Tilemap>(true);
            if (map != null)
                map.RefreshAllTiles();
            GameObject world = GameObject.Find("World");
            Transform ground = world != null ? world.transform.Find("Ground") : null;
            if (ground != null && ground.GetComponent<SpriteRenderer>() != null)
                ground.GetComponent<SpriteRenderer>().enabled = false;
            AssetDatabase.SaveAssets();
        }

        // Warm lanterns from the train to each house in story order: the layout shows the way.
        private static void LanternPath(Transform root)
        {
            var path = new Transform[1];
            path[0] = new GameObject("LanternPath").transform;
            path[0].SetParent(root, false);
            Vector2[] points =
            {
                new Vector2(-18.6f, -10f), new Vector2(-21.4f, -5f), new Vector2(-18.6f, 0f), new Vector2(-21.4f, 5f),
                new Vector2(-15.8f, -4.6f), new Vector2(-9.5f, -0.4f), new Vector2(-3.5f, -2.4f), new Vector2(3f, 2.6f),
                new Vector2(9f, 0.8f), new Vector2(15f, -2.6f), new Vector2(19.5f, -4.6f),
                new Vector2(17.5f, 2.2f), new Vector2(13f, 5.6f), new Vector2(9.2f, 8.8f),
            };
            for (int i = 0; i < points.Length; i++)
            {
                bool grove = points[i].y > 4f;
                var lamp = new GameObject("Lantern");
                lamp.transform.SetParent(path[0], false);
                lamp.transform.position = points[i];
                var sr = lamp.AddComponent<SpriteRenderer>();
                sr.sprite = PipPrototypeSetup.LoadSprite("lamp");
                lamp.AddComponent<SortByY>();
                var light = new GameObject("Light").AddComponent<Light2D>();
                light.transform.SetParent(lamp.transform, false);
                light.transform.localPosition = new Vector3(0f, 1.05f, 0f);
                light.lightType = Light2D.LightType.Point;
                light.pointLightOuterRadius = grove ? 3f : 4.2f;
                light.pointLightInnerRadius = 0.5f;
                light.intensity = grove ? 0.7f : 1f;
                light.color = grove ? new Color(0.6f, 0.8f, 1f) : new Color(1f, 0.8f, 0.5f);
            }
        }

        private static void Arrival()
        {
            GameObject train = GameObject.Find("MailTrain");
            GameObject pip = GameObject.Find("Pip");
            if (train == null || pip == null)
                return;
            var arrival = train.GetComponent<TrainArrival>();
            if (arrival == null)
                arrival = train.AddComponent<TrainArrival>();
            var boarding = Object.FindFirstObjectByType<TrainBoarding>();
            PipPrototypeSetup.Set(arrival, "train", train.transform);
            PipPrototypeSetup.Set(arrival, "door", train.transform.Find("Door"));
            PipPrototypeSetup.Set(arrival, "pip", pip);
            if (boarding != null)
            {
                var so = new SerializedObject(boarding);
                PipPrototypeSetup.Set(arrival, "audioSource", so.FindProperty("audioSource").objectReferenceValue);
                PipPrototypeSetup.Set(arrival, "steam", so.FindProperty("steam").objectReferenceValue);
            }
            PipPrototypeSetup.Set(arrival, "whistle", PipPrototypeSetup.Clip("whistle"));

            Transform door = train.transform.Find("Door");
            if (door == null)
                return;
            Transform oldBeacon = door.Find("Beacon");
            if (oldBeacon != null)
                Object.DestroyImmediate(oldBeacon.gameObject);
            var beacon = new GameObject("Beacon");
            beacon.transform.SetParent(door, false);
            beacon.transform.localPosition = new Vector3(0f, 2.4f, 0f);
            var sr = beacon.AddComponent<SpriteRenderer>();
            sr.sprite = PipPrototypeSetup.LoadSprite("tag_board");
            sr.sortingLayerName = "Overlay";
            sr.sortingOrder = 320;
            sr.sharedMaterial = Unlit();
            var glow = new GameObject("Glow").AddComponent<Light2D>();
            glow.transform.SetParent(beacon.transform, false);
            glow.lightType = Light2D.LightType.Point;
            glow.pointLightOuterRadius = 3.5f;
            glow.color = new Color(1f, 0.85f, 0.4f);
            var bb = beacon.AddComponent<BoardingBeacon>();
            PipPrototypeSetup.Set(bb, "game", Object.FindFirstObjectByType<GameStateManager>());
            PipPrototypeSetup.Set(bb, "sign", sr);
            PipPrototypeSetup.Set(bb, "glow", glow);
        }

        // Station 3 is Grandpa Turtle (slow), station 2 is Mother Owl; both stay ShyNPC recipients.
        private static void Recipients()
        {
            Dress("Mino_3", null, "Turtle_NPCData"); // Sema's walk animation gives it turtle frames
            Dress("Mino_2", ArtAt("Art/Characters/Owl/owl_awake_1"), null);
        }

        private static void Dress(string npcName, Sprite sprite, string dataName)
        {
            GameObject npc = GameObject.Find(npcName);
            if (npc == null)
                return;
            if (sprite != null)
            {
                // A fixed look (Mother Owl): no Mino frames from the walk animator.
                foreach (Animator a in npc.GetComponentsInChildren<Animator>(true))
                    a.enabled = false;
                foreach (MonoBehaviour mb in npc.GetComponentsInChildren<MonoBehaviour>(true))
                    if (mb.GetType().Name == "SpriteFrameAnimator")
                        mb.enabled = false;
                SpriteRenderer sr = npc.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null)
                {
                    sr.sprite = sprite;
                    EditorUtility.SetDirty(sr);
                }
            }
            if (dataName == null)
                return;
            string[] found = AssetDatabase.FindAssets(dataName + " t:ScriptableObject");
            if (found.Length == 0)
                return;
            Object data = AssetDatabase.LoadAssetAtPath<Object>(AssetDatabase.GUIDToAssetPath(found[0]));
            foreach (MonoBehaviour mb in npc.GetComponents<MonoBehaviour>())
            {
                var so = new SerializedObject(mb);
                SerializedProperty p = so.FindProperty("data");
                if (p != null && p.propertyType == SerializedPropertyType.ObjectReference)
                {
                    p.objectReferenceValue = data;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static void OrderGuide()
        {
            var guide = Object.FindFirstObjectByType<ObjectiveGuide>();
            if (guide == null)
                return;
            StationZone s1 = Station("Station_1"), s2 = Station("Station_2"), s3 = Station("Station_3");
            PipPrototypeSetup.SetArray(guide, "stations", new Object[] { s1, s3, s2 });
            var so = new SerializedObject(guide);
            SerializedProperty names = so.FindProperty("recipientNames");
            string[] values = { "Mino (Lantern Village)", "Grandpa Turtle (Willow Stream)", "Mother Owl (Whisper Grove)" };
            names.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                names.GetArrayElementAtIndex(i).stringValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void UpdateCards()
        {
            var cards = Object.FindFirstObjectByType<IntroCards>(FindObjectsInactive.Include);
            if (cards == null)
                return;
            var so = new SerializedObject(cards);
            SerializedProperty page = so.FindProperty("pages").GetArrayElementAtIndex(1);
            page.FindPropertyRelative("title").stringValue = "Deliver 3 invitations";
            page.FindPropertyRelative("body").stringValue =
                "Mino the squirrel, Grandpa Turtle and Mother Owl are waiting.\nFollow the arrow and the lanterns. At each mailbox press E.";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- helpers ----------

        private static TMP_Text ZoneBanner(Transform hud)
        {
            Transform old = hud.Find("ZoneBanner");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            RectTransform rect = PipPrototypeSetup.UiRect("ZoneBanner", hud, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(1400f, 200f));
            // A dark rounded backing so the message reads on any background.
            var back = PipPrototypeSetup.UiRect("Back", rect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300f, 190f));
            var backImage = back.gameObject.AddComponent<UnityEngine.UI.Image>();
            backImage.sprite = PipPrototypeSetup.LoadSprite("panel_dark");
            backImage.type = UnityEngine.UI.Image.Type.Sliced;
            backImage.pixelsPerUnitMultiplier = 1.6f;
            var label = PipPrototypeSetup.UiRect("Text", rect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1260f, 180f));
            var text = label.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = 56;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(1f, 0.92f, 0.7f);
            rect.gameObject.SetActive(false);
            return text;
        }

        private static GameObject FindInactive(string name)
        {
            foreach (Transform t in Resources.FindObjectsOfTypeAll<Transform>())
                if (t.name == name && t.gameObject.scene.IsValid())
                    return t.gameObject;
            return null;
        }

        private static StationZone Station(string name)
        {
            GameObject go = GameObject.Find(name);
            return go != null ? go.GetComponent<StationZone>() : null;
        }

        private static Sprite ArtAt(string path) =>
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/" + path + ".png");

        private static Material Unlit() =>
            AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Player/Data/SpriteUnlit.mat");

        private static void ImportSprites()
        {
            foreach (string n in new[] { "turtle_1", "turtle_2", "sign", "soft_rect", "sign_village", "sign_stream", "sign_grove", "tag_mino", "tag_turtle", "tag_owl", "shore", "tag_board" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/_Project/Proto/Sprites/" + n + ".png");
                if (importer == null)
                    continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = n == "soft_rect" || n.StartsWith("sign_") ? 64f : n == "tag_board" ? 64f : n.StartsWith("tag_") ? 48f : 32f;
                importer.filterMode = n == "soft_rect" ? FilterMode.Bilinear : FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)(n.StartsWith("sign") ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }
    }
}
