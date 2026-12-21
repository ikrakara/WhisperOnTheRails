using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using WhisperOnTheRails.AI;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Data;
using WhisperOnTheRails.Delivery;
using WhisperOnTheRails.Player;
using WhisperOnTheRails.Train;
using WhisperOnTheRails.UI;

namespace WhisperOnTheRails.PlayerEditor
{
    // Turns the open L1 scene into the forest level: removes the rails and the train,
    // keeps Managers, UI and the AI overlay, and adds the forest, Pip, three stations with Mino
    // and Hazel. Pip uses TrainRuntimeState through PipAiBridge, so the NPC AI works unchanged.
    // Running it again rebuilds the forest part.
    public static class PipLevelSetup
    {
        private const string LevelScene = "L1";
        private const string DataFolder = "Assets/_Project/Player/Data";

        private static readonly Vector2 PipStart = new Vector2(-24f, -14f);
        private static readonly Vector2[] StationPositions = { new Vector2(-18f, 10f), new Vector2(6f, 13f), new Vector2(22f, -8f) };
        private static readonly Color[] MinoTints = { Color.white, new Color(0.8f, 0.9f, 1f), new Color(0.85f, 1f, 0.85f) };
        private static readonly Vector2[] HazelRoute = { new Vector2(-6f, -2f), new Vector2(8f, -5f), new Vector2(4f, -13f), new Vector2(-10f, -10f) };
        private static readonly Vector2 HazelBurrow = new Vector2(14f, 3f);
        private static readonly Vector2[] FleePoints = { new Vector2(-24f, 15f), new Vector2(24f, 14f), new Vector2(24f, -15f) };

        private static readonly string[] RemovedRoots = { "L1_Rails", "Train", "Main Camera", "World", "Pip", "CameraRig", "Post Volume",
            "NoiseRings", "Ambience", "ProtoHud", "NavGrid", "Stations", "NPCs", "Global Light 2D" };

        [MenuItem("Tools/WhisperOnTheRails/Proto/Convert L1 To Forest Level")]
        public static void Convert()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.name != LevelScene)
            {
                Debug.LogError("[PipLevelSetup] Open " + LevelScene + " first. This tool only edits " + LevelScene + ".");
                return;
            }
            if (!EditorUtility.DisplayDialog("Convert L1", "This removes the rails and the train from L1 and builds the forest level. Continue?", "Convert", "Cancel"))
                return;

            PipPrototypeSetup.Kit kit = PipPrototypeSetup.PrepareAssets();
            EnableCollisions();
            RemoveOldObjects(scene);

            // Keep stations, routes and the start area free of trees.
            PipPrototypeSetup.ClearZones.Clear();
            AddZone(PipStart, 4f);
            foreach (Vector2 p in StationPositions) AddZone(p, 6.5f);
            foreach (Vector2 p in HazelRoute) AddZone(p, 2f);
            AddZone(HazelBurrow, 2f);
            foreach (Vector2 p in FleePoints) AddZone(p, 2f);

            var random = new System.Random(7);
            var taken = new List<Vector2>();
            PipPrototypeSetup.BuildForest(kit.onNoise, kit.acornPrefab, random, taken);

            GridBuilder grid = BuildNavGrid();
            GameObject pip = BuildLevelPip(kit);
            BuildCamera(kit, pip.transform);
            List<Transform> markers = BuildStationsAndMinos(grid);
            markers.AddRange(BuildHazel(grid));
            PipPrototypeSetup.SetArray(grid, "markers", markers.ToArray());

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[PipLevelSetup] L1 is now the forest level. Press Play.");
        }

        private static void AddZone(Vector2 p, float radius) => PipPrototypeSetup.ClearZones.Add(new Vector4(p.x, p.y, radius, 0f));

        private static void EnableCollisions()
        {
            int train = LayerMask.NameToLayer("Train");
            int obstacle = LayerMask.NameToLayer("Obstacle");
            int def = LayerMask.NameToLayer("Default");
            if (train < 0 || obstacle < 0)
            {
                Debug.LogError("[PipLevelSetup] Layers Train and Obstacle are needed.");
                return;
            }
            Physics2D.IgnoreLayerCollision(train, obstacle, false);
            Physics2D.IgnoreLayerCollision(train, def, false);
            Physics2D.IgnoreLayerCollision(def, obstacle, false);
        }

        private static void RemoveOldObjects(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                bool remove = System.Array.IndexOf(RemovedRoots, root.name) >= 0 || root.name.StartsWith("TEMP_RecipientDummies");
                if (!remove)
                {
                    var light = root.GetComponent<Light2D>();
                    remove = light != null && light.lightType == Light2D.LightType.Global;
                }
                if (remove)
                {
                    Object.DestroyImmediate(root);
                    continue;
                }
                foreach (ControlHints hints in root.GetComponentsInChildren<ControlHints>(true))
                    hints.gameObject.SetActive(false);
            }
        }

        // ---------- AI grid ----------

        private static GridBuilder BuildNavGrid()
        {
            var root = new GameObject("NavGrid");
            root.AddComponent<Grid>().cellSize = new Vector3(1f, 1f, 0f);
            var groundGo = new GameObject("Ground");
            groundGo.transform.SetParent(root.transform, false);
            var tilemap = groundGo.AddComponent<Tilemap>();
            var tilemapRenderer = groundGo.AddComponent<TilemapRenderer>();
            tilemapRenderer.enabled = false; // only used for the AI grid, the forest ground is drawn by sprites

            string tilePath = DataFolder + "/NavTile.asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = PipPrototypeSetup.LoadSprite("soft_circle");
                AssetDatabase.CreateAsset(tile, tilePath);
            }
            for (int x = -30; x < 30; x++)
                for (int y = -20; y < 20; y++)
                    tilemap.SetTile(new Vector3Int(x, y, 0), tile);

            var grid = root.AddComponent<GridBuilder>();
            PipPrototypeSetup.Set(grid, "groundTilemap", tilemap);
            PipPrototypeSetup.Set(grid, "blockingMask", LayerMask.GetMask("Obstacle"));
            return grid;
        }

        // ---------- Pip ----------

        private static GameObject BuildLevelPip(PipPrototypeSetup.Kit kit)
        {
            GameObject pip = PipPrototypeSetup.BuildPip(kit.onNoise, kit.pipData, kit.noFriction, kit.acornPrefab, kit.pipController,
                out PipNoise noise, out AcornThrower thrower);
            pip.transform.position = PipStart;
            pip.layer = LayerMask.NameToLayer("Train");
            SpriteRenderer body = pip.transform.Find("Body").GetComponent<SpriteRenderer>();

            var trainData = PipPrototypeSetup.LoadOrCreate<TrainData>(DataFolder + "/PipTrainData.asset");
            trainData.noiseMultiplier = 1f;
            trainData.stopSpeedThreshold = 0.5f;
            trainData.maxDurability = 100;
            trainData.invulnerabilityDuration = 1.2f;
            EditorUtility.SetDirty(trainData);

            var state = pip.AddComponent<TrainRuntimeState>();
            PipPrototypeSetup.Set(state, "anchor", FindAsset<TrainAnchor>("TrainAnchor"));
            PipPrototypeSetup.Set(state, "data", trainData);
            var durability = pip.AddComponent<TrainDurability>();
            PipPrototypeSetup.Set(durability, "data", trainData);
            PipPrototypeSetup.Set(durability, "blinkRenderer", body);
            PipPrototypeSetup.Set(durability, "onDamaged", FindAsset<IntEventChannel>("OnDamaged"));
            PipPrototypeSetup.Set(durability, "onDurabilityChanged", FindAsset<IntEventChannel>("OnDurabilityChanged"));
            pip.AddComponent<TrainInput>();
            pip.AddComponent<PipAiBridge>();
            var hurt = pip.AddComponent<PipHurt>();
            PipPrototypeSetup.Set(hurt, "onDamaged", FindAsset<IntEventChannel>("OnDamaged"));

            PipPrototypeSetup.BuildHud(noise, thrower);
            return pip;
        }

        private static void BuildCamera(PipPrototypeSetup.Kit kit, Transform target)
        {
            var rig = new GameObject("CameraRig");
            rig.transform.position = new Vector3(target.position.x, target.position.y, -10f);
            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.SetParent(rig.transform, false);
            var cam = cameraGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.07f, 0.12f);
            cameraGo.AddComponent<AudioListener>();
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var follow = rig.AddComponent<CameraFollow2D>();
            PipPrototypeSetup.Set(follow, "target", target);
            PipPrototypeSetup.Set(follow, "viewCamera", cam);
            PipPrototypeSetup.Set(follow, "bounds", new Rect(-30f, -20f, 60f, 40f));

            var volume = new GameObject("Post Volume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = kit.volumeProfile;

            var spawner = new GameObject("NoiseRings").AddComponent<NoiseRingSpawner>();
            PipPrototypeSetup.Set(spawner, "onNoise", kit.onNoise);
            PipPrototypeSetup.Set(spawner, "ringPrefab", kit.ringPrefab);

            var ambience = PipPrototypeSetup.AddAudio(new GameObject("Ambience"), PipPrototypeSetup.musicGroup);
            ambience.clip = PipPrototypeSetup.Clip("ambience_night");
            ambience.loop = true;
            ambience.playOnAwake = true;
            ambience.volume = 0.5f;
        }

        // ---------- stations and Mino ----------

        private static List<Transform> BuildStationsAndMinos(GridBuilder grid)
        {
            var markers = new List<Transform>();
            var stationsRoot = new GameObject("Stations");
            var tracker = stationsRoot.AddComponent<DeliveryTracker>();
            PipPrototypeSetup.Set(tracker, "onDeliveryCompleted", FindAsset<IntEventChannel>("OnDeliveryCompleted"));
            var npcsRoot = new GameObject("NPCs");
            Sprite sign = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Rail/Sprites/sign_envelope.png");
            Sprite minoSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Characters/Mino/mino_walk_1.png");
            NPCData minoData = FindNpcData("Mino");

            for (int i = 0; i < StationPositions.Length; i++)
            {
                Vector2 c = StationPositions[i];
                StationId station = FindAsset<StationId>("Station_" + (i + 1));

                // Station: trigger zone, sign and a warm light.
                var stationGo = new GameObject("Station_" + (i + 1));
                stationGo.transform.SetParent(stationsRoot.transform, false);
                stationGo.transform.position = c;
                var zoneCollider = stationGo.AddComponent<BoxCollider2D>();
                zoneCollider.isTrigger = true;
                zoneCollider.size = new Vector2(3f, 3f);
                var zone = stationGo.AddComponent<StationZone>();
                PipPrototypeSetup.Set(zone, "station", station);
                PipPrototypeSetup.Set(zone, "onTrainStoppedAtStation", FindAsset<StationEventChannel>("OnTrainStoppedAtStation"));
                PipPrototypeSetup.Set(zone, "tracker", tracker);

                var signGo = new GameObject("Sign");
                signGo.transform.SetParent(stationGo.transform, false);
                signGo.transform.localPosition = new Vector3(-1.2f, 1.2f, 0f);
                var signRenderer = signGo.AddComponent<SpriteRenderer>();
                signRenderer.sprite = sign;
                signRenderer.sortingLayerName = "Characters";
                signGo.transform.localScale = Vector3.one * 1.4f;
                var light = new GameObject("Light").AddComponent<Light2D>();
                light.transform.SetParent(stationGo.transform, false);
                light.lightType = Light2D.LightType.Point;
                light.pointLightOuterRadius = 3.5f;
                light.intensity = 0.8f;
                light.color = new Color(1f, 0.85f, 0.6f);

                // Mino: waits a little away from the station, hides behind a bush when it is noisy.
                Vector2 outward = c.normalized;
                Vector2 side = new Vector2(-outward.y, outward.x);
                Vector2 approachPos = c + outward * 0.8f;
                Vector2 waitPos = Clamp(c + outward * 3.5f + side * 1.5f);
                Vector2 hidePos = Clamp(c + outward * 4.5f - side * 2.5f);

                var markerRoot = new GameObject("Mino_" + (i + 1) + "_Markers");
                markerRoot.transform.SetParent(npcsRoot.transform, false);
                Transform wait = Marker("WaitPoint", markerRoot.transform, Cell(grid, waitPos));
                ApproachPoint approach = Marker("ApproachPoint", markerRoot.transform, Cell(grid, approachPos)).gameObject.AddComponent<ApproachPoint>();
                HidePoint hide = Marker("HidePoint", markerRoot.transform, Cell(grid, hidePos)).gameObject.AddComponent<HidePoint>();
                markers.Add(wait);
                markers.Add(approach.transform);
                markers.Add(hide.transform);
                PlaceBushVisual(npcsRoot.transform, hidePos + new Vector2(0f, 0.6f));

                GameObject mino = NpcObject("Mino_" + (i + 1), npcsRoot.transform, wait.position, minoSprite, MinoTints[i], out Transform spriteRoot);
                var shy = mino.AddComponent<ShyNPC>();
                PipPrototypeSetup.Set(shy, "data", minoData);
                PipPrototypeSetup.Set(shy, "grid", grid);
                PipPrototypeSetup.Set(shy, "debugRegistry", FindAsset<NpcDebugRegistry>("NpcDebugRegistry"));
                PipPrototypeSetup.Set(shy, "spriteRoot", spriteRoot);
                PipPrototypeSetup.Set(shy, "stationId", station);
                PipPrototypeSetup.Set(shy, "waitPoint", wait);
                PipPrototypeSetup.Set(shy, "approachPoint", approach);
                PipPrototypeSetup.Set(shy, "onHorn", FindAsset<VoidEventChannel>("OnHorn"));
                PipPrototypeSetup.SetArray(shy, "hidePoints", new Object[] { hide });
            }
            return markers;
        }

        // ---------- Hazel ----------

        private static List<Transform> BuildHazel(GridBuilder grid)
        {
            var markers = new List<Transform>();
            Transform npcsRoot = GameObject.Find("NPCs").transform;
            var markerRoot = new GameObject("Hazel_Markers").transform;
            markerRoot.SetParent(npcsRoot, false);

            var waypoints = new Object[HazelRoute.Length];
            for (int i = 0; i < HazelRoute.Length; i++)
            {
                Transform w = Marker("Waypoint_" + (i + 1), markerRoot, Cell(grid, HazelRoute[i]));
                waypoints[i] = w;
                markers.Add(w);
            }
            Burrow burrow = Marker("Burrow", markerRoot, Cell(grid, HazelBurrow)).gameObject.AddComponent<Burrow>();
            markers.Add(burrow.transform);

            var fleeSet = new GameObject("FleePoints").AddComponent<FleePointSet>();
            fleeSet.transform.SetParent(markerRoot, false);
            var flee = new Object[FleePoints.Length];
            for (int i = 0; i < FleePoints.Length; i++)
            {
                FleePoint point = Marker("FleePoint_" + (i + 1), fleeSet.transform, Cell(grid, FleePoints[i])).gameObject.AddComponent<FleePoint>();
                flee[i] = point;
                markers.Add(point.transform);
            }
            PipPrototypeSetup.SetArray(fleeSet, "points", flee);

            Sprite hazelSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Characters/Hazel/hazel_walk_1.png");
            GameObject hazel = NpcObject("Hazel", npcsRoot, Cell(grid, HazelRoute[0]), hazelSprite, Color.white, out Transform spriteRoot);
            var enemy = hazel.AddComponent<EnemyNPC>();
            PipPrototypeSetup.Set(enemy, "data", FindNpcData("Hazel"));
            PipPrototypeSetup.Set(enemy, "grid", grid);
            PipPrototypeSetup.Set(enemy, "debugRegistry", FindAsset<NpcDebugRegistry>("NpcDebugRegistry"));
            PipPrototypeSetup.Set(enemy, "spriteRoot", spriteRoot);
            PipPrototypeSetup.Set(enemy, "burrow", burrow);
            PipPrototypeSetup.Set(enemy, "fleePointSet", fleeSet);
            PipPrototypeSetup.Set(enemy, "onHorn", FindAsset<VoidEventChannel>("OnHorn"));
            PipPrototypeSetup.Set(enemy, "onNpcAttackStarted", FindAsset<VoidEventChannel>("OnNpcAttackStarted"));
            PipPrototypeSetup.SetArray(enemy, "patrolWaypoints", waypoints);
            return markers;
        }

        // ---------- helpers ----------

        private static GameObject NpcObject(string name, Transform parent, Vector3 position, Sprite sprite, Color tint, out Transform spriteRoot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.layer = LayerMask.NameToLayer("NPC");

            var spriteGo = new GameObject("Sprite");
            spriteGo.transform.SetParent(go.transform, false);
            spriteGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            var renderer = spriteGo.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = tint;
            renderer.sortingLayerName = "Characters";
            var sort = spriteGo.AddComponent<SortByY>();
            PipPrototypeSetup.Set(sort, "pivot", go.transform);
            spriteRoot = spriteGo.transform;

            go.AddComponent<NPCMover>();
            var perception = go.AddComponent<NPCPerception>();
            PipPrototypeSetup.Set(perception, "anchor", FindAsset<TrainAnchor>("TrainAnchor"));
            PipPrototypeSetup.Set(perception, "sightMask", LayerMask.GetMask("Obstacle", "Train"));
            var facing = go.AddComponent<SpriteFacing>();
            PipPrototypeSetup.Set(facing, "target", renderer);
            return go;
        }

        private static void PlaceBushVisual(Transform parent, Vector2 position)
        {
            var bush = new GameObject("HideBush");
            bush.transform.SetParent(parent, false);
            bush.transform.position = position;
            var renderer = bush.AddComponent<SpriteRenderer>();
            renderer.sprite = PipPrototypeSetup.LoadSprite("bush");
            renderer.sortingLayerName = "Characters";
            var sort = bush.AddComponent<SortByY>();
            PipPrototypeSetup.Set(sort, "isStatic", true);
        }

        private static Transform Marker(string name, Transform parent, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            return go.transform;
        }

        // Snaps a point to the centre of its grid cell (markers must sit on walkable cells).
        private static Vector3 Cell(GridBuilder grid, Vector2 p) => new Vector3(Mathf.Floor(p.x) + 0.5f, Mathf.Floor(p.y) + 0.5f, 0f);

        private static Vector2 Clamp(Vector2 p) => new Vector2(Mathf.Clamp(p.x, -26f, 26f), Mathf.Clamp(p.y, -16f, 16f));

        private static NPCData FindNpcData(string nameContains)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:NPCData"))
            {
                var data = AssetDatabase.LoadAssetAtPath<NPCData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data != null && data.name.Contains(nameContains))
                    return data;
            }
            Debug.LogWarning("[PipLevelSetup] NPCData not found for " + nameContains);
            return null;
        }

        private static T FindAsset<T>(string name) where T : Object
        {
            foreach (string guid in AssetDatabase.FindAssets(name + " t:" + typeof(T).Name))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && asset.name == name)
                    return asset;
            }
            Debug.LogWarning("[PipLevelSetup] Asset not found: " + name);
            return null;
        }
    }
}
