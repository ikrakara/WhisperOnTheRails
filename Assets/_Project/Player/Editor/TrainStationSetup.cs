using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Player;

namespace WhisperOnTheRails.PlayerEditor
{
    // Adds the train station to the open forest level: rails, platform and the mail train where Pip starts.
    // After the last delivery the player must come back and board the train (LevelData.returnToTrain).
    // Safe to run again.
    public static class TrainStationSetup
    {
        private const float RailY = -17.6f;
        private const float XMin = -30f, XMax = -15.5f;
        private static readonly Vector2 TrainPos = new Vector2(-22f, -17.9f);
        private static readonly Vector2 PipStart = new Vector2(-20f, -13.6f);
        private const string Channels = "Assets/_Project/Core/SharedAssets/Channels";
        private const string UnlitMat = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        [MenuItem("Tools/WhisperOnTheRails/Proto/Add Train Station")]
        public static void Run()
        {
            PipPrototypeSetup.ImportSprites();
            SetBottomPivot("mail_train");
            SetFullRect("rails");
            SetFullRect("platform");
            GameObject pip = GameObject.Find("Pip");
            var game = Object.FindFirstObjectByType<GameStateManager>();
            if (pip == null || game == null)
            {
                Debug.LogError("[TrainStation] Open the forest level (with Pip and Managers) first.");
                return;
            }
            GameObject old = GameObject.Find("TrainStation");
            if (old != null)
                Object.DestroyImmediate(old);
            ClearArea();

            var root = new GameObject("TrainStation").transform;
            Tiled(root, "Rails", "rails", new Vector2((XMin + XMax) / 2f, RailY), new Vector2(XMax - XMin, 0.5f), -31780);
            Tiled(root, "Platform", "platform", new Vector2((XMin + XMax) / 2f, -14.6f), new Vector2(XMax - XMin - 1f, 2f), -31790);

            // The train: solid body, steam, headlamp.
            var train = new GameObject("MailTrain");
            train.transform.SetParent(root, false);
            train.transform.position = TrainPos;
            train.layer = LayerMask.NameToLayer("Obstacle");
            var sr = train.AddComponent<SpriteRenderer>();
            sr.sprite = PipPrototypeSetup.LoadSprite("mail_train");
            sr.sortingLayerName = "Characters";
            var sort = train.AddComponent<SortByY>();
            PipPrototypeSetup.Set(sort, "isStatic", false);
            var body = train.AddComponent<BoxCollider2D>();
            body.size = new Vector2(6.2f, 1.9f); // up to the roof, so Pip stops at the platform side
            body.offset = new Vector2(0f, 1f);
            var steam = Steam(train.transform, new Vector3(1.75f, 1.9f, 0f));
            Lamp(train.transform, new Vector3(2.95f, 0.7f, 0f), 3f, new Color(1f, 0.9f, 0.6f), 1.1f);
            Lamp(train.transform, new Vector3(-1.6f, 1f, 0f), 2.5f, new Color(1f, 0.8f, 0.5f), 0.7f);

            // Door trigger on the platform side.
            var door = new GameObject("Door");
            door.transform.SetParent(train.transform, false);
            door.transform.localPosition = new Vector3(-1.6f, 2.2f, 0f);
            var doorTrigger = door.AddComponent<BoxCollider2D>();
            doorTrigger.isTrigger = true;
            doorTrigger.size = new Vector2(6.2f, 1.2f); // the whole side of the train
            doorTrigger.offset = new Vector2(1.6f, 0.1f);
            var audio = PipPrototypeSetup.AddAudio(door, PipPrototypeSetup.sfxGroup);
            VoidEventChannel boarded = BoardedChannel();
            var boarding = door.AddComponent<TrainBoarding>();
            PipPrototypeSetup.Set(boarding, "game", game);
            PipPrototypeSetup.Set(boarding, "onPlayerBoardedTrain", boarded);
            PipPrototypeSetup.Set(boarding, "train", train.transform);
            PipPrototypeSetup.Set(boarding, "audioSource", audio);
            PipPrototypeSetup.Set(boarding, "whistle", PipPrototypeSetup.Clip("whistle"));
            PipPrototypeSetup.Set(boarding, "steam", steam);

            // Game state: the level now ends when Pip boards the train.
            PipPrototypeSetup.Set(game, "onPlayerBoardedTrain", boarded);
            var levelProp = new SerializedObject(game).FindProperty("level");
            if (levelProp != null && levelProp.objectReferenceValue is LevelData level)
            {
                level.returnToTrain = true;
                EditorUtility.SetDirty(level);
            }

            // Objective arrow points to the door after the last delivery.
            var guide = Object.FindFirstObjectByType<ObjectiveGuide>();
            if (guide != null)
                PipPrototypeSetup.Set(guide, "train", door.transform);

            pip.transform.position = PipStart;

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[TrainStation] Train station added; the level ends when Pip boards the train. Scene saved.");
        }

        private static void ClearArea()
        {
            var remove = new List<GameObject>();
            foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                Vector3 p = r.transform.position;
                if (p.x < XMin - 1f || p.x > XMax + 0.5f || p.y > -12f || p.y < -20f)
                    continue;
                string root = r.transform.root.name;
                if (r.gameObject.name == "Ground" || r.gameObject.name == "Dirt" || root == "Pip" || root == "NPCs" || root == "Stations" || root == "Stream")
                    continue;
                if (r.transform.parent != null && r.transform.parent.name == "Border")
                    continue;
                GameObject target = r.transform.parent != null && r.transform.parent.name != "World" && r.transform.parent.name != "Decor"
                    ? r.transform.parent.gameObject : r.gameObject;
                if (!remove.Contains(target))
                    remove.Add(target);
            }
            foreach (GameObject go in remove)
                if (go != null)
                    Object.DestroyImmediate(go);
        }

        private static void Tiled(Transform root, string name, string sprite, Vector2 pos, Vector2 size, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PipPrototypeSetup.LoadSprite(sprite);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = order;
        }

        private static void Lamp(Transform parent, Vector3 local, float radius, Color color, float intensity)
        {
            var light = new GameObject("Light").AddComponent<Light2D>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = local;
            light.lightType = Light2D.LightType.Point;
            light.pointLightOuterRadius = radius;
            light.intensity = intensity;
            light.color = color;
        }

        private static ParticleSystem Steam(Transform parent, Vector3 local)
        {
            string matPath = "Assets/_Project/Player/Data/SteamParticle.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(AssetDatabase.LoadAssetAtPath<Material>(UnlitMat));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.mainTexture = PipPrototypeSetup.LoadSprite("soft_circle").texture;
            EditorUtility.SetDirty(mat);

            var go = new GameObject("Steam");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 2.5f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startColor = new Color(0.92f, 0.92f, 1f, 0.45f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 3f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 15f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.sortingLayerName = "Overlay";
            renderer.sortingOrder = 3;
            return ps;
        }

        private static VoidEventChannel BoardedChannel()
        {
            string path = Channels + "/OnPlayerBoardedTrain.asset";
            var channel = AssetDatabase.LoadAssetAtPath<VoidEventChannel>(path);
            if (channel == null)
            {
                channel = ScriptableObject.CreateInstance<VoidEventChannel>();
                AssetDatabase.CreateAsset(channel, path);
            }
            return channel;
        }

        private static void SetBottomPivot(string sprite)
        {
            string path = "Assets/_Project/Proto/Sprites/" + sprite + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
                return;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        // Tiled sprites need a full-rect mesh, otherwise Unity warns and tiles look wrong.
        private static void SetFullRect(string sprite)
        {
            string path = "Assets/_Project/Proto/Sprites/" + sprite + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
                return;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteMeshType == SpriteMeshType.FullRect)
                return;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }
}
