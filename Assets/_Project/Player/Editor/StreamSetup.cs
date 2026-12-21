using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WhisperOnTheRails.Player;

namespace WhisperOnTheRails.PlayerEditor
{
    // Adds a stream across the open forest level: water, a bridge on the path and two
    // stepping-stone crossings. Pip has to hop (coyote time and jump buffering) or use the bridge.
    // Also gives Pip the PipWater component and updates the control hints. Safe to run again.
    public static class StreamSetup
    {
        private const float XMin = -14f, XMax = -11f;
        private static readonly float[] StoneRows = { 9f, -12f };

        [MenuItem("Tools/WhisperOnTheRails/Proto/Add Stream With Stepping Stones")]
        public static void Run()
        {
            PipPrototypeSetup.ImportSprites();
            // Sight rays (and other raycasts) ignore trigger areas such as water, bushes and station zones.
            Physics2D.queriesHitTriggers = false;
            GameObject pip = GameObject.Find("Pip");
            if (pip == null)
            {
                Debug.LogError("[StreamSetup] Open the forest level (with Pip) first.");
                return;
            }

            GameObject old = GameObject.Find("Stream");
            if (old != null)
                Object.DestroyImmediate(old);
            ClearArea();

            var root = new GameObject("Stream").transform;
            float pathY = 3f * Mathf.Sin(((XMin + XMax) / 2f) / 6f);
            float bridgeLow = pathY - 1.2f, bridgeHigh = pathY + 1.2f;
            Water(root, -20f, bridgeLow);
            Water(root, bridgeHigh, 20f);
            Bridge(root, bridgeLow, bridgeHigh);
            foreach (float y in StoneRows)
            {
                Stone(root, new Vector2(XMin + 0.7f, y));
                Stone(root, new Vector2(XMax - 0.7f, y + 0.3f));
            }

            SetupPip(pip);
            UpdateHints();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[StreamSetup] Stream added and scene saved.");
        }

        private static void ClearArea()
        {
            var remove = new List<GameObject>();
            foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                Vector3 p = r.transform.position;
                if (p.x < XMin - 0.8f || p.x > XMax + 0.8f)
                    continue;
                string n = r.gameObject.name;
                if (n == "Ground" || n == "Dirt" || n == "Wall" || r.transform.root.name == "Pip")
                    continue;
                if (r.transform.root.name == "NPCs" || r.transform.root.name == "Stations")
                    continue;
                GameObject target = r.transform.parent != null && r.transform.parent.name != "World" && r.transform.parent.name != "Border"
                    ? r.transform.parent.gameObject : r.gameObject;
                if (!remove.Contains(target))
                    remove.Add(target);
            }
            foreach (GameObject go in remove)
                if (go != null)
                    Object.DestroyImmediate(go);
        }

        private static void Water(Transform root, float yMin, float yMax)
        {
            var go = new GameObject("Water");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3((XMin + XMax) / 2f, (yMin + yMax) / 2f, 0f);
            go.layer = LayerMask.NameToLayer("Obstacle"); // the AI grid treats water as blocked
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = PipPrototypeSetup.LoadSprite("water");
            r.drawMode = SpriteDrawMode.Tiled;
            r.size = new Vector2(XMax - XMin, yMax - yMin);
            r.sortingOrder = -31850;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(XMax - XMin - 0.4f, yMax - yMin);
            go.AddComponent<WaterZone>();
        }

        private static void Bridge(Transform root, float yMin, float yMax)
        {
            var go = new GameObject("Bridge");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3((XMin + XMax) / 2f, (yMin + yMax) / 2f, 0f);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = PipPrototypeSetup.LoadSprite("bridge");
            r.drawMode = SpriteDrawMode.Tiled;
            r.size = new Vector2(XMax - XMin + 0.6f, yMax - yMin);
            r.sortingOrder = -31800;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = r.size;
            go.AddComponent<SafeGround>();
        }

        private static void Stone(Transform root, Vector2 p)
        {
            var go = new GameObject("Stone");
            go.transform.SetParent(root, false);
            go.transform.position = p;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = PipPrototypeSetup.LoadSprite("stone");
            r.sortingOrder = -31790;
            var circle = go.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 0.45f;
            go.AddComponent<SafeGround>();
        }

        private static void SetupPip(GameObject pip)
        {
            PipWater water = pip.GetComponent<PipWater>();
            if (water == null)
                water = pip.AddComponent<PipWater>();
            AudioSource audio = pip.GetComponent<AudioSource>();
            PipPrototypeSetup.Set(water, "audioSource", audio);
            PipPrototypeSetup.Set(water, "splashClip", PipPrototypeSetup.Clip("splash"));
            Transform dust = pip.transform.Find("Dust");
            if (dust != null)
                PipPrototypeSetup.Set(water, "splash", dust.GetComponent<ParticleSystem>());
            PipPrototypeSetup.Set(pip.GetComponent<PipMotor>(), "water", water);

            // Aim marker: a small ring at the mouse cursor showing where the acorn will land.
            GameObject oldMarker = GameObject.Find("AimMarker");
            if (oldMarker != null)
                Object.DestroyImmediate(oldMarker);
            var marker = new GameObject("AimMarker");
            var ring = marker.AddComponent<SpriteRenderer>();
            ring.sprite = PipPrototypeSetup.LoadSprite("noise_ring");
            ring.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            ring.color = new Color(1f, 0.85f, 0.55f, 0.9f);
            ring.sortingLayerName = "Overlay";
            marker.transform.localScale = Vector3.one * 0.18f;
            PipPrototypeSetup.Set(pip.GetComponent<AcornThrower>(), "aimMarker", marker.transform);
        }

        private static void UpdateHints()
        {
            GameObject hud = GameObject.Find("ProtoHud");
            if (hud == null)
                return;
            Transform text = hud.transform.Find("Hints/Text");
            if (text == null)
                return;
            var tmp = text.GetComponent<TextMeshProUGUI>();
            tmp.text = "WASD move   Shift run   C sneak   Space hop   Ctrl dash   F whisper   Q throw at the cursor ring   E deliver";
            EditorUtility.SetDirty(tmp);
        }
    }
}
