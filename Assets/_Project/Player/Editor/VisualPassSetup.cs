using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using WhisperOnTheRails.AI;
using WhisperOnTheRails.Delivery;
using WhisperOnTheRails.Player;

namespace WhisperOnTheRails.PlayerEditor
{
    // Visual pass for the open forest level: moonlit light, ground decorations, soft shadows,
    // swaying trees, drifting fog, falling leaves, cottages and mailboxes at the stations,
    // and a soft glow around the NPCs so they read in the dark. Safe to run again.
    public static class VisualPassSetup
    {
        private const string LitMat = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
        private const string UnlitMat = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        [MenuItem("Tools/WhisperOnTheRails/Proto/Visual Pass")]
        public static void Run()
        {
            PipPrototypeSetup.ImportSprites();
            if (GameObject.Find("Pip") == null)
            {
                Debug.LogError("[VisualPass] Open the forest level first.");
                return;
            }
            foreach (string n in new[] { "Decor", "Fog" })
            {
                GameObject old = GameObject.Find(n);
                if (old != null)
                    Object.DestroyImmediate(old);
            }

            Light();
            Path();
            Decor();
            ShadowsAndSway();
            Fog();
            Leaves();
            Stations();
            NpcGlow();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[VisualPass] Done and scene saved.");
        }

        private static void Light()
        {
            foreach (Light2D light in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            {
                if (light.lightType != Light2D.LightType.Global)
                    continue;
                light.color = new Color(0.72f, 0.72f, 0.96f);
                light.intensity = 0.36f;
            }
        }

        private static void Path()
        {
            foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (r.gameObject.name != "Dirt")
                    continue;
                r.drawMode = SpriteDrawMode.Simple;
                r.transform.localScale = new Vector3(1.15f, 1.6f, 1f);
            }
        }

        private static void Decor()
        {
            var root = new GameObject("Decor").transform;
            var random = new System.Random(5);
            string[] kinds = { "flower_pink", "flower_white", "flower_violet", "flower_yellow", "grass_tuft", "grass_tuft", "grass_tuft", "pebbles", "mushrooms" };
            for (int i = 0; i < 900; i++)
            {
                var p = new Vector2((float)random.NextDouble() * 56f - 28f, (float)random.NextDouble() * 36f - 18f);
                if (p.x > -14.5f && p.x < -10.5f)
                    continue; // stream
                string kind = kinds[random.Next(kinds.Length)];
                var go = new GameObject("Decor");
                go.transform.SetParent(root, false);
                go.transform.position = p;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = PipPrototypeSetup.LoadSprite(kind);
                sr.sortingOrder = -31700;
                if (random.NextDouble() < 0.5)
                    sr.flipX = true;
            }
        }

        private static void ShadowsAndSway()
        {
            foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (r.sprite == null)
                    continue;
                string s = r.sprite.name;
                bool tree = s.StartsWith("tree_");
                bool solid = tree || s == "rock" || s == "log" || s == "crate" || s == "bush";
                if (!solid)
                    continue;
                float width = s == "tree_pine" ? 1.6f : tree ? 2.2f : 1.3f;
                AddShadow(r.transform, width, s == "bush" ? 0.05f : 0.08f);
                if ((tree || s == "bush") && r.GetComponent<Sway>() == null && r.GetComponent<Rigidbody2D>() == null)
                    r.gameObject.AddComponent<Sway>();
            }
            foreach (NPCBase npc in Object.FindObjectsByType<NPCBase>(FindObjectsSortMode.None))
                AddShadow(npc.transform, 0.9f, 0.05f);
            AddShadow(GameObject.Find("Pip").transform, 1.1f, 0.05f);
        }

        private static void AddShadow(Transform parent, float width, float y)
        {
            Transform old = parent.Find("Shadow");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var go = new GameObject("Shadow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            go.transform.localScale = new Vector3(width / 1.5f, width / 1.5f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PipPrototypeSetup.LoadSprite("shadow");
            sr.sortingOrder = -31600;
        }

        private static void Fog()
        {
            var root = new GameObject("Fog").transform;
            var random = new System.Random(9);
            for (int i = 0; i < 16; i++)
            {
                var go = new GameObject("FogPatch");
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3((float)random.NextDouble() * 64f - 32f, (float)random.NextDouble() * 36f - 18f, 0f);
                go.transform.localScale = Vector3.one * (3f + (float)random.NextDouble() * 2f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = PipPrototypeSetup.LoadSprite("fog");
                sr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(UnlitMat);
                sr.color = new Color(0.78f, 0.84f, 1f, 0.07f);
                sr.sortingLayerName = "Overlay";
                sr.sortingOrder = 5;
                var drift = go.AddComponent<FogDrift>();
                PipPrototypeSetup.Set(drift, "speed", 0.15f + (float)random.NextDouble() * 0.2f);
            }
        }

        private static void Leaves()
        {
            GameObject rig = GameObject.Find("CameraRig");
            if (rig == null)
                return;
            Transform old = rig.transform.Find("Leaves");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            string matPath = "Assets/_Project/Player/Data/FallingLeaf.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(AssetDatabase.LoadAssetAtPath<Material>(LitMat));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.mainTexture = PipPrototypeSetup.LoadSprite("leaf_fall").texture;
            EditorUtility.SetDirty(mat);

            var go = new GameObject("Leaves");
            go.transform.SetParent(rig.transform, false);
            go.transform.localPosition = new Vector3(0f, 7f, 10f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 9f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.34f, 0.5f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.gravityModifier = 0.02f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 120;
            var emission = ps.emission;
            emission.rateOverTime = 5f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(22f, 1f, 1f);
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.6f);
            velocity.y = new ParticleSystem.MinMaxCurve(-1.2f, -0.6f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var rotation = ps.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.sortingLayerName = "Overlay";
            renderer.sortingOrder = 4;
        }

        private static void Stations()
        {
            foreach (StationZone zone in Object.FindObjectsByType<StationZone>(FindObjectsSortMode.None))
            {
                Transform t = zone.transform;
                foreach (string n in new[] { "Cottage", "Mailbox" })
                {
                    Transform old = t.Find(n);
                    if (old != null)
                        Object.DestroyImmediate(old.gameObject);
                }
                Transform sign = t.Find("Sign");
                if (sign != null)
                    sign.gameObject.SetActive(false);

                var cottage = Decorative(t, "Cottage", "cottage", new Vector3(0f, 1.6f, 0f));
                var window = new GameObject("WindowLight").AddComponent<Light2D>();
                window.transform.SetParent(cottage.transform, false);
                window.transform.localPosition = new Vector3(0f, 0.6f, 0f);
                window.lightType = Light2D.LightType.Point;
                window.pointLightOuterRadius = 2.5f;
                window.intensity = 0.7f;
                window.color = new Color(1f, 0.8f, 0.5f);
                Decorative(t, "Mailbox", "mailbox", new Vector3(-1.3f, 0.2f, 0f));
            }
        }

        private static GameObject Decorative(Transform parent, string name, string sprite, Vector3 local)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PipPrototypeSetup.LoadSprite(sprite);
            sr.sortingLayerName = "Characters";
            var sort = go.AddComponent<SortByY>();
            PipPrototypeSetup.Set(sort, "isStatic", true);
            return go;
        }

        private static void NpcGlow()
        {
            foreach (NPCBase npc in Object.FindObjectsByType<NPCBase>(FindObjectsSortMode.None))
            {
                Transform old = npc.transform.Find("Glow");
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);
                var light = new GameObject("Glow").AddComponent<Light2D>();
                light.transform.SetParent(npc.transform, false);
                light.transform.localPosition = new Vector3(0f, 0.4f, 0f);
                light.lightType = Light2D.LightType.Point;
                bool enemy = npc is EnemyNPC;
                light.pointLightOuterRadius = enemy ? 2.2f : 1.6f;
                light.intensity = enemy ? 0.75f : 0.5f;
                light.color = enemy ? new Color(1f, 0.45f, 0.35f) : new Color(1f, 0.85f, 0.65f);
            }
        }
    }
}
