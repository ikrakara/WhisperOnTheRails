using UnityEditor;
using UnityEngine;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.VFX;

namespace WhisperOnTheRails.DebugTools
{
    // Editor-only tool: adds the three event particles from the plan to Train.prefab
    // (hit on OnDamaged, pickup sparkle on OnPickup, delivery confetti on OnDeliveryCompleted).
    // Square particles with the unlit sprite material fit the pixel style; colours come from the palette.
    // Safe to run again: the three child systems are rebuilt, EventParticles is reused.
    public static class ParticlesSetup
    {
        private const string TrainPrefabPath = "Assets/_Project/Train/Prefabs/Train.prefab";
        private const string UnlitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        private static readonly Color Ink = new Color(0.18f, 0.16f, 0.15f);       // #2F2A26
        private static readonly Color Pine = new Color(0.25f, 0.35f, 0.30f);      // #3F5A4D
        private static readonly Color Village = new Color(0.56f, 0.70f, 0.60f);   // #8FB399
        private static readonly Color Tile = new Color(0.64f, 0.34f, 0.23f);      // #A3573B
        private static readonly Color Cream = new Color(0.90f, 0.80f, 0.69f);     // #E6CBB0
        private static readonly Color Parchment = new Color(0.97f, 0.95f, 0.92f); // #F7F3EB

        private static Material unlit;

        [MenuItem("Tools/WhisperOnTheRails/Build/Setup Particles (Train prefab: hit, pickup, confetti)")]
        private static void Setup()
        {
            if (!EditorUtility.DisplayDialog("Setup particles",
                "This adds hit, pickup sparkle and delivery confetti particles to Train.prefab. Continue?", "Setup", "Cancel"))
            {
                return;
            }

            unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);
            GameObject root = PrefabUtility.LoadPrefabContents(TrainPrefabPath);
            try
            {
                ParticleSystem hit = Rebuild(root.transform, "VFX_Hit");
                Configure(hit, 14, new Vector2(0.25f, 0.45f), new Vector2(3f, 5f), new Vector2(0.12f, 0.22f), 0f,
                    Colors(Tile, Ink), 0.35f, 360f);

                ParticleSystem pickup = Rebuild(root.transform, "VFX_PickupSparkle");
                Configure(pickup, 12, new Vector2(0.4f, 0.7f), new Vector2(1f, 2.2f), new Vector2(0.1f, 0.18f), -0.3f,
                    Colors(Parchment, Cream), 0.45f, 360f);

                ParticleSystem confetti = Rebuild(root.transform, "VFX_DeliveryConfetti");
                Configure(confetti, 32, new Vector2(0.8f, 1.2f), new Vector2(4f, 7f), new Vector2(0.12f, 0.2f), 1.2f,
                    Colors(Village, Tile, Cream, Pine), 0.3f, 40f);

                EventParticles events = root.GetComponent<EventParticles>();
                if (events == null)
                {
                    events = root.AddComponent<EventParticles>();
                }
                SerializedObject so = new SerializedObject(events);
                so.FindProperty("onDamaged").objectReferenceValue = Asset<IntEventChannel>("OnDamaged");
                so.FindProperty("onPickup").objectReferenceValue = Asset<VoidEventChannel>("OnPickup");
                so.FindProperty("onDeliveryCompleted").objectReferenceValue = Asset<IntEventChannel>("OnDeliveryCompleted");
                so.FindProperty("hit").objectReferenceValue = hit;
                so.FindProperty("pickupSparkle").objectReferenceValue = pickup;
                so.FindProperty("deliveryConfetti").objectReferenceValue = confetti;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, TrainPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[ParticlesSetup] Done: VFX_Hit, VFX_PickupSparkle, VFX_DeliveryConfetti and EventParticles on Train.prefab.");
        }

        private static ParticleSystem Rebuild(Transform parent, string objectName)
        {
            Transform old = parent.Find(objectName);
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }
            GameObject go = new GameObject(objectName);
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            return go.AddComponent<ParticleSystem>();
        }

        // One burst; world space; fades out. arc = 360 for a circle, otherwise an upward cone of that angle.
        private static void Configure(ParticleSystem system, int count, Vector2 lifetime, Vector2 speed, Vector2 size,
            float gravity, Gradient colors, float radius, float arc)
        {
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.duration = 0.5f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = new ParticleSystem.MinMaxGradient(colors) { mode = ParticleSystemGradientMode.RandomColor };
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count * 2;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            ParticleSystem.ShapeModule shape = system.shape;
            if (arc >= 360f)
            {
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = radius;
                shape.rotation = Vector3.zero;
            }
            else
            {
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = arc;
                shape.radius = radius;
                shape.rotation = new Vector3(-90f, 0f, 0f);   // cone points up (+Y) in 2D
            }

            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            Gradient alpha = new Gradient();
            alpha.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            fade.color = alpha;

            ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortingLayerName = "Overlay";
            renderer.sortingOrder = 5;
            if (unlit != null)
            {
                renderer.sharedMaterial = unlit;
            }
        }

        // Fixed-mode gradient: a fixed gradient returns the first key at or after t, so RandomColor picks one colour exactly.
        private static Gradient Colors(params Color[] colors)
        {
            GradientColorKey[] keys = new GradientColorKey[colors.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                keys[i] = new GradientColorKey(colors[i], (i + 1f) / colors.Length);   // equal share of 0..1 for each colour
            }
            Gradient gradient = new Gradient { mode = GradientMode.Fixed };
            gradient.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return gradient;
        }

        private static T Asset<T>(string assetName) where T : Object
        {
            foreach (string guid in AssetDatabase.FindAssets($"t:{typeof(T).Name} {assetName}"))
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && asset.name == assetName)
                {
                    return asset;
                }
            }
            Debug.LogWarning($"[ParticlesSetup] Asset '{assetName}' ({typeof(T).Name}) not found.");
            return null;
        }
    }
}
