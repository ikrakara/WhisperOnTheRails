using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Player;

namespace WhisperOnTheRails.PlayerEditor
{
    // Builds L2 "Midnight Snow" from the finished L1: same three zones, but snow on the ground,
    // falling snow, a darker night, less time and its own intro cards. The old rail L2 is kept in Scenes/Old.
    // Sema adds the second Hazel and the owls with her placement tools afterwards.
    public static class L2Builder
    {
        private const string Scenes = "Assets/_Project/Scenes/";

        [MenuItem("Tools/WhisperOnTheRails/Proto/Build L2 Midnight Snow From L1")]
        public static void Run()
        {
            EditorSceneManager.SaveOpenScenes();
            if (!AssetDatabase.IsValidFolder(Scenes + "Old"))
                AssetDatabase.CreateFolder("Assets/_Project/Scenes", "Old");
            string oldL2 = Scenes + "L2.unity";
            string keep = Scenes + "Old/L2_Rails.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(oldL2) != null && AssetDatabase.LoadAssetAtPath<SceneAsset>(keep) == null)
                AssetDatabase.MoveAsset(oldL2, keep);
            else if (AssetDatabase.LoadAssetAtPath<SceneAsset>(oldL2) != null)
                AssetDatabase.DeleteAsset(oldL2);
            AssetDatabase.CopyAsset(Scenes + "L1.unity", oldL2);
            FixBuildSettings(keep, oldL2);

            var scene = EditorSceneManager.OpenScene(oldL2, OpenSceneMode.Single);
            SetLevel();
            Snow();
            Night();
            Cards();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[L2] Midnight Snow built from L1 and saved (old rail L2 kept in Scenes/Old).");
        }

        private static void FixBuildSettings(string oldPath, string newPath)
        {
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == oldPath || s.path == newPath);
            int at = list.FindIndex(s => s.path.EndsWith("/L1.unity"));
            list.Insert(at >= 0 ? at + 1 : list.Count, new EditorBuildSettingsScene(newPath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static void SetLevel()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelData>("Assets/_Project/Data/Levels/LevelData_L2.asset");
            var game = Object.FindFirstObjectByType<GameStateManager>();
            if (level == null || game == null)
                return;
            level.displayName = "Midnight Snow";
            level.deliveryGoal = 3;
            level.timeLimit = 150f;
            level.nextSceneName = "";
            level.returnToTrain = true;
            level.firstSceneName = "L1";
            EditorUtility.SetDirty(level);
            PipPrototypeSetup.Set(game, "level", level);
        }

        // Snowy ground tiles (the AI still reads the same cells), whiter trees and falling snow.
        private static void Snow()
        {
            const string tilePath = "Assets/_Project/Player/Data/SnowTile.asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, tilePath);
            }
            ImportSprite("ground_snow");
            tile.sprite = PipPrototypeSetup.LoadSprite("ground_snow");
            EditorUtility.SetDirty(tile);

            GameObject nav = GameObject.Find("NavGrid");
            var map = nav != null ? nav.GetComponentInChildren<Tilemap>(true) : null;
            if (map != null)
            {
                BoundsInt b = map.cellBounds;
                foreach (Vector3Int p in b.allPositionsWithin)
                    if (map.HasTile(p))
                        map.SetTile(p, tile);
                EditorUtility.SetDirty(map);
            }

            GameObject world = GameObject.Find("World");
            if (world != null)
                foreach (SpriteRenderer sr in world.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    string n = sr.sprite != null ? sr.sprite.name : "";
                    if (n.StartsWith("tree") || n == "bush" || n == "rock" || n == "log")
                        sr.color = new Color(0.86f, 0.9f, 1f);
                    else if (n.StartsWith("ground_dirt"))
                        sr.color = new Color(0.8f, 0.78f, 0.85f);
                    else if (n.StartsWith("flower") || n == "grass_tuft" || n == "mushrooms")
                        sr.enabled = false;
                    EditorUtility.SetDirty(sr);
                }

            Camera cam = Camera.main;
            if (cam == null)
                return;
            Transform old = cam.transform.Find("Snowfall");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var go = new GameObject("Snowfall");
            go.transform.SetParent(cam.transform, false);
            go.transform.localPosition = new Vector3(0f, 7f, 10f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 6f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startColor = new Color(1f, 1f, 1f, 0.9f);
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = true;
            var emission = ps.emission;
            emission.rateOverTime = 60f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(26f, 1f, 1f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            vel.y = new ParticleSystem.MinMaxCurve(-2.2f, -1.4f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.3f;
            noise.frequency = 0.4f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Player/Data/LeafParticle.mat");
            r.sortingLayerName = "Overlay";
            r.sortingOrder = 380;
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Sprites;
            sheet.SetSprite(0, PipPrototypeSetup.LoadSprite("map_dot"));
        }

        internal static void Night()
        {
            foreach (Light2D light in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
                if (light.lightType == Light2D.LightType.Global)
                {
                    light.intensity = 0.62f;
                    light.color = new Color(0.7f, 0.78f, 1f);
                    EditorUtility.SetDirty(light);
                }
            var noise = Object.FindFirstObjectByType<PipNoise>();
            if (noise != null)
                PipPrototypeSetup.Set(noise, "levelLoudness", 1.35f); // snow crunches: steps carry further
            var top = Object.FindFirstObjectByType<TopBar>(FindObjectsInactive.Include);
            if (top != null)
                PipPrototypeSetup.Set(top, "nightIntensity", 0.32f);
        }

        internal static void Cards()
        {
            var cards = Object.FindFirstObjectByType<IntroCards>(FindObjectsInactive.Include);
            if (cards == null)
                return;
            var so = new SerializedObject(cards);
            SerializedProperty pages = so.FindProperty("pages");
            pages.arraySize = 3;
            Page(pages.GetArrayElementAtIndex(0), "Chapter 2: Midnight Snow",
                "Snow fell and the forest changed: the houses are in new places!\nSnow crunches, so every step is louder, and the train leaves sooner.",
                Art("Pip/pip_idle_1"), Spr("moon"), null, null);
            Page(pages.GetArrayElementAtIndex(1), "Ice and snowdrifts",
                "The brook and the pond are frozen: on ice Pip slides and can't stop fast!\nSnowdrifts slow him down, but he can hide inside them.",
                Spr("ice_pond"), Spr("snowdrift"), null, null);
            Page(pages.GetArrayElementAtIndex(2), "The foxes are hungry",
                "Two foxes and two owls tonight. The pine wall has one narrow gap, right next to Hazel's burrow.\nSneak, hide and throw acorns to lure them away.",
                Art("Hazel/hazel_walk_1"), Spr("ear"), null, Spr("hint_sneak"));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Page(SerializedProperty p, string title, string body, Sprite left, Sprite right, Sprite middle, Sprite keys)
        {
            p.FindPropertyRelative("title").stringValue = title;
            p.FindPropertyRelative("body").stringValue = body;
            p.FindPropertyRelative("left").objectReferenceValue = left;
            p.FindPropertyRelative("right").objectReferenceValue = right;
            p.FindPropertyRelative("middle").objectReferenceValue = middle;
            p.FindPropertyRelative("keys").objectReferenceValue = keys;
        }

        private static Sprite Spr(string name) => PipPrototypeSetup.LoadSprite(name);

        private static Sprite Art(string path) =>
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Characters/" + path + ".png");

        private static void ImportSprite(string name)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/_Project/Proto/Sprites/" + name + ".png");
            if (importer == null)
                return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();
        }
    }
}
