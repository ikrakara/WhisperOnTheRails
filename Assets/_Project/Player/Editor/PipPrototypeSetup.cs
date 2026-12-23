using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Player;

namespace WhisperOnTheRails.PlayerEditor
{
    // Builds the Pip prototype in one click: imports the sprites, creates the data assets,
    // prefabs and Pip's Animator, then builds the scene Scenes/Proto_Pip.unity.
    // Running it again rebuilds everything (safe to repeat).
    public static class PipPrototypeSetup
    {
        private const string Root = "Assets/_Project";
        private const string ProtoSprites = Root + "/Proto/Sprites";
        private const string PipFrames = Root + "/Art/Characters/Pip";
        private const string AnimFolder = Root + "/Art/Characters/Pip/Animation";
        private const string DataFolder = Root + "/Player/Data";
        private const string PrefabFolder = Root + "/Player/Prefabs";
        private const string ClipFolder = Root + "/Audio/Clips/Proto";
        private const string EventsFolder = Root + "/Core/Events";
        private const string ScenePath = Root + "/Scenes/Proto_Pip.unity";
        private const string MixerPath = Root + "/Audio/Mixer/MainMixer.mixer";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string LitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";

        private const float MapWidth = 60f;
        private const float MapHeight = 40f;

        internal static AudioMixerGroup sfxGroup;
        internal static AudioMixerGroup musicGroup;

        [MenuItem("Tools/WhisperOnTheRails/Proto/Build Pip Prototype Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            // Open the new scene first: opening a scene later would unload the assets created below.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Kit kit = PrepareAssets();
            BuildScene(scene, kit.onNoise, kit.pipData, kit.noFriction, kit.ringPrefab, kit.acornPrefab, kit.pipController, kit.volumeProfile);
            AssetDatabase.SaveAssets();
            Debug.Log("[PipPrototypeSetup] Done: " + ScenePath);
        }

        // Everything the builders need, created once per run.
        internal sealed class Kit
        {
            public NoiseEventChannel onNoise;
            public PipData pipData;
            public PhysicsMaterial2D noFriction;
            public NoiseRing ringPrefab;
            public Acorn acornPrefab;
            public RuntimeAnimatorController pipController;
            public VolumeProfile volumeProfile;
        }

        internal static Kit PrepareAssets()
        {
            EnsureFolder(DataFolder);
            EnsureFolder(PrefabFolder);
            EnsureFolder(AnimFolder);
            EnsureFolder(EventsFolder);

            ImportSprites();
            FindMixerGroups();

            var kit = new Kit();
            kit.onNoise = FindOrCreateNoiseChannel();
            kit.pipData = LoadOrCreate<PipData>(DataFolder + "/PipData.asset");
            kit.noFriction = MakePhysicsMaterial(DataFolder + "/PipNoFriction.physicsMaterial2D", 0f, 0f);
            PhysicsMaterial2D bouncy = MakePhysicsMaterial(DataFolder + "/AcornBouncy.physicsMaterial2D", 0f, 0.6f);
            kit.ringPrefab = BuildRingPrefab();
            kit.acornPrefab = BuildAcornPrefab(kit.onNoise, bouncy);
            kit.pipController = BuildPipAnimator();
            kit.volumeProfile = BuildVolumeProfile();
            return kit;
        }

        // ---------- assets ----------

        internal static void ImportSprites()
        {
            string[] bottomPivot = { "tree_round", "tree_autumn", "tree_pine", "rock", "bush", "log", "crate", "lamp" };
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ProtoSprites }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                string file = Path.GetFileNameWithoutExtension(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                bool tiled = file.StartsWith("ground_");
                importer.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)(System.Array.IndexOf(bottomPivot, file) >= 0 ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
                settings.spriteMeshType = tiled ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        internal static void FindMixerGroups()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            sfxGroup = null;
            musicGroup = null;
            if (mixer == null)
            {
                Debug.LogWarning("[PipPrototypeSetup] MainMixer not found, audio will not be routed.");
                return;
            }
            AudioMixerGroup[] sfx = mixer.FindMatchingGroups("SFX");
            AudioMixerGroup[] music = mixer.FindMatchingGroups("Music");
            sfxGroup = sfx.Length > 0 ? sfx[0] : null;
            musicGroup = music.Length > 0 ? music[0] : null;
        }

        internal static NoiseEventChannel FindOrCreateNoiseChannel()
        {
            string[] found = AssetDatabase.FindAssets("t:NoiseEventChannel");
            if (found.Length > 0)
                return AssetDatabase.LoadAssetAtPath<NoiseEventChannel>(AssetDatabase.GUIDToAssetPath(found[0]));
            var channel = ScriptableObject.CreateInstance<NoiseEventChannel>();
            AssetDatabase.CreateAsset(channel, EventsFolder + "/OnNoise.asset");
            return channel;
        }

        internal static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        internal static PhysicsMaterial2D MakePhysicsMaterial(string path, float friction, float bounciness)
        {
            var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
            if (material == null)
            {
                material = new PhysicsMaterial2D();
                AssetDatabase.CreateAsset(material, path);
            }
            material.friction = friction;
            material.bounciness = bounciness;
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static NoiseRing BuildRingPrefab()
        {
            var root = new GameObject("NoiseRing");
            var glow = root.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.intensity = 0f;
            glow.falloffIntensity = 0.6f;

            var ringGo = new GameObject("Ring");
            ringGo.transform.SetParent(root.transform, false);
            var ring = ringGo.AddComponent<SpriteRenderer>();
            ring.sprite = LoadSprite("noise_ring");
            ring.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);
            ring.sortingLayerName = "Overlay";
            ring.sortingOrder = 100;

            var component = root.AddComponent<NoiseRing>();
            Set(component, "ring", ring);
            Set(component, "glow", glow);
            Set(component, "peakIntensity", 1.7f);
            return SavePrefab(root, PrefabFolder + "/NoiseRing.prefab").GetComponent<NoiseRing>();
        }

        internal static Acorn BuildAcornPrefab(NoiseEventChannel onNoise, PhysicsMaterial2D bouncy)
        {
            var root = new GameObject("Acorn");
            var body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.freezeRotation = true;
            var circle = root.AddComponent<CircleCollider2D>();
            circle.radius = 0.15f;
            circle.sharedMaterial = bouncy;

            var shadow = Child(root, "Shadow", LoadSprite("soft_circle"), new Vector3(0f, -0.05f, 0f));
            shadow.color = new Color(0f, 0f, 0f, 0.35f);
            shadow.transform.localScale = new Vector3(0.35f, 0.18f, 1f);
            shadow.sortingOrder = -31000;
            var visual = Child(root, "Visual", LoadSprite("acorn"), Vector3.zero);
            visual.sortingLayerName = "Characters";
            visual.gameObject.AddComponent<SortByY>();

            var audio = AddAudio(root, sfxGroup);
            var acorn = root.AddComponent<Acorn>();
            Set(acorn, "visual", visual.transform);
            Set(acorn, "shadow", shadow.transform);
            Set(acorn, "onNoise", onNoise);
            Set(acorn, "audioSource", audio);
            Set(acorn, "landClip", Clip("acorn_land"));
            return SavePrefab(root, PrefabFolder + "/Acorn.prefab").GetComponent<Acorn>();
        }

        internal static RuntimeAnimatorController BuildPipAnimator()
        {
            // The order must match the PipState enum.
            var states = new (string name, string[] frames, float fps)[]
            {
                ("Idle", new[] { "pip_idle_1", "pip_idle_2" }, 3f),
                ("Walk", new[] { "pip_walk_1", "pip_walk_2", "pip_walk_3", "pip_walk_4" }, 8f),
                ("Run", new[] { "pip_run_1", "pip_run_2", "pip_run_3", "pip_run_4" }, 12f),
                ("Sneak", new[] { "pip_sneak_1", "pip_sneak_2" }, 4f),
                ("Dash", new[] { "pip_dash_1", "pip_dash_2" }, 14f),
                ("Bump", new[] { "pip_hit_1", "pip_hit_2" }, 10f),
                ("Whisper", new[] { "pip_whisper_1", "pip_whisper_2" }, 3f),
            };

            string controllerPath = AnimFolder + "/Pip.controller";
            AssetDatabase.DeleteAsset(controllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("State", AnimatorControllerParameterType.Int);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;

            for (int i = 0; i < states.Length; i++)
            {
                AnimationClip clip = MakeClip(states[i].name, states[i].frames, states[i].fps);
                AnimatorState state = machine.AddState(states[i].name);
                state.motion = clip;
                if (i == 0)
                    machine.defaultState = state;

                AnimatorStateTransition transition = machine.AddAnyStateTransition(state);
                transition.AddCondition(AnimatorConditionMode.Equals, i, "State");
                transition.hasExitTime = false;
                transition.duration = 0f;
                transition.canTransitionToSelf = false;
            }
            return controller;
        }

        internal static AnimationClip MakeClip(string name, string[] frames, float fps)
        {
            var sprites = new List<Sprite>();
            foreach (string frame in frames)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PipFrames + "/" + frame + ".png");
                if (sprite == null)
                    Debug.LogWarning("[PipPrototypeSetup] Missing frame: " + frame);
                else
                    sprites.Add(sprite);
            }

            var clip = new AnimationClip { frameRate = fps };
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var keys = new ObjectReferenceKeyframe[sprites.Count + (sprites.Count > 0 ? 1 : 0)];
            for (int i = 0; i < sprites.Count; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = sprites[i] };
            if (sprites.Count > 0)
                keys[sprites.Count] = new ObjectReferenceKeyframe { time = sprites.Count / fps, value = sprites[sprites.Count - 1] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            string path = AnimFolder + "/Pip_" + name + ".anim";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        internal static VolumeProfile BuildVolumeProfile()
        {
            string path = DataFolder + "/ProtoVolume.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.75f);
            bloom.intensity.Override(1.3f);
            bloom.scatter.Override(0.7f);
            AssetDatabase.AddObjectToAsset(bloom, profile);

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.38f);
            vignette.smoothness.Override(0.5f);
            AssetDatabase.AddObjectToAsset(vignette, profile);

            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.contrast.Override(12f);
            color.saturation.Override(10f);
            AssetDatabase.AddObjectToAsset(color, profile);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        // ---------- scene ----------

        internal static void BuildScene(UnityEngine.SceneManagement.Scene scene, NoiseEventChannel onNoise, PipData pipData, PhysicsMaterial2D noFriction,
            NoiseRing ringPrefab, Acorn acornPrefab, RuntimeAnimatorController pipController, VolumeProfile volumeProfile)
        {
            var random = new System.Random(42);
            var taken = new List<Vector2> { Vector2.zero };
            ClearZones.Clear();

            BuildForest(onNoise, acornPrefab, random, taken);

            // Pip
            GameObject pip = BuildPip(onNoise, pipData, noFriction, acornPrefab, pipController, out PipNoise pipNoise, out AcornThrower thrower);

            // Camera rig with post-processing
            var rig = new GameObject("CameraRig");
            rig.transform.position = new Vector3(0f, 0f, -10f);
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
            Set(follow, "target", pip.transform);
            Set(follow, "viewCamera", cam);
            Set(follow, "bounds", new Rect(-MapWidth / 2f, -MapHeight / 2f, MapWidth, MapHeight));

            var volume = new GameObject("Post Volume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = volumeProfile;

            // Noise rings
            var spawner = new GameObject("NoiseRings").AddComponent<NoiseRingSpawner>();
            Set(spawner, "onNoise", onNoise);
            Set(spawner, "ringPrefab", ringPrefab);

            // Night ambience
            var ambience = AddAudio(new GameObject("Ambience"), musicGroup);
            ambience.clip = Clip("ambience_night");
            ambience.loop = true;
            ambience.playOnAwake = true;
            ambience.volume = 0.6f;

            BuildHud(pipNoise, thrower);

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        internal static Transform BuildForest(NoiseEventChannel onNoise, Acorn acornPrefab, System.Random random, List<Vector2> taken)
        {
            // Light: dusk
            var globalLight = new GameObject("Global Light 2D").AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 0.32f;
            globalLight.color = new Color(0.82f, 0.7f, 0.88f);

            // Ground and path
            var world = new GameObject("World").transform;
            var ground = Child(world.gameObject, "Ground", LoadSprite("ground_grass"), Vector3.zero);
            ground.drawMode = SpriteDrawMode.Tiled;
            ground.size = new Vector2(MapWidth, MapHeight);
            ground.sortingOrder = -32000;

            var path = new GameObject("Path").transform;
            path.SetParent(world, false);
            for (float x = -MapWidth / 2f + 0.5f; x < MapWidth / 2f; x += 0.5f)
            {
                var piece = Child(path.gameObject, "Dirt", LoadSprite("ground_dirt"), new Vector3(x, PathY(x), 0f));
                piece.drawMode = SpriteDrawMode.Tiled;
                piece.size = new Vector2(0.75f, 2.2f);
                piece.sortingOrder = -31900;
            }

            BuildBorder(world);

            // Ground surfaces
            for (int i = 0; i < 6; i++)
                PlaceSurface(world, "Leaves", "patch_leaves", 1.6f, new[] { "step_leaves_1", "step_leaves_2", "step_leaves_3" }, random, taken, onPath: i < 3);
            for (int i = 0; i < 5; i++)
                PlaceSurface(world, "Moss", "patch_moss", 0.4f, new[] { "step_moss_1", "step_moss_2", "step_moss_3" }, random, taken, onPath: i < 2);

            // Obstacles
            string[] trees = { "tree_round", "tree_round", "tree_autumn", "tree_pine" };
            for (int i = 0; i < 55; i++)
            {
                if (!FindSpot(random, taken, 2.4f, 1.8f, out Vector2 p))
                    continue;
                var tree = Obstacle(world, "Tree", trees[random.Next(trees.Length)], p);
                var trunk = tree.AddComponent<CircleCollider2D>();
                trunk.radius = 0.6f;
                trunk.offset = new Vector2(0f, 0.35f);
                var canopyGo = new GameObject("Canopy");
                canopyGo.transform.SetParent(tree.transform, false);
                var canopy = canopyGo.AddComponent<BoxCollider2D>();
                canopy.isTrigger = true;
                canopy.size = new Vector2(1.6f, 1.6f);
                canopy.offset = new Vector2(0f, 1.7f);
                var fade = canopyGo.AddComponent<CanopyFade>();
                Set(fade, "sprite", tree.GetComponent<SpriteRenderer>());
            }
            for (int i = 0; i < 14; i++)
            {
                if (!FindSpot(random, taken, 1.8f, 1.6f, out Vector2 p))
                    continue;
                var rock = Obstacle(world, "Rock", "rock", p);
                var box = rock.AddComponent<BoxCollider2D>();
                box.size = new Vector2(1.05f, 0.6f);
                box.offset = new Vector2(0f, 0.3f);
            }
            for (int i = 0; i < 4; i++)
            {
                if (!FindSpot(random, taken, 2.2f, 2f, out Vector2 p))
                    continue;
                Pushable(world, "Log", "log", p, new Vector2(1.35f, 0.45f), 3f);
            }
            for (int i = 0; i < 5; i++)
            {
                if (!FindSpot(random, taken, 1.8f, 2f, out Vector2 p))
                    continue;
                Pushable(world, "Crate", "crate", p, new Vector2(0.85f, 0.6f), 2f);
            }

            // Bushes (hiding spots)
            for (int i = 0; i < 16; i++)
            {
                if (!FindSpot(random, taken, 2f, 1.4f, out Vector2 p))
                    continue;
                var bushGo = new GameObject("Bush");
                bushGo.transform.SetParent(world, false);
                bushGo.transform.position = p;
                var visual = Child(bushGo, "Visual", LoadSprite("bush"), Vector3.zero);
                visual.sortingLayerName = "Characters";
                var sort = visual.gameObject.AddComponent<SortByY>();
                Set(sort, "pivot", bushGo.transform);
                Set(sort, "isStatic", true);
                var trigger = bushGo.AddComponent<CircleCollider2D>();
                trigger.isTrigger = true;
                trigger.radius = 0.6f;
                trigger.offset = new Vector2(0f, 0.4f);
                var audio = AddAudio(bushGo, sfxGroup);
                audio.clip = Clip("bush_rustle");
                var bush = bushGo.AddComponent<Bush>();
                Set(bush, "visual", visual.transform);
                Set(bush, "rustle", audio);
            }

            // Lamps along the path, fireflies, acorns on the ground
            for (float x = -24f; x <= 24f; x += 7f)
            {
                var lamp = Obstacle(world, "Lamp", "lamp", new Vector2(x, PathY(x) + 1.8f));
                var lampCollider = lamp.AddComponent<BoxCollider2D>();
                lampCollider.size = new Vector2(0.3f, 0.2f);
                lampCollider.offset = new Vector2(0f, 0.1f);
                var light = new GameObject("Light").AddComponent<Light2D>();
                light.transform.SetParent(lamp.transform, false);
                light.transform.localPosition = new Vector3(0f, 1.05f, 0f);
                light.lightType = Light2D.LightType.Point;
                light.pointLightOuterRadius = 4f;
                light.pointLightInnerRadius = 0.5f;
                light.intensity = 0.9f;
                light.color = new Color(1f, 0.82f, 0.55f);
            }
            for (int i = 0; i < 25; i++)
            {
                var p = new Vector2(RandomRange(random, -27f, 27f), RandomRange(random, -17f, 17f));
                var fly = Child(world.gameObject, "Firefly", LoadSprite("firefly"), p);
                fly.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);
                fly.sortingLayerName = "Overlay";
                fly.sortingOrder = 50;
                var glow = new GameObject("Glow").AddComponent<Light2D>();
                glow.transform.SetParent(fly.transform, false);
                glow.lightType = Light2D.LightType.Point;
                glow.pointLightOuterRadius = 1.3f;
                glow.intensity = 0.5f;
                glow.color = new Color(0.9f, 1f, 0.55f);
                var drift = fly.gameObject.AddComponent<FireflyDrift>();
                Set(drift, "glow", glow);
            }
            for (int i = 0; i < 8; i++)
            {
                if (!FindSpot(random, taken, 1.2f, 0f, out Vector2 p))
                    continue;
                var pickup = (GameObject)PrefabUtility.InstantiatePrefab(acornPrefab.gameObject, world);
                pickup.transform.position = p;
            }

            return world;
        }

        internal static GameObject BuildPip(NoiseEventChannel onNoise, PipData pipData, PhysicsMaterial2D noFriction,
            Acorn acornPrefab, RuntimeAnimatorController controller, out PipNoise noise, out AcornThrower thrower)
        {
            var pip = new GameObject("Pip");
            var body = pip.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var feet = pip.AddComponent<CircleCollider2D>();
            feet.radius = 0.32f;
            feet.offset = new Vector2(0f, 0.12f);
            feet.sharedMaterial = noFriction;

            var sprite = Child(pip, "Body", AssetDatabase.LoadAssetAtPath<Sprite>(PipFrames + "/pip_idle_1.png"), new Vector3(0f, 0.47f, 0f));
            sprite.sortingLayerName = "Characters";
            var sort = sprite.gameObject.AddComponent<SortByY>();
            Set(sort, "pivot", pip.transform);
            var animator = sprite.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            var glow = new GameObject("Glow").AddComponent<Light2D>();
            glow.transform.SetParent(pip.transform, false);
            glow.lightType = Light2D.LightType.Point;
            glow.pointLightOuterRadius = 2.6f;
            glow.intensity = 0.55f;
            glow.color = new Color(0.75f, 0.8f, 1f);

            var dust = BuildDust(pip.transform);
            var audio = AddAudio(pip, sfxGroup);

            pip.AddComponent<PipInput>();
            var motor = pip.AddComponent<PipMotor>();
            Set(motor, "data", pipData);
            noise = pip.AddComponent<PipNoise>();
            Set(noise, "onNoise", onNoise);
            var hiding = pip.AddComponent<PipHiding>();
            Set(hiding, "body", sprite);
            thrower = pip.AddComponent<AcornThrower>();
            Set(thrower, "acornPrefab", acornPrefab);
            Set(thrower, "audioSource", audio);
            Set(thrower, "throwClip", Clip("acorn_throw"));
            Set(thrower, "pickupClip", Clip("acorn_pickup"));
            var footsteps = pip.AddComponent<PipFootsteps>();
            Set(footsteps, "audioSource", audio);
            SetArray(footsteps, "defaultSteps", new Object[] { Clip("step_grass_1"), Clip("step_grass_2"), Clip("step_grass_3") });
            SetArray(footsteps, "whisperClips", new Object[] { Clip("whisper") });
            var feedback = pip.AddComponent<PipFeedback>();
            Set(feedback, "body", sprite);
            Set(feedback, "dust", dust);
            Set(feedback, "audioSource", audio);
            Set(feedback, "bumpClip", Clip("bump"));
            Set(feedback, "dashClip", Clip("dash"));
            var pipAnimator = pip.AddComponent<PipAnimator>();
            Set(pipAnimator, "animator", animator);
            Set(pipAnimator, "body", sprite);
            return pip;
        }

        internal static ParticleSystem BuildDust(Transform parent)
        {
            var go = new GameObject("Dust");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startColor = new Color(0.91f, 0.86f, 0.78f, 0.9f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.15f;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(LitMaterial);
            renderer.sortingLayerName = "Overlay";
            renderer.sortingOrder = 40;
            return ps;
        }

        internal static void BuildHud(PipNoise noise, AcornThrower thrower)
        {
            var canvasGo = new GameObject("ProtoHud");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            var panel = UiRect("NoisePanel", canvasGo.transform, new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(420f, 70f));
            panel.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.1f, 0.17f, 0.8f);
            var label = UiRect("Label", panel, new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(120f, 50f));
            label.pivot = new Vector2(0f, 0.5f);
            var labelText = label.gameObject.AddComponent<TextMeshProUGUI>();
            labelText.text = "NOISE";
            labelText.fontSize = 30;
            labelText.alignment = TextAlignmentOptions.MidlineLeft;

            var track = UiRect("Track", panel, new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(250f, 26f));
            track.pivot = new Vector2(1f, 0.5f);
            track.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.04f, 0.08f, 1f);
            var fill = new GameObject("Fill", typeof(RectTransform)).GetComponent<RectTransform>();
            fill.SetParent(track, false);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0.02f, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            var fillImage = fill.gameObject.AddComponent<Image>();

            var acornRect = UiRect("Acorns", canvasGo.transform, new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(320f, 70f));
            acornRect.pivot = new Vector2(0f, 1f);
            acornRect.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.1f, 0.17f, 0.8f);
            var acornLabel = UiRect("Text", acornRect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 50f));
            var acornText = acornLabel.gameObject.AddComponent<TextMeshProUGUI>();
            acornText.text = "Acorns 3";
            acornText.fontSize = 30;
            acornText.alignment = TextAlignmentOptions.Center;

            var hints = UiRect("Hints", canvasGo.transform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1400f, 60f));
            hints.pivot = new Vector2(0.5f, 0f);
            hints.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.1f, 0.17f, 0.8f);
            var hintText = UiRect("Text", hints, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1360f, 50f)).gameObject.AddComponent<TextMeshProUGUI>();
            hintText.text = "WASD move   Shift run   C sneak   Space dash   F whisper   Q throw acorn   E deliver";
            hintText.fontSize = 26;
            hintText.alignment = TextAlignmentOptions.Center;

            var hud = canvasGo.AddComponent<ProtoHud>();
            Set(hud, "noise", noise);
            Set(hud, "acorns", thrower);
            Set(hud, "noiseFill", fill);
            Set(hud, "noiseFillImage", fillImage);
            Set(hud, "acornText", acornText);
        }

        internal static RectTransform UiRect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        // ---------- world helpers ----------

        internal static float PathY(float x) => 3f * Mathf.Sin(x / 6f);

        internal static void BuildBorder(Transform world)
        {
            var border = new GameObject("Border").transform;
            border.SetParent(world, false);
            float hw = MapWidth / 2f, hh = MapHeight / 2f;
            Wall(border, new Vector2(0f, hh + 0.5f), new Vector2(MapWidth + 2f, 1f));
            Wall(border, new Vector2(0f, -hh - 0.5f), new Vector2(MapWidth + 2f, 1f));
            Wall(border, new Vector2(hw + 0.5f, 0f), new Vector2(1f, MapHeight + 2f));
            Wall(border, new Vector2(-hw - 0.5f, 0f), new Vector2(1f, MapHeight + 2f));
            for (float x = -hw; x <= hw; x += 2.2f)
            {
                Obstacle(border, "Pine", "tree_pine", new Vector2(x, hh - 1.2f));
                Obstacle(border, "Pine", "tree_pine", new Vector2(x + 1.1f, -hh - 0.6f));
            }
            for (float y = -hh; y <= hh; y += 2.4f)
            {
                Obstacle(border, "Pine", "tree_pine", new Vector2(-hw + 0.4f, y));
                Obstacle(border, "Pine", "tree_pine", new Vector2(hw - 0.4f, y));
            }
        }

        internal static void Wall(Transform parent, Vector2 position, Vector2 size)
        {
            var wall = new GameObject("Wall");
            wall.transform.SetParent(parent, false);
            wall.transform.position = position;
            wall.layer = LayerMask.NameToLayer("Obstacle");
            wall.AddComponent<BoxCollider2D>().size = size;
        }

        // Areas kept free of trees and rocks (stations, NPC routes). Set by PipLevelSetup.
        internal static readonly List<Vector4> ClearZones = new List<Vector4>(); // x, y, radius, unused

        internal static bool InClearZone(Vector2 p)
        {
            foreach (Vector4 zone in ClearZones)
                if ((p - new Vector2(zone.x, zone.y)).sqrMagnitude < zone.z * zone.z)
                    return true;
            return false;
        }

        internal static bool FindSpot(System.Random random, List<Vector2> taken, float spacing, float pathClearance, out Vector2 spot)
        {
            for (int attempt = 0; attempt < 60; attempt++)
            {
                var p = new Vector2(RandomRange(random, -MapWidth / 2f + 3f, MapWidth / 2f - 3f), RandomRange(random, -MapHeight / 2f + 3f, MapHeight / 2f - 3f));
                if (p.magnitude < 4f || InClearZone(p))
                    continue;
                if (pathClearance > 0f && Mathf.Abs(p.y - PathY(p.x)) < pathClearance)
                    continue;
                bool free = true;
                foreach (Vector2 other in taken)
                {
                    if ((other - p).sqrMagnitude < spacing * spacing)
                    {
                        free = false;
                        break;
                    }
                }
                if (!free)
                    continue;
                taken.Add(p);
                spot = p;
                return true;
            }
            spot = Vector2.zero;
            return false;
        }

        internal static void PlaceSurface(Transform world, string name, string sprite, float multiplier, string[] clips,
            System.Random random, List<Vector2> taken, bool onPath)
        {
            Vector2 p;
            if (onPath)
            {
                float x = RandomRange(random, -24f, 24f);
                p = new Vector2(x, PathY(x));
            }
            else if (!FindSpot(random, taken, 3.5f, 2f, out p))
            {
                return;
            }
            var patch = Child(world.gameObject, name, LoadSprite(sprite), p);
            patch.sortingOrder = -31800;
            var trigger = patch.gameObject.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(2.6f, 1.2f);
            var surface = patch.gameObject.AddComponent<GroundSurface>();
            Set(surface, "noiseMultiplier", multiplier);
            var clipObjects = new Object[clips.Length];
            for (int i = 0; i < clips.Length; i++)
                clipObjects[i] = Clip(clips[i]);
            SetArray(surface, "footsteps", clipObjects);
        }

        internal static GameObject Obstacle(Transform parent, string name, string sprite, Vector2 position)
        {
            var renderer = Child(parent.gameObject, name, LoadSprite(sprite), position);
            renderer.sortingLayerName = "Characters";
            renderer.gameObject.layer = LayerMask.NameToLayer("Obstacle");
            var sort = renderer.gameObject.AddComponent<SortByY>();
            Set(sort, "isStatic", true);
            return renderer.gameObject;
        }

        internal static void Pushable(Transform parent, string name, string sprite, Vector2 position, Vector2 size, float mass)
        {
            var renderer = Child(parent.gameObject, name, LoadSprite(sprite), position);
            renderer.sortingLayerName = "Characters";
            renderer.gameObject.AddComponent<SortByY>();
            var body = renderer.gameObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.mass = mass;
            body.linearDamping = 8f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var box = renderer.gameObject.AddComponent<BoxCollider2D>();
            box.size = size;
            box.offset = new Vector2(0f, size.y * 0.6f);
        }

        // ---------- small utilities ----------

        internal static SpriteRenderer Child(GameObject parent, string name, Sprite sprite, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.position = parent.transform.position + position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            return renderer;
        }

        internal static AudioSource AddAudio(GameObject go, AudioMixerGroup group)
        {
            var audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            audio.outputAudioMixerGroup = group;
            return audio;
        }

        internal static Sprite LoadSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(ProtoSprites + "/" + name + ".png");
        internal static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(ClipFolder + "/" + name + ".wav");
        internal static float RandomRange(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);

        internal static GameObject SavePrefab(GameObject root, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        internal static void Set(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(field);
            if (property == null)
            {
                Debug.LogError("[PipPrototypeSetup] Field not found: " + target.GetType().Name + "." + field);
                return;
            }
            switch (value)
            {
                case Object o: property.objectReferenceValue = o; break;
                case float f: property.floatValue = f; break;
                case int i: property.intValue = i; break;
                case bool b: property.boolValue = b; break;
                case Color c: property.colorValue = c; break;
                case Rect r: property.rectValue = r; break;
                case string s: property.stringValue = s; break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void SetArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
