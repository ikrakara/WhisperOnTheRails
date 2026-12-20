using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Delivery;
using WhisperOnTheRails.Interactables;
using WhisperOnTheRails.Rail;
using WhisperOnTheRails.Train;
using WhisperOnTheRails.UI;

namespace WhisperOnTheRails.DebugTools
{
    // Editor-only tool: builds Train.prefab, L1_Rails/L2_Rails prefabs, the L1 and L2 scenes, the main menu
    // and the build scene list from the systems tested in the sandbox. Existing prefabs are reused (GUIDs stay).
    // Grey-box layout only; Sema's World prefabs and NPCs replace the temporary recipients later.
    public static class GameSceneBuilder
    {
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string TrainPrefabPath = "Assets/_Project/Train/Prefabs/Train.prefab";
        private const string RailsFolder = "Assets/_Project/Rail/Prefabs";
        private const string UnlitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string TempRecipientsName = "TEMP_RecipientDummies_RemoveWhenWorldIsIn";
        private const float CameraSize = 11.25f;   // 640x360 at 16 px per unit

        private static readonly Vector2[] Loop =
        {
            new Vector2(-16f, 8f), new Vector2(16f, 8f), new Vector2(16f, -8f), new Vector2(-16f, -8f)
        };

        private class LevelLayout
        {
            public string SceneName;
            public string RailsName;
            public string LevelDataName;
            public Vector2[] Stations;
            public Vector2[] Barriers;
            public Vector2[] Branches;
            public Vector2[] Acorns;
        }

        private static readonly LevelLayout L1 = new LevelLayout
        {
            SceneName = "L1", RailsName = "L1_Rails", LevelDataName = "LevelData_L1",
            Stations = new[] { new Vector2(0f, 8f), new Vector2(16f, 0f), new Vector2(0f, -8f) },
            Barriers = new[] { new Vector2(-8f, -8f) },
            Branches = new Vector2[0],
            Acorns = new[] { new Vector2(-16f, 0f) }
        };

        private static readonly LevelLayout L2 = new LevelLayout
        {
            SceneName = "L2", RailsName = "L2_Rails", LevelDataName = "LevelData_L2",
            Stations = new[] { new Vector2(0f, 8f), new Vector2(16f, 0f), new Vector2(0f, -8f), new Vector2(-16f, 0f) },
            Barriers = new[] { new Vector2(8f, -8f), new Vector2(-8f, -8f) },
            Branches = new[] { new Vector2(16f, 4f) },
            Acorns = new[] { new Vector2(-16f, 4f) }
        };

        private static Sprite square;
        private static Material unlit;

        [MenuItem("Tools/WhisperOnTheRails/Build/Build Game Scenes (Train, Rails, L1, L2, MainMenu)")]
        private static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            if (!EditorUtility.DisplayDialog("Build game scenes",
                "This creates (or rebuilds) L1.unity and L2.unity and sets up MainMenu. Existing prefabs are reused. Continue?",
                "Build", "Cancel"))
            {
                return;
            }

            square = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);

            GameObject trainPrefab = EnsureTrainPrefab();
            BuildLevel(L1, trainPrefab);
            BuildLevel(L2, trainPrefab);
            BuildMainMenu();
            SetBuildScenes();

            EditorSceneManager.OpenScene($"{ScenesFolder}/MainMenu.unity");
            Debug.Log("[GameSceneBuilder] Done: Train.prefab, L1_Rails, L2_Rails, L1, L2, MainMenu, build list (MainMenu, L1, L2).");
        }

        // ---------- Train prefab ----------

        private static GameObject EnsureTrainPrefab()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(TrainPrefabPath);
            if (existing != null)
            {
                return existing;
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject train = new GameObject("Train");
            train.layer = LayerMask.NameToLayer("Train");

            Rigidbody2D body = train.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            BoxCollider2D box = train.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.4f, 0.9f);

            GameObject visual = new GameObject("TrainVisual");
            visual.layer = train.layer;
            visual.transform.SetParent(train.transform, false);
            SpriteRenderer renderer = AddSprite(visual, new Vector2(1.4f, 0.9f), new Color(0.18f, 0.16f, 0.15f), "Characters");

            TrainRuntimeState state = train.AddComponent<TrainRuntimeState>();
            Set(state, "anchor", Asset<TrainAnchor>("TrainAnchor"));
            Set(state, "data", Asset<TrainData>("TrainData"));
            train.AddComponent<TrainInput>();
            TrainMovement movement = train.AddComponent<TrainMovement>();
            Set(movement, "data", Asset<TrainData>("TrainData"));
            Set(movement, "onEmergencyBrake", Asset<VoidEventChannel>("OnEmergencyBrake"));
            TrainJump jump = train.AddComponent<TrainJump>();
            Set(jump, "data", Asset<TrainData>("TrainData"));
            Set(jump, "visual", visual.transform);
            Set(jump, "onJump", Asset<VoidEventChannel>("OnJump"));
            TrainHorn horn = train.AddComponent<TrainHorn>();
            Set(horn, "onHorn", Asset<VoidEventChannel>("OnHorn"));
            TrainDurability durability = train.AddComponent<TrainDurability>();
            Set(durability, "data", Asset<TrainData>("TrainData"));
            Set(durability, "blinkRenderer", renderer);
            Set(durability, "onDamaged", Asset<IntEventChannel>("OnDamaged"));
            Set(durability, "onDurabilityChanged", Asset<IntEventChannel>("OnDurabilityChanged"));
            train.AddComponent<TrainInteractor>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(train, TrainPrefabPath);
            UnityEngine.Object.DestroyImmediate(train);
            return prefab;
        }

        // ---------- Rails prefab ----------

        private static GameObject EnsureRailsPrefab(LevelLayout layout)
        {
            string path = $"{RailsFolder}/{layout.RailsName}.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
            {
                return existing;
            }

            GameObject root = new GameObject(layout.RailsName);
            DeliveryTracker tracker = root.AddComponent<DeliveryTracker>();
            Set(tracker, "onDeliveryCompleted", Asset<IntEventChannel>("OnDeliveryCompleted"));

            GameObject pathGo = new GameObject("RailPath");
            pathGo.transform.SetParent(root.transform, false);
            for (int i = 0; i < Loop.Length; i++)
            {
                GameObject waypoint = new GameObject($"WP_{i}");
                waypoint.transform.SetParent(pathGo.transform, false);
                waypoint.transform.position = Loop[i];
            }
            RailPath railPath = pathGo.AddComponent<RailPath>();
            AddRailLine(pathGo);

            for (int i = 0; i < layout.Stations.Length; i++)
            {
                GameObject station = Box($"Station_{i + 1}", root.transform, layout.Stations[i], new Vector2(2.5f, 2.5f),
                    new Color(0.56f, 0.70f, 0.60f, 0.6f), "Sensor", "Rails");
                StationZone zone = station.AddComponent<StationZone>();
                Set(zone, "station", Asset<StationId>($"Station_{i + 1}"));
                Set(zone, "onTrainStoppedAtStation", Asset<StationEventChannel>("OnTrainStoppedAtStation"));
                Set(zone, "tracker", tracker);
            }

            for (int i = 0; i < layout.Barriers.Length; i++)
            {
                CreateBarrier($"SwitchBarrier_{i + 1}", root.transform, layout.Barriers[i], railPath);
            }

            for (int i = 0; i < layout.Branches.Length; i++)
            {
                GameObject branch = Box($"FallingBranch_{i + 1}", root.transform, layout.Branches[i], new Vector2(1.6f, 0.4f),
                    new Color(0.64f, 0.34f, 0.23f), "Hazard", "Characters");
                FallingBranch falling = branch.AddComponent<FallingBranch>();
                Set(falling, "anchor", Asset<TrainAnchor>("TrainAnchor"));
            }

            for (int i = 0; i < layout.Acorns.Length; i++)
            {
                GameObject acorn = Box($"Acorn_{i + 1}", root.transform, layout.Acorns[i], new Vector2(0.7f, 0.7f),
                    new Color(0.90f, 0.80f, 0.69f), "Interactable", "Characters");
                AcornPickup pickup = acorn.AddComponent<AcornPickup>();
                Set(pickup, "onPickup", Asset<VoidEventChannel>("OnPickup"));
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void CreateBarrier(string objectName, Transform parent, Vector2 position, RailPath railPath)
        {
            GameObject barrier = new GameObject(objectName);
            barrier.transform.SetParent(parent, false);
            barrier.transform.position = position;
            barrier.layer = LayerMask.NameToLayer("Hazard");

            // The train comes from the right on the bottom side, so the stop zone is on the +x side of the gate.
            BoxCollider2D zone = barrier.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.offset = new Vector2(0.9f, 0f);
            zone.size = new Vector2(1.8f, 1.2f);

            GameObject gate = new GameObject("Gate");
            gate.layer = barrier.layer;
            gate.transform.SetParent(barrier.transform, false);
            SpriteRenderer gateRenderer = AddSprite(gate, new Vector2(0.4f, 1.8f), Color.white, "Characters");

            SwitchBarrier switchBarrier = barrier.AddComponent<SwitchBarrier>();
            Set(switchBarrier, "railPath", railPath);
            Set(switchBarrier, "gateRenderer", gateRenderer);
        }

        private static void AddRailLine(GameObject pathGo)
        {
            LineRenderer line = pathGo.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = true;
            line.positionCount = Loop.Length;
            for (int i = 0; i < Loop.Length; i++)
            {
                line.SetPosition(i, Loop[i]);
            }
            line.startWidth = 0.3f;
            line.endWidth = 0.3f;
            line.sharedMaterial = unlit;
            line.startColor = new Color(0.25f, 0.35f, 0.30f);
            line.endColor = new Color(0.25f, 0.35f, 0.30f);
            line.sortingLayerName = "Rails";
        }

        // ---------- Level scenes ----------

        private static void BuildLevel(LevelLayout layout, GameObject trainPrefab)
        {
            GameObject railsPrefab = EnsureRailsPrefab(layout);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera(new Color(0.97f, 0.95f, 0.92f));

            LevelData level = Asset<LevelData>(layout.LevelDataName);
            GameObject managers = new GameObject("Managers");
            GameStateManager gameState = managers.AddComponent<GameStateManager>();
            Set(gameState, "level", level);
            Set(gameState, "onStateChanged", Asset<GameStateEventChannel>("OnStateChanged"));
            Set(gameState, "onDeliveryCompleted", Asset<IntEventChannel>("OnDeliveryCompleted"));
            Set(gameState, "onDurabilityChanged", Asset<IntEventChannel>("OnDurabilityChanged"));
            Set(gameState, "onTimerTick", Asset<IntEventChannel>("OnTimerTick"));
            LevelTimer timer = managers.AddComponent<LevelTimer>();
            Set(timer, "level", level);
            Set(timer, "onTimerTick", Asset<IntEventChannel>("OnTimerTick"));
            Set(timer, "onPickup", Asset<VoidEventChannel>("OnPickup"));

            PrefabUtility.InstantiatePrefab(railsPrefab, scene);
            PrefabUtility.InstantiatePrefab(trainPrefab, scene);

            // Reuse the tested sandbox builders for the HUD (with EventSystem) and the panels.
            EditorApplication.ExecuteMenuItem("Tools/WhisperOnTheRails/Sandbox/Setup HUD Test");
            EditorApplication.ExecuteMenuItem("Tools/WhisperOnTheRails/Sandbox/Setup Panels Test");

            // Temporary recipients until Sema's World prefab (with the real NPCs) is in this scene.
            GameObject temp = new GameObject(TempRecipientsName);
            for (int i = 0; i < layout.Stations.Length; i++)
            {
                GameObject recipient = new GameObject($"Recipient_Station_{i + 1}");
                recipient.transform.SetParent(temp.transform, false);
                recipient.transform.position = layout.Stations[i];
                RecipientDummy dummy = recipient.AddComponent<RecipientDummy>();
                Set(dummy, "station", Asset<StationId>($"Station_{i + 1}"));
            }

            EditorSceneManager.SaveScene(scene, $"{ScenesFolder}/{layout.SceneName}.unity");
        }

        private static void CreateCamera(Color background)
        {
            GameObject cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = CameraSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            cameraGo.AddComponent<AudioListener>();
        }

        // ---------- Main menu ----------

        private static void BuildMainMenu()
        {
            Scene scene = EditorSceneManager.OpenScene($"{ScenesFolder}/MainMenu.unity");
            if (UnityEngine.Object.FindFirstObjectByType<MainMenuController>() != null)
            {
                return;
            }

            GameObject canvasGo = new GameObject("UI Canvas", typeof(RectTransform));
            canvasGo.layer = LayerMask.NameToLayer("UI");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject background = Rect("Background", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            background.AddComponent<Image>().color = new Color(0.56f, 0.70f, 0.60f);

            Text("Title", canvasGo.transform, new Vector2(0f, 300f), new Vector2(1400f, 160f), 110f, "Whisper on the Rails");
            Text("Tagline", canvasGo.transform, new Vector2(0f, 180f), new Vector2(1400f, 80f), 40f,
                "Arrive too loud and Mino hides. Arrive too slow and Hazel strikes.");
            Button play = MenuButton(canvasGo.transform, "Play", new Vector2(0f, -20f));
            Button quit = MenuButton(canvasGo.transform, "Quit", new Vector2(0f, -140f));
            Text("Controls", canvasGo.transform, new Vector2(0f, -380f), new Vector2(1600f, 120f), 30f,
                "W/S throttle   Space jump   H horn   E deliver   Left Shift brake   Esc pause   F1 AI overlay");

            MainMenuController controller = canvasGo.AddComponent<MainMenuController>();
            Set(controller, "playButton", play);
            Set(controller, "quitButton", quit);

            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("EventSystem");
                eventSystem.AddComponent<EventSystem>();
                eventSystem.AddComponent<InputSystemUIInputModule>();
            }

            EditorSceneManager.SaveScene(scene);
        }

        private static void SetBuildScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{ScenesFolder}/MainMenu.unity", true),
                new EditorBuildSettingsScene($"{ScenesFolder}/L1.unity", true),
                new EditorBuildSettingsScene($"{ScenesFolder}/L2.unity", true)
            };
        }

        // ---------- Helpers ----------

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

        // Sprite drawn at the given world size; the collider (if any) is sized separately, so scale stays 1.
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

        private static GameObject Rect(string objectName, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(objectName, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return go;
        }

        private static TMP_Text Text(string objectName, Transform parent, Vector2 position, Vector2 size, float fontSize, string content)
        {
            GameObject go = Rect(objectName, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
            TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.18f, 0.16f, 0.15f);
            return text;
        }

        private static Button MenuButton(Transform parent, string label, Vector2 position)
        {
            GameObject go = Rect(label + "Button", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(460f, 90f));
            Image image = go.AddComponent<Image>();
            image.color = new Color(0.97f, 0.95f, 0.92f);
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.90f, 0.80f, 0.69f);
            colors.selectedColor = new Color(0.90f, 0.80f, 0.69f);
            button.colors = colors;
            Text("Label", go.transform, Vector2.zero, new Vector2(460f, 90f), 44f, label);
            return button;
        }

        private static void Set(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null)
            {
                Debug.LogWarning($"[GameSceneBuilder] Property '{property}' not found on {target.GetType().Name}.");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static readonly Dictionary<string, UnityEngine.Object> AssetCache = new Dictionary<string, UnityEngine.Object>();

        private static T Asset<T>(string assetName) where T : UnityEngine.Object
        {
            string key = typeof(T).Name + "/" + assetName;
            if (AssetCache.TryGetValue(key, out UnityEngine.Object cached) && cached != null)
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
            Debug.LogWarning($"[GameSceneBuilder] Asset '{assetName}' ({typeof(T).Name}) not found.");
            return null;
        }
    }
}
