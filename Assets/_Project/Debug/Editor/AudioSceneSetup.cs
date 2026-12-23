using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WhisperOnTheRails.Audio;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Train;

namespace WhisperOnTheRails.DebugTools
{
    // Editor-only tool: puts the audio tested in Sandbox_Ikranur into the real game.
    // - SettingsPanel prefab: readable size and palette colours (one prefab, used in the main menu and in Pause).
    // - Train.prefab: WheelLoop (wheel sound, SFX group).
    // - Cue_Squeak (Hazel's attack windup).
    // - L1, L2: Managers get VolumeApplier, SfxPlayer, MusicPlayer; UI Canvas gets UiClickSounds;
    //   the Pause box gets a SettingsPanel instance.
    // - MainMenu: Managers with VolumeApplier and MusicPlayer, UiClickSounds, SettingsPanel under the buttons.
    // Safe to run again: anything that already exists is kept, values are set again.
    public static class AudioSceneSetup
    {
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string TrainPrefabPath = "Assets/_Project/Train/Prefabs/Train.prefab";
        private const string SettingsPrefabPath = "Assets/_Project/UI/Prefabs/SettingsPanel.prefab";
        private const string MixerPath = "Assets/_Project/Audio/Mixer/MainMixer.mixer";
        private const string SettingsName = "SettingsPanel";
        private const string CuesFolder = "Assets/_Project/Audio/Cues";

        // Palette from the plan (Pastel Pixel Fairytale).
        private static readonly Color Ink = new Color(0.18f, 0.16f, 0.15f);       // #2F2A26
        private static readonly Color Pine = new Color(0.25f, 0.35f, 0.30f);      // #3F5A4D
        private static readonly Color Village = new Color(0.56f, 0.70f, 0.60f);   // #8FB399
        private static readonly Color Tile = new Color(0.64f, 0.34f, 0.23f);      // #A3573B
        private static readonly Color Cream = new Color(0.90f, 0.80f, 0.69f);     // #E6CBB0

        private static AudioMixer mixer;
        private static AudioMixerGroup musicGroup;
        private static AudioMixerGroup sfxGroup;

        [MenuItem("Tools/WhisperOnTheRails/Build/Setup Audio (Settings panel, Train, L1, L2, MainMenu)")]
        private static void SetupAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            if (!EditorUtility.DisplayDialog("Setup audio",
                "This updates SettingsPanel.prefab and Train.prefab and adds the audio components to L1, L2 and MainMenu. Continue?",
                "Setup", "Cancel"))
            {
                return;
            }

            mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (mixer == null)
            {
                Debug.LogError($"[AudioSceneSetup] No AudioMixer at {MixerPath}.");
                return;
            }
            musicGroup = Group("Music");
            sfxGroup = Group("SFX");

            string startScene = SceneManager.GetActiveScene().path;

            EnsureSqueakCue();
            StyleSettingsPrefab();
            SetupTrainPrefab();
            SetupLevel("L1");
            SetupLevel("L2");
            SetupMainMenu();

            if (!string.IsNullOrEmpty(startScene))
            {
                EditorSceneManager.OpenScene(startScene);
            }
            Debug.Log("[AudioSceneSetup] Done: SettingsPanel.prefab, Train.prefab (WheelLoop), L1, L2, MainMenu.");
        }

        // ---------- Cues ----------

        // Hazel's squeak at the start of the attack windup (OnNpcAttackStarted, contract-v3).
        private static void EnsureSqueakCue()
        {
            string path = $"{CuesFolder}/Cue_Squeak.asset";
            AudioCue cue = AssetDatabase.LoadAssetAtPath<AudioCue>(path);
            if (cue == null)
            {
                cue = ScriptableObject.CreateInstance<AudioCue>();
                AssetDatabase.CreateAsset(cue, path);
            }
            SerializedObject so = new SerializedObject(cue);
            SerializedProperty clips = so.FindProperty("clips");
            clips.arraySize = 1;
            clips.GetArrayElementAtIndex(0).objectReferenceValue = Asset<AudioClip>("sfx_squeak");
            so.FindProperty("volume").floatValue = 0.8f;
            so.FindProperty("minPitch").floatValue = 0.95f;
            so.FindProperty("maxPitch").floatValue = 1.1f;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        // ---------- Settings prefab ----------

        private static void StyleSettingsPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SettingsPrefabPath);
            try
            {
                Size(root.transform, Vector2.zero, new Vector2(640f, 200f));
                StyleRow(root.transform, "MusicLabel", "MusicSlider", 45f);
                StyleRow(root.transform, "SfxLabel", "SfxSlider", -45f);
                PrefabUtility.SaveAsPrefabAsset(root, SettingsPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void StyleRow(Transform root, string labelName, string sliderName, float y)
        {
            Transform label = root.Find(labelName);
            if (label != null)
            {
                Size(label, new Vector2(-200f, y), new Vector2(200f, 60f));
                TMP_Text text = label.GetComponent<TMP_Text>();
                if (text != null)
                {
                    text.fontSize = 40f;
                    text.color = Ink;
                    text.alignment = TextAlignmentOptions.Right;
                }
            }
            else
            {
                Debug.LogWarning($"[AudioSceneSetup] '{labelName}' not found in SettingsPanel.");
            }

            Transform sliderTransform = root.Find(sliderName);
            Slider slider = sliderTransform != null ? sliderTransform.GetComponent<Slider>() : null;
            if (slider == null)
            {
                Debug.LogWarning($"[AudioSceneSetup] '{sliderName}' not found in SettingsPanel.");
                return;
            }
            Size(sliderTransform, new Vector2(90f, y), new Vector2(380f, 30f));
            Tint(sliderTransform.Find("Background"), new Color(Pine.r, Pine.g, Pine.b, 0.35f));
            Tint(sliderTransform.Find("Fill Area/Fill"), Village);
            Tint(sliderTransform.Find("Handle Slide Area/Handle"), Color.white);

            // The handle is the target graphic: tile red normally, dark pine when selected with keyboard or gamepad.
            ColorBlock colors = slider.colors;
            colors.normalColor = Tile;
            colors.highlightedColor = Pine;
            colors.selectedColor = Pine;
            colors.pressedColor = Ink;
            slider.colors = colors;
        }

        // ---------- Train prefab ----------

        private static void SetupTrainPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(TrainPrefabPath);
            try
            {
                WheelLoop wheel = Ensure<WheelLoop>(root);
                Set(wheel, "data", Asset<TrainData>("TrainData"));
                Set(wheel, "onStateChanged", Asset<GameStateEventChannel>("OnStateChanged"));
                Set(wheel, "loopClip", Asset<AudioClip>("sfx_wheel_loop"));
                Set(wheel, "output", sfxGroup);
                PrefabUtility.SaveAsPrefabAsset(root, TrainPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ---------- Level scenes ----------

        private static void SetupLevel(string sceneName)
        {
            Scene scene = EditorSceneManager.OpenScene($"{ScenesFolder}/{sceneName}.unity");
            GameObject managers = Root(scene, "Managers");
            GameObject canvas = Root(scene, "UI Canvas");
            if (managers == null || canvas == null)
            {
                Debug.LogError($"[AudioSceneSetup] {sceneName}: 'Managers' or 'UI Canvas' not found, scene skipped.");
                return;
            }

            SetupApplier(managers);
            SetupSfx(managers);
            SetupMusic(managers, Asset<GameStateEventChannel>("OnStateChanged"));
            SetupClicks(canvas);

            Transform box = canvas.transform.Find("Panels/PausePanel/Box");
            if (box != null)
            {
                // Taller box so the settings fit between the control list and the buttons.
                Size(box, Vector2.zero, new Vector2(760f, 920f));
                Move(box, "Title", 390f);
                Move(box, "Body", 200f);
                Move(box, "ResumeButton", -130f);
                Move(box, "RestartButton", -230f);
                Move(box, "MainMenuButton", -330f);
                AddSettings(box, 0f);
            }
            else
            {
                Debug.LogWarning($"[AudioSceneSetup] {sceneName}: Panels/PausePanel/Box not found, no settings in Pause.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // ---------- Main menu ----------

        private static void SetupMainMenu()
        {
            Scene scene = EditorSceneManager.OpenScene($"{ScenesFolder}/MainMenu.unity");
            GameObject canvas = Root(scene, "UI Canvas");
            if (canvas == null)
            {
                Debug.LogError("[AudioSceneSetup] MainMenu: 'UI Canvas' not found, scene skipped.");
                return;
            }

            GameObject managers = Root(scene, "Managers");
            if (managers == null)
            {
                managers = new GameObject("Managers");
                SceneManager.MoveGameObjectToScene(managers, scene);
            }
            SetupApplier(managers);
            SetupMusic(managers, null);   // no game states in the menu
            SetupClicks(canvas);

            Move(canvas.transform, "PlayButton", 60f);
            Move(canvas.transform, "QuitButton", -50f);
            AddSettings(canvas.transform, -210f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // ---------- Components ----------

        private static void SetupApplier(GameObject managers)
        {
            Set(Ensure<VolumeApplier>(managers), "mixer", mixer);
        }

        private static void SetupSfx(GameObject managers)
        {
            SfxPlayer sfx = Ensure<SfxPlayer>(managers);
            Set(sfx, "onHorn", Asset<VoidEventChannel>("OnHorn"));
            Set(sfx, "onJump", Asset<VoidEventChannel>("OnJump"));
            Set(sfx, "onEmergencyBrake", Asset<VoidEventChannel>("OnEmergencyBrake"));
            Set(sfx, "onPickup", Asset<VoidEventChannel>("OnPickup"));
            Set(sfx, "onDamaged", Asset<IntEventChannel>("OnDamaged"));
            Set(sfx, "onDeliveryCompleted", Asset<IntEventChannel>("OnDeliveryCompleted"));
            Set(sfx, "onTrainStoppedAtStation", Asset<StationEventChannel>("OnTrainStoppedAtStation"));
            Set(sfx, "onNpcAttackStarted", Asset<VoidEventChannel>("OnNpcAttackStarted"));
            Set(sfx, "horn", Asset<AudioCue>("Cue_Horn"));
            Set(sfx, "jump", Asset<AudioCue>("Cue_Jump"));
            Set(sfx, "brake", Asset<AudioCue>("Cue_Brake"));
            Set(sfx, "pickup", Asset<AudioCue>("Cue_Pickup"));
            Set(sfx, "damage", Asset<AudioCue>("Cue_Damage"));
            Set(sfx, "delivery", Asset<AudioCue>("Cue_Delivery"));
            Set(sfx, "bell", Asset<AudioCue>("Cue_Bell"));
            Set(sfx, "squeak", Asset<AudioCue>("Cue_Squeak"));
            Set(sfx, "output", sfxGroup);
        }

        private static void SetupMusic(GameObject managers, GameStateEventChannel onStateChanged)
        {
            MusicPlayer music = Ensure<MusicPlayer>(managers);
            Set(music, "onStateChanged", onStateChanged);
            bool snow = managers.scene.name == "L2";
            Set(music, "music", Asset<AudioClip>(snow ? "music_christmas_tale" : "music_childhood_friends"));
            var so = new SerializedObject(music);
            so.FindProperty("musicVolume").floatValue = snow ? 0.12f : 0.45f; // the L2 track is mastered much louder
            so.ApplyModifiedPropertiesWithoutUndo();
            Set(music, "victoryJingle", Asset<AudioCue>("Cue_Victory"));
            Set(music, "gameOverJingle", Asset<AudioCue>("Cue_GameOver"));
            Set(music, "output", musicGroup);
        }

        private static void SetupClicks(GameObject canvas)
        {
            UiClickSounds clicks = Ensure<UiClickSounds>(canvas);
            Set(clicks, "click", Asset<AudioCue>("Cue_UiClick"));
            Set(clicks, "output", sfxGroup);
        }

        private static void AddSettings(Transform parent, float y)
        {
            Transform existing = parent.Find(SettingsName);
            GameObject settings;
            if (existing != null)
            {
                settings = existing.gameObject;
            }
            else
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPrefabPath);
                settings = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                settings.name = SettingsName;
            }
            RectTransform rect = settings.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, y);   // root position only: not counted as a prefab override
        }

        // ---------- Helpers ----------

        private static T Ensure<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }

        private static GameObject Root(Scene scene, string objectName)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == objectName)
                {
                    return go;
                }
            }
            return null;
        }

        private static void Size(Transform transform, Vector2 position, Vector2 size)
        {
            RectTransform rect = transform as RectTransform;
            if (rect == null)
            {
                return;
            }
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Move(Transform parent, string childName, float y)
        {
            RectTransform rect = parent.Find(childName) as RectTransform;
            if (rect == null)
            {
                Debug.LogWarning($"[AudioSceneSetup] '{childName}' not found under '{parent.name}'.");
                return;
            }
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
        }

        private static void Tint(Transform transform, Color color)
        {
            Image image = transform != null ? transform.GetComponent<Image>() : null;
            if (image != null)
            {
                image.color = color;
            }
        }

        private static AudioMixerGroup Group(string groupName)
        {
            foreach (AudioMixerGroup group in mixer.FindMatchingGroups(groupName))
            {
                if (group.name == groupName)
                {
                    return group;
                }
            }
            Debug.LogWarning($"[AudioSceneSetup] Mixer group '{groupName}' not found in MainMixer.");
            return null;
        }

        private static void Set(Object target, string property, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null)
            {
                Debug.LogWarning($"[AudioSceneSetup] Property '{property}' not found on {target.GetType().Name}.");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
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
            Debug.LogWarning($"[AudioSceneSetup] Asset '{assetName}' ({typeof(T).Name}) not found.");
            return null;
        }
    }
}
