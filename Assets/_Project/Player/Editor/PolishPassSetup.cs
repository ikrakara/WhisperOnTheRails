using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Delivery;
using WhisperOnTheRails.Player;

namespace WhisperOnTheRails.PlayerEditor
{
    // One click: illustrated intro cards, envelope + train clock top bar, ear noise meter,
    // "Press E" delivery prompt with bigger mailbox zones, and a brighter forest.
    public static class PolishPassSetup
    {
        private const string Sprites = "Assets/_Project/Proto/Sprites/";
        private static readonly string[] NewSprites =
            { "panel_parchment", "panel_dark", "envelope_empty", "envelope_full", "ear", "train_icon", "moon", "keycap", "track_strip" };

        private static readonly Color Ink = new Color(0.25f, 0.17f, 0.12f);

        [MenuItem("Tools/WhisperOnTheRails/Proto/Polish Pass (Cards, Top Bar, Delivery)")]
        public static void Run()
        {
            ImportNewSprites();

            GameObject hudGo = GameObject.Find("ProtoHud");
            GameObject pip = GameObject.Find("Pip");
            var game = Object.FindFirstObjectByType<GameStateManager>();
            if (hudGo == null || pip == null || game == null)
            {
                Debug.LogError("[Polish] Open L1 first (ProtoHud, Pip and GameStateManager needed).");
                return;
            }
            Transform hud = hudGo.transform;
            foreach (string n in new[] { "TopBar", "EarPanel", "PromptPanel", "IntroCards", "KeyBar" })
            {
                Transform old = hud.Find(n);
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);
            }

            var sfx = hudGo.GetComponent<AudioSource>();
            if (sfx == null)
                sfx = PipPrototypeSetup.AddAudio(hudGo, PipPrototypeSetup.sfxGroup);

            IntEventChannel onDelivery = ReadField<IntEventChannel>(Object.FindFirstObjectByType<DeliveryFeedback>(), "onDeliveryCompleted");
            IntEventChannel onTick = ReadField<IntEventChannel>(game, "onTimerTick");

            // Old pieces replaced by the new ones.
            Hide(hud, "NoisePanel");
            Hide(hud, "StoryCard");
            GameObject uiCanvas = GameObject.Find("UI Canvas");
            if (uiCanvas != null)
                foreach (Transform t in uiCanvas.GetComponentsInChildren<Transform>(true))
                    if (t.name == "TimeText")
                        t.gameObject.SetActive(false);

            BuildTopBar(hud, game, onDelivery, onTick, sfx);
            BuildEar(hud, pip.GetComponent<PipNoise>());
            BuildPrompt(hud, pip);
            BuildCards(hud, sfx);
            UpdateHints(hud);
            GrowStationZones();
            Brighten();

            EditorSceneManager.MarkSceneDirty(hudGo.scene);
            EditorSceneManager.SaveScene(hudGo.scene);
            Debug.Log("[Polish] Cards, top bar, ear meter and delivery prompt added. Scene saved.");
        }

        // ---------- pieces ----------

        private static void BuildTopBar(Transform hud, GameStateManager game, IntEventChannel onDelivery, IntEventChannel onTick, AudioSource sfx)
        {
            RectTransform bar = Panel("TopBar", hud, "panel_parchment", new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(640f, 165f));
            var envelopes = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                RectTransform e = Box("Envelope" + i, bar, new Vector2(0.5f, 1f), new Vector2(-80f + 80f * i, -42f), new Vector2(60f, 45f));
                envelopes[i] = e.gameObject.AddComponent<Image>();
                envelopes[i].sprite = Spr("envelope_empty");
            }

            RectTransform track = Box("Track", bar, new Vector2(0.5f, 1f), new Vector2(-20f, -98f), new Vector2(470f, 16f));
            var trackImage = track.gameObject.AddComponent<Image>();
            trackImage.sprite = Spr("track_strip");
            trackImage.type = Image.Type.Tiled;
            trackImage.pixelsPerUnitMultiplier = 0.5f;
            RectTransform train = Box("TrainIcon", track, new Vector2(0.5f, 0.5f), new Vector2(-235f, 12f), new Vector2(56f, 32f));
            train.gameObject.AddComponent<Image>().sprite = Spr("train_icon");
            RectTransform moon = Box("Moon", bar, new Vector2(0.5f, 1f), new Vector2(255f, -92f), new Vector2(40f, 40f));
            moon.gameObject.AddComponent<Image>().sprite = Spr("moon");

            TMP_Text label = Label("Label", bar, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(600f, 36f), 26, Ink);
            label.fontStyle = FontStyles.Bold;

            var top = bar.gameObject.AddComponent<TopBar>();
            PipPrototypeSetup.Set(top, "onDeliveryCompleted", onDelivery);
            PipPrototypeSetup.Set(top, "onTimerTick", onTick);
            PipPrototypeSetup.Set(top, "game", game);
            PipPrototypeSetup.SetArray(top, "envelopes", envelopes);
            PipPrototypeSetup.Set(top, "emptyEnvelope", Spr("envelope_empty"));
            PipPrototypeSetup.Set(top, "fullEnvelope", Spr("envelope_full"));
            PipPrototypeSetup.Set(top, "track", track);
            PipPrototypeSetup.Set(top, "trainIcon", train);
            PipPrototypeSetup.Set(top, "label", label);
            PipPrototypeSetup.Set(top, "audioSource", sfx);
            PipPrototypeSetup.Set(top, "whistle", PipPrototypeSetup.Clip("whistle"));
        }

        private static void BuildEar(Transform hud, PipNoise noise)
        {
            RectTransform panel = Panel("EarPanel", hud, "panel_dark", new Vector2(1f, 1f), new Vector2(-30f, -20f), new Vector2(360f, 96f));
            RectTransform ear = Box("Ear", panel, new Vector2(0f, 0.5f), new Vector2(50f, 0f), new Vector2(52f, 60f));
            var earImage = ear.gameObject.AddComponent<Image>();
            earImage.sprite = Spr("ear");
            TMP_Text caption = Label("Caption", panel, new Vector2(0f, 0.5f), new Vector2(225f, 18f), new Vector2(240f, 30f), 20, new Color(0.85f, 0.82f, 0.95f));
            caption.text = "How loud is Pip?";
            caption.alignment = TextAlignmentOptions.MidlineLeft;
            TMP_Text label = Label("Label", panel, new Vector2(0f, 0.5f), new Vector2(225f, -14f), new Vector2(240f, 36f), 26, Color.white);
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.MidlineLeft;

            var meter = panel.gameObject.AddComponent<EarMeter>();
            PipPrototypeSetup.Set(meter, "noise", noise);
            PipPrototypeSetup.Set(meter, "ear", earImage);
            PipPrototypeSetup.Set(meter, "label", label);
        }

        private static void BuildPrompt(Transform hud, GameObject pip)
        {
            RectTransform panel = Panel("PromptPanel", hud, "panel_dark", new Vector2(0.5f, 0f), new Vector2(0f, 135f), new Vector2(940f, 80f));
            TMP_Text text = Label("Text", panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 60f), 34, new Color(1f, 0.9f, 0.5f));
            text.fontStyle = FontStyles.Bold;
            panel.gameObject.SetActive(false);

            var drop = pip.GetComponent<MailDrop>();
            if (drop == null)
                drop = pip.AddComponent<MailDrop>();
            const string channels = "Assets/_Project/Core/SharedAssets/Channels/";
            var stolen = PipPrototypeSetup.LoadOrCreate<VoidEventChannel>(channels + "OnLetterStolen.asset");
            var returned = PipPrototypeSetup.LoadOrCreate<VoidEventChannel>(channels + "OnLetterReturned.asset");
            var bag = pip.GetComponent<LetterBag>();
            if (bag == null)
                bag = pip.AddComponent<LetterBag>();
            PipPrototypeSetup.Set(bag, "onDeliveryCompleted",
                ReadField<IntEventChannel>(Object.FindFirstObjectByType<DeliveryFeedback>(), "onDeliveryCompleted"));
            PipPrototypeSetup.Set(bag, "onLetterStolen", stolen);
            PipPrototypeSetup.Set(bag, "onLetterReturned", returned);
            PipPrototypeSetup.Set(drop, "bag", bag);

            // Acorns are heard from farther away, so throwing one near Hazel really pulls her.
            PipData pipData = pip.GetComponent<PipMotor>().Data;
            if (pipData != null && pipData.acornNoise < 8f)
            {
                pipData.acornNoise = 8f;
                EditorUtility.SetDirty(pipData);
                AssetDatabase.SaveAssets();
            }

            PipPrototypeSetup.Set(drop, "motor", pip.GetComponent<PipMotor>());
            PipPrototypeSetup.Set(drop, "noise", pip.GetComponent<PipNoise>());
            PipPrototypeSetup.Set(drop, "state", pip.GetComponent<TrainRuntimeState>());
            PipPrototypeSetup.SetArray(drop, "stations", Object.FindObjectsByType<StationZone>(FindObjectsSortMode.InstanceID));
            PipPrototypeSetup.Set(drop, "prompt", text);
            PipPrototypeSetup.Set(drop, "promptRoot", panel.gameObject);
        }

        private static void BuildCards(Transform hud, AudioSource sfx)
        {
            RectTransform root = Box("IntroCards", hud, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.sizeDelta = Vector2.zero;
            root.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.02f, 0.07f, 0.72f);
            root.gameObject.AddComponent<CanvasGroup>();

            RectTransform card = Panel("Card", root, "panel_parchment", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 680f));
            TMP_Text title = Label("Title", card, new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), new Vector2(1000f, 80f), 60, new Color(0.55f, 0.2f, 0.25f));
            title.fontStyle = FontStyles.Bold;
            Image left = Box("Left", card, new Vector2(0.5f, 0.5f), new Vector2(-180f, 70f), new Vector2(260f, 220f)).gameObject.AddComponent<Image>();
            Image right = Box("Right", card, new Vector2(0.5f, 0.5f), new Vector2(180f, 70f), new Vector2(260f, 220f)).gameObject.AddComponent<Image>();
            TMP_Text body = Label("Body", card, new Vector2(0.5f, 0.5f), new Vector2(0f, -145f), new Vector2(980f, 180f), 38, Ink);
            TMP_Text footer = Label("Footer", card, new Vector2(0.5f, 0.5f), new Vector2(0f, -285f), new Vector2(900f, 44f), 28, new Color(0.55f, 0.2f, 0.25f));
            footer.fontStyle = FontStyles.Bold;

            var cards = root.gameObject.AddComponent<IntroCards>();
            var pages = new IntroCards.Page[]
            {
                MakePage("Meet Pip!",
                     "Pip is a little hedgehog postman.\nTonight is the Lantern Festival in the Whisper Woods.",
                     Art("Pip/pip_idle_1"), Spr("envelope_full")),
                MakePage("Deliver 3 invitations",
                     "Follow the yellow arrow to each mailbox.\nStand still and press E. The shy friend will come to you.",
                     Spr("mailbox"), Art("Mino/mino_walk_1")),
                MakePage("Shh... be quiet!",
                     "Sound lights up the dark forest, but Hazel the fox hears it and chases you.\nHold C to sneak. Press Q to throw an acorn and trick her.",
                     Spr("ear"), Art("Hazel/hazel_walk_1")),
                MakePage("Catch the night train!",
                     "The little train at the top of the screen runs toward the moon.\nDeliver everything and get back on the mail train before it leaves!",
                     Spr("mail_train"), Spr("moon")),
            };
            SetPages(cards, pages);
            PipPrototypeSetup.Set(cards, "card", card);
            PipPrototypeSetup.Set(cards, "title", title);
            PipPrototypeSetup.Set(cards, "body", body);
            PipPrototypeSetup.Set(cards, "footer", footer);
            PipPrototypeSetup.Set(cards, "leftImage", left);
            PipPrototypeSetup.Set(cards, "rightImage", right);
            PipPrototypeSetup.Set(cards, "audioSource", sfx);
            PipPrototypeSetup.Set(cards, "pageSound", PipPrototypeSetup.Clip("acorn_pickup"));
            root.SetAsLastSibling();
        }

        // Bottom bar: one key cap per action with a short word under it.
        private static void UpdateHints(Transform hud)
        {
            Hide(hud, "Hints");
            var keys = new (string key, string word)[]
            {
                ("Arrows", "Move"), ("Shift", "Run"), ("C", "Sneak"), ("Space", "Hop"),
                ("Ctrl", "Dash"), ("F", "Whisper"), ("Q", "Throw acorn"), ("E", "Give letter"),
            };
            const float gap = 22f;
            float total = 0f;
            foreach (var k in keys)
                total += Slot(k.key) + gap;
            total += 30f - gap;

            RectTransform bar = Panel("KeyBar", hud, "panel_dark", new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(Mathf.Max(total, 900f), 112f));
            float x = -total / 2f + 15f;
            foreach (var k in keys)
            {
                float w = Width(k.key);
                float slot = Slot(k.key);
                RectTransform cap = Box("Key_" + k.word, bar, new Vector2(0.5f, 0.5f), new Vector2(x + slot / 2f, 16f), new Vector2(w, 56f));
                var img = cap.gameObject.AddComponent<Image>();
                img.sprite = Spr("keycap");
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.6f;
                TMP_Text letter = Label("Key", cap, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(w, 44f), k.key.Length > 1 ? 24 : 30, new Color(0.22f, 0.14f, 0.32f));
                letter.fontStyle = FontStyles.Bold;
                TMP_Text word = Label("Word_" + k.word, bar, new Vector2(0.5f, 0.5f), new Vector2(x + slot / 2f, -33f), new Vector2(slot + gap, 30f), 22, new Color(1f, 0.9f, 0.6f));
                word.text = k.word;
                word.fontStyle = FontStyles.Bold;
                letter.text = k.key;
                word.textWrappingMode = TextWrappingModes.NoWrap;
                x += slot + gap;
            }
        }

        private static float Width(string key) => key.Length <= 1 ? 56f : 34f + key.Length * 15f;
        private static float Slot(string key) => Mathf.Max(Width(key), 118f);

        private static void GrowStationZones()
        {
            foreach (StationZone zone in Object.FindObjectsByType<StationZone>(FindObjectsSortMode.None))
            {
                var box = zone.GetComponent<BoxCollider2D>();
                if (box != null && box.size.x < 5f)
                    box.size = new Vector2(Mathf.Max(box.size.x * 1.8f, 4f), Mathf.Max(box.size.y * 1.8f, 4f));
                var circle = zone.GetComponent<CircleCollider2D>();
                if (circle != null && circle.radius < 2.5f)
                    circle.radius = Mathf.Max(circle.radius * 1.8f, 2.2f);
                EditorUtility.SetDirty(zone.gameObject);
            }
        }

        private static void Brighten()
        {
            foreach (Light2D light in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            {
                if (light.lightType != Light2D.LightType.Global)
                    continue;
                light.intensity = 0.8f;
                light.color = new Color(0.78f, 0.82f, 1f);
                EditorUtility.SetDirty(light);
            }
        }

        // ---------- helpers ----------

        private static void ImportNewSprites()
        {
            foreach (string n in NewSprites)
            {
                string path = Sprites + n + ".png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer == null)
                    continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                if (n.StartsWith("panel_") || n == "keycap")
                    importer.spriteBorder = new Vector4(16f, 16f, 16f, 16f);
                importer.SaveAndReimport();
            }
        }

        private static IntroCards.Page MakePage(string title, string body, Sprite left, Sprite right) =>
            new IntroCards.Page { title = title, body = body, left = left, right = right };

        private static void SetPages(IntroCards cards, IntroCards.Page[] pages)
        {
            var so = new SerializedObject(cards);
            SerializedProperty list = so.FindProperty("pages");
            list.arraySize = pages.Length;
            for (int i = 0; i < pages.Length; i++)
            {
                SerializedProperty p = list.GetArrayElementAtIndex(i);
                p.FindPropertyRelative("title").stringValue = pages[i].title;
                p.FindPropertyRelative("body").stringValue = pages[i].body;
                p.FindPropertyRelative("left").objectReferenceValue = pages[i].left;
                p.FindPropertyRelative("right").objectReferenceValue = pages[i].right;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T ReadField<T>(Object target, string field) where T : Object
        {
            if (target == null)
                return null;
            SerializedProperty p = new SerializedObject(target).FindProperty(field);
            return p != null ? p.objectReferenceValue as T : null;
        }

        private static void Hide(Transform hud, string name)
        {
            Transform t = hud.Find(name);
            if (t != null)
                t.gameObject.SetActive(false);
        }

        private static Sprite Spr(string name) => PipPrototypeSetup.LoadSprite(name);

        private static Sprite Art(string path) =>
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Characters/" + path + ".png");

        private static RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size) =>
            PipPrototypeSetup.UiRect(name, parent, anchor, position, size);

        private static RectTransform Panel(string name, Transform parent, string sprite, Vector2 anchor, Vector2 position, Vector2 size)
        {
            RectTransform rect = Box(name, parent, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Spr(sprite);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1.6f;
            return rect;
        }

        private static TMP_Text Label(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, float fontSize, Color color)
        {
            var text = Box(name, parent, anchor, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }
    }
}
