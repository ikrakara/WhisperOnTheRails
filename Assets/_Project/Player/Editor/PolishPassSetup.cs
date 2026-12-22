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
            { "panel_parchment", "panel_dark", "envelope_empty", "envelope_full", "ear", "train_icon", "moon", "keycap", "track_strip", "map_dot", "arrow_keys", "hint_move", "hint_give", "hint_sneak", "map_house", "tag_burrow", "burrow", "clock" };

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
            foreach (string n in new[] { "TopBar", "EarPanel", "PromptPanel", "IntroCards", "KeyBar", "Minimap", "Banner", "ObjectivePanel", "HealthPanel" })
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
            RemoveWaves(pip);
            BuildMinimap(hud, pip);
            GuardHouseWithHazel();
            BuildPrompt(hud, pip);
            BuildStatus(hud, uiCanvas);
            Hide(hud, "GuideArrow");
            BuildBurrowBeacon(hud, pip);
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
            RectTransform bar = Panel("TopBar", hud, "panel_parchment", new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(820f, 196f));
            var envelopes = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                RectTransform e = Box("Envelope" + i, bar, new Vector2(0.5f, 1f), new Vector2(-180f + 95f * i, -40f), new Vector2(70f, 52f));
                envelopes[i] = e.gameObject.AddComponent<Image>();
                envelopes[i].sprite = Spr("envelope_empty");
            }

            RectTransform track = Box("Track", bar, new Vector2(0.5f, 1f), new Vector2(-95f, -126f), new Vector2(480f, 18f));
            var trackImage = track.gameObject.AddComponent<Image>();
            trackImage.sprite = Spr("track_strip");
            trackImage.type = Image.Type.Tiled;
            trackImage.pixelsPerUnitMultiplier = 0.5f;
            RectTransform train = Box("TrainIcon", track, new Vector2(0.5f, 0.5f), new Vector2(-240f, 14f), new Vector2(72f, 41f));
            train.gameObject.AddComponent<Image>().sprite = Spr("train_icon");
            RectTransform moon = Box("Moon", bar, new Vector2(0.5f, 1f), new Vector2(190f, -118f), new Vector2(50f, 50f));
            moon.gameObject.AddComponent<Image>().sprite = Spr("moon");

            TMP_Text label = Label("Label", bar, new Vector2(0.5f, 0f), new Vector2(-95f, 14f), new Vector2(480f, 36f), 28, Ink);
            label.fontStyle = FontStyles.Bold;
            RectTransform clock = Box("Clock", bar, new Vector2(0.5f, 0.5f), new Vector2(224f, -8f), new Vector2(46f, 46f));
            clock.gameObject.AddComponent<Image>().sprite = Spr("clock");
            TMP_Text timeText = Label("Time", bar, new Vector2(0.5f, 0.5f), new Vector2(318f, -8f), new Vector2(150f, 90f), 54, Ink);
            timeText.fontStyle = FontStyles.Bold;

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
            PipPrototypeSetup.Set(top, "timeText", timeText);
            PipPrototypeSetup.Set(top, "audioSource", sfx);
            PipPrototypeSetup.Set(top, "whistle", PipPrototypeSetup.Clip("whistle"));

            TMP_Text banner = Label("Banner", hud, new Vector2(0.5f, 0.66f), Vector2.zero, new Vector2(1400f, 110f), 60, new Color(1f, 0.85f, 0.35f));
            banner.fontStyle = FontStyles.Bold;
            banner.gameObject.SetActive(false);
            PipPrototypeSetup.Set(top, "banner", banner);
            foreach (Light2D light in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
                if (light.lightType == Light2D.LightType.Global)
                    PipPrototypeSetup.Set(top, "globalLight", light);
        }

        // Noise meter: ear icon, five rising bars (like a volume icon) and one word.
        private static void BuildEar(Transform hud, PipNoise noise)
        {
            RectTransform panel = Panel("EarPanel", hud, "panel_dark", new Vector2(1f, 1f), new Vector2(-24f, -20f), new Vector2(330f, 128f));
            RectTransform ear = Box("Ear", panel, new Vector2(0f, 0.5f), new Vector2(48f, 14f), new Vector2(50f, 58f));
            var earImage = ear.gameObject.AddComponent<Image>();
            earImage.sprite = Spr("ear");

            var bars = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                float h = 16f + i * 11f;
                RectTransform bar = Box("Bar" + i, panel, new Vector2(0f, 0.5f), new Vector2(112f + i * 36f, -6f + h / 2f), new Vector2(26f, h));
                bar.pivot = new Vector2(0.5f, 0.5f);
                bars[i] = bar.gameObject.AddComponent<Image>();
                bars[i].sprite = Spr("keycap");
                bars[i].type = Image.Type.Sliced;
                bars[i].pixelsPerUnitMultiplier = 4f;
            }

            TMP_Text label = Label("Label", panel, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(310f, 30f), 24, Color.white);
            label.fontStyle = FontStyles.Bold;

            var meter = panel.gameObject.AddComponent<EarMeter>();
            PipPrototypeSetup.Set(meter, "noise", noise);
            PipPrototypeSetup.Set(meter, "ear", earImage);
            PipPrototypeSetup.Set(meter, "label", label);
            PipPrototypeSetup.SetArray(meter, "bars", bars);
        }

        private static void Segment(RectTransform track, float from, float to, Color color)
        {
            var seg = new GameObject("Segment", typeof(RectTransform)).GetComponent<RectTransform>();
            seg.SetParent(track, false);
            seg.anchorMin = new Vector2(from, 0f);
            seg.anchorMax = new Vector2(to, 1f);
            seg.offsetMin = new Vector2(1f, 0f);
            seg.offsetMax = new Vector2(-1f, 0f);
            seg.gameObject.AddComponent<Image>().color = color;
        }

        // Top left: one panel with a heart + health bar and an acorn icon + count,
        // and the objective line on its own panel with a letter icon.
        private static void BuildStatus(Transform hud, GameObject uiCanvas)
        {
            // Health: its own panel, heart on the left, the bar lined up with it.
            RectTransform health = Panel("HealthPanel", hud, "panel_dark", new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(400f, 64f));
            health.SetAsFirstSibling();
            Icon(health, "HeartIcon", "heart", new Vector2(38f, -32f), new Vector2(42f, 38f));
            // Own pink bar driven by the same durability events; the old rail HUD bar is hidden.
            MonoBehaviour hudController = null;
            if (uiCanvas != null)
                foreach (MonoBehaviour mb in uiCanvas.GetComponentsInChildren<MonoBehaviour>(true))
                    if (mb.GetType().Name == "HudController")
                        hudController = mb;
            if (uiCanvas != null)
                foreach (Transform t in uiCanvas.GetComponentsInChildren<Transform>(true))
                    if (t.name == "DurabilityBar")
                        t.gameObject.SetActive(false);
            RectTransform track = Box("Track", health, new Vector2(0f, 0.5f), new Vector2(72f, 0f), new Vector2(304f, 26f));
            track.pivot = new Vector2(0f, 0.5f);
            track.anchoredPosition = new Vector2(72f, 0f);
            track.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.08f, 0.14f);
            var fill = new GameObject("Fill", typeof(RectTransform)).GetComponent<RectTransform>();
            fill.SetParent(track, false);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = new Vector2(3f, 3f);
            fill.offsetMax = new Vector2(-3f, -3f);
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = new Color(1f, 0.38f, 0.48f);
            var healthBar = health.gameObject.AddComponent<HealthBar>();
            if (hudController != null)
            {
                var so = new SerializedObject(hudController);
                PipPrototypeSetup.Set(healthBar, "onDurabilityChanged", so.FindProperty("onDurabilityChanged").objectReferenceValue);
                PipPrototypeSetup.Set(healthBar, "onDamaged", so.FindProperty("onDamaged").objectReferenceValue);
            }
            var pipState = Object.FindFirstObjectByType<TrainRuntimeState>();
            if (pipState != null)
            {
                SerializedProperty d = new SerializedObject(pipState).FindProperty("data");
                if (d != null)
                    PipPrototypeSetup.Set(healthBar, "data", d.objectReferenceValue);
            }
            PipPrototypeSetup.Set(healthBar, "fill", fill);
            PipPrototypeSetup.Set(healthBar, "fillImage", fillImage);

            // Acorns: a second, smaller panel under it.
            var acorns = hud.Find("Acorns") as RectTransform;
            if (acorns != null)
            {
                foreach (string n in new[] { "HeartIcon", "AcornIcon" })
                {
                    Transform old = acorns.Find(n);
                    if (old != null)
                        Object.DestroyImmediate(old.gameObject);
                }
                acorns.anchorMin = acorns.anchorMax = acorns.pivot = new Vector2(0f, 1f);
                acorns.anchoredPosition = new Vector2(20f, -92f);
                acorns.sizeDelta = new Vector2(190f, 64f);
                var bg = acorns.GetComponent<Image>();
                bg.sprite = Spr("panel_dark");
                bg.type = Image.Type.Sliced;
                bg.pixelsPerUnitMultiplier = 1.6f;
                bg.color = Color.white;
                Icon(acorns, "AcornIcon", "acorn", new Vector2(38f, -32f), new Vector2(42f, 42f));
                var text = acorns.Find("Text") as RectTransform;
                if (text != null)
                {
                    text.anchorMin = text.anchorMax = text.pivot = new Vector2(0f, 1f);
                    text.anchoredPosition = new Vector2(70f, -12f);
                    text.sizeDelta = new Vector2(110f, 40f);
                    var t = text.GetComponent<TMP_Text>();
                    t.alignment = TextAlignmentOptions.MidlineLeft;
                    t.fontSize = 34;
                    t.fontStyle = FontStyles.Bold;
                    t.color = new Color(1f, 0.9f, 0.6f);
                    t.text = "x 3";
                }
            }

            var objective = hud.Find("Objective") as RectTransform;
            if (objective != null)
            {
                RectTransform panel = Panel("ObjectivePanel", hud, "panel_dark", new Vector2(0f, 1f), new Vector2(20f, -164f), new Vector2(520f, 64f));
                panel.SetSiblingIndex(objective.GetSiblingIndex());
                Icon(panel, "LetterIcon", "envelope_full", new Vector2(40f, -32f), new Vector2(46f, 34f));
                objective.anchorMin = objective.anchorMax = objective.pivot = new Vector2(0f, 1f);
                objective.anchoredPosition = new Vector2(88f, -171f);
                objective.sizeDelta = new Vector2(440f, 50f);
                var t = objective.GetComponent<TMP_Text>();
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.enableAutoSizing = true;
                t.fontSizeMin = 22;
                t.fontSizeMax = 32;
                t.fontSize = 32;
                t.fontStyle = FontStyles.Bold;
                t.color = Color.white;
            }
        }

        private static void BuildBurrowBeacon(Transform hud, GameObject pip)
        {
            GameObject burrow = GameObject.Find("Burrow");
            var bag = pip.GetComponent<LetterBag>();
            if (burrow == null || bag == null)
                return;
            Transform old = burrow.transform.Find("Beacon");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("Beacon");
            root.transform.SetParent(burrow.transform, false);
            var moundGo = new GameObject("Mound");
            moundGo.transform.SetParent(root.transform, false);
            var mound = moundGo.AddComponent<SpriteRenderer>();
            mound.sprite = Spr("burrow");
            mound.sortingOrder = -31700;
            var signGo = new GameObject("Sign");
            signGo.transform.SetParent(root.transform, false);
            signGo.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            var sign = signGo.AddComponent<SpriteRenderer>();
            sign.sprite = Spr("tag_burrow");
            sign.sortingLayerName = "Overlay";
            sign.sortingOrder = 330;
            sign.sharedMaterial = UnlitMaterial();
            sign.enabled = false;
            var dotGo = new GameObject("MapDot");
            dotGo.layer = LayerMask.NameToLayer("Minimap");
            dotGo.transform.SetParent(root.transform, false);
            dotGo.transform.localScale = Vector3.one * 6f;
            var dot = dotGo.AddComponent<SpriteRenderer>();
            dot.sprite = Spr("map_dot");
            dot.color = new Color(1f, 0.2f, 0.25f, 0.9f);
            dot.sortingLayerName = "Overlay";
            dot.sortingOrder = 1200;
            dot.sharedMaterial = UnlitMaterial();
            dot.enabled = false;
            var beacon = root.AddComponent<BurrowBeacon>();
            PipPrototypeSetup.Set(beacon, "bag", bag);
            PipPrototypeSetup.Set(beacon, "sign", sign);
            PipPrototypeSetup.Set(beacon, "mapDot", dot);
            Transform zoneBanner = hud.Find("ZoneBanner");
            if (zoneBanner != null)
                PipPrototypeSetup.Set(beacon, "banner", zoneBanner.GetComponentInChildren<TMP_Text>(true));
        }

        private static void Icon(Transform parent, string name, string sprite, Vector2 position, Vector2 size)
        {
            RectTransform r = Box(name, parent, new Vector2(0f, 1f), position, size);
            r.pivot = new Vector2(0.5f, 0.5f);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = Spr(sprite);
            img.preserveAspect = true;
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
            Image left = Box("Left", card, new Vector2(0.5f, 0.5f), new Vector2(-180f, 95f), new Vector2(240f, 190f)).gameObject.AddComponent<Image>();
            Image right = Box("Right", card, new Vector2(0.5f, 0.5f), new Vector2(180f, 95f), new Vector2(240f, 190f)).gameObject.AddComponent<Image>();
            TMP_Text body = Label("Body", card, new Vector2(0.5f, 0.5f), new Vector2(0f, -180f), new Vector2(980f, 120f), 32, Ink);
            Image keysImage = Box("Keys", card, new Vector2(0.5f, 0.5f), new Vector2(0f, -58f), new Vector2(820f, 96f)).gameObject.AddComponent<Image>();
            Image middle = Box("Middle", card, new Vector2(0.5f, 0.5f), new Vector2(0f, 95f), new Vector2(230f, 180f)).gameObject.AddComponent<Image>();
            TMP_Text footer = Label("Footer", card, new Vector2(0.5f, 0.5f), new Vector2(-440f, -282f), new Vector2(160f, 44f), 26, new Color(0.55f, 0.4f, 0.3f));
            RectTransform key = Box("SpaceKey", card, new Vector2(0.5f, 0.5f), new Vector2(-40f, -280f), new Vector2(190f, 62f));
            var keyImage = key.gameObject.AddComponent<Image>();
            keyImage.sprite = Spr("keycap");
            keyImage.type = Image.Type.Sliced;
            keyImage.pixelsPerUnitMultiplier = 1.6f;
            TMP_Text keyText = Label("Text", key, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(180f, 50f), 30, new Color(0.22f, 0.14f, 0.32f));
            keyText.text = "SPACE";
            keyText.fontStyle = FontStyles.Bold;
            TMP_Text nextLabel = Label("Next", card, new Vector2(0.5f, 0.5f), new Vector2(170f, -282f), new Vector2(200f, 44f), 32, new Color(0.55f, 0.2f, 0.25f));
            nextLabel.fontStyle = FontStyles.Bold;
            nextLabel.alignment = TextAlignmentOptions.MidlineLeft;
            footer.fontStyle = FontStyles.Bold;

            var cards = root.gameObject.AddComponent<IntroCards>();
            var pages = new IntroCards.Page[]
            {
                MakePage("Meet Pip!",
                     "Pip is a little hedgehog postman.\nTonight is the Lantern Festival in the Whisper Woods.",
                     Art("Pip/pip_idle_1"), Spr("envelope_full"), null, Spr("hint_move")),
                MakePage("Deliver 3 invitations",
                     "Mino the squirrel, Grandpa Turtle and Mother Owl are waiting.\nFollow the arrow and the lanterns. At each mailbox press E.",
                     Art("Mino/mino_walk_1"), Art("Owl/owl_awake_1"), Art("Turtle/turtle_walk_1"), Spr("hint_give")),
                MakePage("Shh... be quiet!",
                     "Hazel the fox guards the house in the north and steals letters.\nThrow an acorn (Q) far away: she runs to the sound. Then sneak past with C.",
                     Spr("ear"), Art("Hazel/hazel_walk_1"), null, Spr("hint_sneak")),
                MakePage("Catch the night train!",
                     "Watch the little train at the top: when it reaches the moon, the mail train leaves.\nDeliver all 3 letters and get back on board in time!",
                     Spr("mail_train"), Spr("moon")),
            };
            SetPages(cards, pages);
            PipPrototypeSetup.Set(cards, "card", card);
            PipPrototypeSetup.Set(cards, "title", title);
            PipPrototypeSetup.Set(cards, "body", body);
            PipPrototypeSetup.Set(cards, "footer", footer);
            PipPrototypeSetup.Set(cards, "leftImage", left);
            PipPrototypeSetup.Set(cards, "rightImage", right);
            PipPrototypeSetup.Set(cards, "middleImage", middle);
            PipPrototypeSetup.Set(cards, "keysImage", keysImage);
            PipPrototypeSetup.Set(cards, "nextLabel", nextLabel);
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
                if (k.key == "Arrows")
                {
                    RectTransform icon = Box("Key_Move", bar, new Vector2(0.5f, 0.5f), new Vector2(x + slot / 2f, 16f), new Vector2(84f, 57f));
                    icon.gameObject.AddComponent<Image>().sprite = Spr("arrow_keys");
                    TMP_Text moveWord = Label("Word_Move", bar, new Vector2(0.5f, 0.5f), new Vector2(x + slot / 2f, -33f), new Vector2(slot + gap, 30f), 22, new Color(1f, 0.9f, 0.6f));
                    moveWord.text = "Move";
                    moveWord.fontStyle = FontStyles.Bold;
                    x += slot + gap;
                    continue;
                }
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
        private static float Slot(string key) => key == "Arrows" ? 118f : Mathf.Max(Width(key), 118f);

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

        private static void RemoveWaves(GameObject pip)
        {
            Transform old = pip.transform.Find("SoundWaves");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
        }

        // A second camera sees the whole forest plus big icons on the "Minimap" layer; the main camera skips that layer.
        private static void BuildMinimap(Transform hud, GameObject pip)
        {
            int layer = EnsureLayer("Minimap");
            GameObject oldCam = GameObject.Find("MinimapCamera");
            if (oldCam != null)
                Object.DestroyImmediate(oldCam);
            GameObject oldMarkers = GameObject.Find("MinimapMarkers");
            if (oldMarkers != null)
                Object.DestroyImmediate(oldMarkers);

            const string rtPath = "Assets/_Project/Player/Data/MinimapRT.renderTexture";
            var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);
            if (rt == null)
            {
                rt = new RenderTexture(420, 270, 16) { filterMode = FilterMode.Point };
                AssetDatabase.CreateAsset(rt, rtPath);
            }

            var camGo = new GameObject("MinimapCamera");
            camGo.transform.position = new Vector3(-2f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 20.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.1f, 0.12f);
            cam.cullingMask = ~(1 << LayerMask.NameToLayer("UI"));
            cam.targetTexture = rt;
            cam.depth = -10f;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;

            if (Camera.main != null)
            {
                Camera.main.cullingMask &= ~(1 << layer);
                EditorUtility.SetDirty(Camera.main);
            }

            var markers = new GameObject("MinimapMarkers").transform;
            foreach (StationZone zone in Object.FindObjectsByType<StationZone>(FindObjectsSortMode.None))
            {
                Marker(markers, layer, zone.transform, zone.Station, Spr("map_dot"), 7f, new Color(1f, 0.85f, 0.2f, 0.85f), true);
                Marker(markers, layer, zone.transform, zone.Station, Spr("map_house"), 5f, Color.white, false);
            }
            Marker(markers, layer, pip.transform, null, Spr("map_dot"), 3.4f, new Color(0.4f, 0.85f, 1f), false);
            Marker(markers, layer, pip.transform, null, Art("Pip/pip_idle_1"), 2.6f, Color.white, false);
            GameObject hazel = GameObject.Find("Hazel");
            if (hazel != null)
            {
                Marker(markers, layer, hazel.transform, null, Spr("map_dot"), 3.4f, new Color(1f, 0.3f, 0.3f), false);
                Marker(markers, layer, hazel.transform, null, Art("Hazel/hazel_walk_1"), 2.6f, Color.white, false);
            }
            GameObject door = GameObject.Find("Door");
            if (door != null)
                Marker(markers, layer, door.transform, null, Spr("train_icon"), 3.6f, Color.white, false);

            RectTransform frame = Panel("Minimap", hud, "panel_dark", new Vector2(0f, 0f), new Vector2(20f, 16f), new Vector2(360f, 258f));
            TMP_Text title = Label("Title", frame, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(330f, 28f), 20, new Color(1f, 0.9f, 0.6f));
            title.text = "MAP";
            title.fontStyle = FontStyles.Bold;
            RectTransform view = Box("View", frame, new Vector2(0.5f, 0.5f), new Vector2(0f, -12f), new Vector2(332f, 213f));
            view.gameObject.AddComponent<RawImage>().texture = rt;
        }

        private static void Marker(Transform parent, int layer, Transform target, StationId station, Sprite sprite, float size, Color color, bool pulse)
        {
            var go = new GameObject("Marker_" + target.name);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.position = target.position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingLayerName = "Overlay";
            sr.sortingOrder = 1000 + parent.childCount;
            sr.material = UnlitMaterial();
            if (sprite != null)
            {
                float s = size / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
                go.transform.localScale = Vector3.one * s;
            }
            var marker = go.AddComponent<MinimapMarker>();
            PipPrototypeSetup.Set(marker, "target", target);
            PipPrototypeSetup.Set(marker, "station", station);
            PipPrototypeSetup.Set(marker, "icon", sr);
            PipPrototypeSetup.Set(marker, "pulse", pulse);
        }

        // Hazel now patrols in front of the north house, so the acorn has a clear job: lure her away.
        private static void GuardHouseWithHazel()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "L1")
                return; // L2 keeps Sema's own placement
            var points = new[] { new Vector2(1f, 9.5f), new Vector2(11f, 9.5f), new Vector2(11f, 6.5f), new Vector2(1f, 6.5f) };
            for (int i = 0; i < points.Length; i++)
            {
                GameObject wp = GameObject.Find("Waypoint_" + (i + 1));
                if (wp != null)
                {
                    wp.transform.position = points[i];
                    EditorUtility.SetDirty(wp.transform);
                }
            }
            GameObject hazel = GameObject.Find("Hazel");
            if (hazel != null)
            {
                hazel.transform.position = points[0];
                EditorUtility.SetDirty(hazel.transform);
            }
        }

        private static int EnsureLayer(string name)
        {
            int existing = LayerMask.NameToLayer(name);
            if (existing >= 0)
                return existing;
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tags.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty l = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(l.stringValue))
                {
                    l.stringValue = name;
                    tags.ApplyModifiedPropertiesWithoutUndo();
                    return i;
                }
            }
            Debug.LogError("[Polish] No free layer for " + name);
            return 0;
        }

        private static Material UnlitMaterial()
        {
            const string path = "Assets/_Project/Player/Data/SpriteUnlit.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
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
                importer.spritePixelsPerUnit = n == "tag_burrow" ? 64f : 32f;
                importer.filterMode = n.StartsWith("hint_") ? FilterMode.Bilinear : FilterMode.Point;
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

        private static IntroCards.Page MakePage(string title, string body, Sprite left, Sprite right, Sprite middle = null, Sprite keys = null) =>
            new IntroCards.Page { title = title, body = body, left = left, right = right, middle = middle, keys = keys };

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
                p.FindPropertyRelative("middle").objectReferenceValue = pages[i].middle;
                p.FindPropertyRelative("keys").objectReferenceValue = pages[i].keys;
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
